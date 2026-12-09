// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using System.Runtime.InteropServices;

namespace CSDL.File {
    public partial struct IOStreamInterface {
        /// <inheritdoc cref="CSDL.Internal.Docs.Iostream.GetIOSize"/>
        public delegate long SizeDelegate(object? userdata);

        /// <inheritdoc cref="CSDL.Internal.Docs.Iostream.SeekIO"/>
        public delegate long SeekDelegate(object? userdata, long offset, IOWhence whence);

        /// <summary>Reads up to <paramref name="size"/> bytes from the stream into <paramref name="ptr"/>, returning the number of bytes actually read.</summary>
        public delegate nuint ReadDelegate(object? userdata, nint ptr, nuint size, out IOStatus status);

        /// <summary>Writes exactly <paramref name="size"/> bytes from <paramref name="ptr"/> to the stream, returning the number of bytes actually written.</summary>
        public delegate nuint WriteDelegate(object? userdata, nint ptr, nuint size, out IOStatus status);

        /// <summary>Flushes any buffered data. Returns <see langword="true"/> on success.</summary>
        public delegate bool FlushDelegate(object? userdata, out IOStatus status);

        /// <summary>Closes the stream and releases any resources it holds. Returns <see langword="true"/> on success.</summary>
        public delegate bool CloseDelegate(object? userdata);

        // The actual native ABI shape SDL calls - registered with CallbackRegistry exactly like every
        // other SDL callback in this codebase, so CBool/keep-alive/cleanup work the same way. Only
        // internal, so unlike the public delegates above they're free to use CBool as a return type.
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate long SizeDelegateNative(nint userdata);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate long SeekDelegateNative(nint userdata, long offset, IOWhence whence);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate nuint ReadDelegateNative(nint userdata, nint ptr, nuint size, out IOStatus status);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate nuint WriteDelegateNative(nint userdata, nint ptr, nuint size, out IOStatus status);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate CBool FlushDelegateNative(nint userdata, out IOStatus status);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        internal delegate CBool CloseDelegateNative(nint userdata);

        private sealed class Callbacks {
            public required SizeDelegate Size { get; init; }
            public required SeekDelegate Seek { get; init; }
            public required ReadDelegate Read { get; init; }
            public required WriteDelegate Write { get; init; }
            public required FlushDelegate Flush { get; init; }
            public required CloseDelegate Close { get; init; }
            public object? UserData { get; init; }

            /// <summary>
            ///     The id the six registrations currently live under - the Guid from
            ///     <see cref="Attach"/>, then the stream's own after <see cref="Rehome"/>.
            /// </summary>
            public required string Id { get; set; }
        }

        // One instance each, rooted for the life of the process. The registry entries pin these too,
        // but CloseTrampoline drops its own registration while SDL is still inside the call, and a
        // delegate that only the registry kept alive could be collected under the returning thunk.
        private static readonly SizeDelegateNative SizeNative = SizeTrampoline;
        private static readonly SeekDelegateNative SeekNative = SeekTrampoline;
        private static readonly ReadDelegateNative ReadNative = ReadTrampoline;
        private static readonly WriteDelegateNative WriteNative = WriteTrampoline;
        private static readonly FlushDelegateNative FlushNative = FlushTrampoline;
        private static readonly CloseDelegateNative CloseNative = CloseTrampoline;

        private static long SizeTrampoline(nint userdata) {
            try {
                Callbacks cb = (Callbacks)CallbackRegistry.GetUserdata(userdata)!;
                return cb.Size(cb.UserData);
            } catch {
                SetCallbackError();
                return -1;
            }
        }

        private static long SeekTrampoline(nint userdata, long offset, IOWhence whence) {
            try {
                Callbacks cb = (Callbacks)CallbackRegistry.GetUserdata(userdata)!;
                return cb.Seek(cb.UserData, offset, whence);
            } catch {
                SetCallbackError();
                return -1;
            }
        }

        private static nuint ReadTrampoline(nint userdata, nint ptr, nuint size, out IOStatus status) {
            try {
                Callbacks cb = (Callbacks)CallbackRegistry.GetUserdata(userdata)!;
                return cb.Read(cb.UserData, ptr, size, out status);
            } catch {
                SetCallbackError();
                status = IOStatus.Error;
                return 0;
            }
        }

        private static nuint WriteTrampoline(nint userdata, nint ptr, nuint size, out IOStatus status) {
            try {
                Callbacks cb = (Callbacks)CallbackRegistry.GetUserdata(userdata)!;
                return cb.Write(cb.UserData, ptr, size, out status);
            } catch {
                SetCallbackError();
                status = IOStatus.Error;
                return 0;
            }
        }

        private static CBool FlushTrampoline(nint userdata, out IOStatus status) {
            try {
                Callbacks cb = (Callbacks)CallbackRegistry.GetUserdata(userdata)!;
                return cb.Flush(cb.UserData, out status);
            } catch {
                SetCallbackError();
                status = IOStatus.Error;
                return false;
            }
        }

        /// <remarks>
        ///     SDL calls this exactly once, from SDL_CloseIO, and frees the stream right after - also
        ///     when the stream was handed to an SDL function with <c>closeio</c> set, where
        ///     <see cref="IOStream.Dispose"/> never runs. So the registrations are dropped here.
        /// </remarks>
        private static CBool CloseTrampoline(nint userdata) {
            Callbacks? cb = null;
            try {
                cb = (Callbacks)CallbackRegistry.GetUserdata(userdata)!;
                return cb.Close(cb.UserData);
            } catch {
                SetCallbackError();
                return false;
            } finally {
                if (cb != null) {
                    try {
                        Detach(cb.Id);
                    } catch {
                        // Never let cleanup escape into native code.
                    }
                }
            }
        }

        private static void SetCallbackError() {
            try {
                Error.SetError("Managed IO stream callback threw an exception.");
            } catch {
                // Never allow error reporting to escape a native callback either.
            }
        }

        /// <summary>
        /// Reproduces the <c>SDL_INIT_INTERFACE</c> macro's <c>version</c> assignment (<c>iface-&gt;version = sizeof(*iface)</c>).
        /// </summary>
        /// <remarks>
        /// Call this on a freshly zeroed (<see langword="default"/>) instance before calling
        /// <see cref="Attach"/> - SDL rejects an <see cref="IOStreamInterface"/> whose
        /// <see cref="Version"/> doesn't match the size it expects for the SDL version linked at
        /// runtime, as a defense against an app built against a header with a different field layout
        /// than the shared library it's actually running against.
        /// </remarks>
        public void InitVersion() {
            Version = (uint)Marshal.SizeOf<IOStreamInterface>();
        }

        /// <summary>
        /// Registers all six operations with <see cref="CallbackRegistry"/>, assigns the resulting
        /// native function pointers, and returns the id (pass to <see cref="Detach"/> once the stream
        /// closes) and the single userdata pointer to pass as <c>SDL_OpenIO</c>'s <c>userData</c>.
        /// </summary>
        internal string Attach(
            SizeDelegate size, SeekDelegate seek, ReadDelegate read, WriteDelegate write, FlushDelegate flush, CloseDelegate close,
            object? userData, out IntPtr userdataPtr) {
            string id = Guid.NewGuid().ToString("N");
            Callbacks callbacks = new Callbacks {
                Size = size, Seek = seek, Read = read, Write = write, Flush = flush, Close = close, UserData = userData,
                Id = id,
            };

            // Only the first registration actually allocates a GCHandle (Register's userdata param is
            // null for the rest) - SDL only ever hands back the one pointer this call returns, so a
            // separate handle per operation would just be four wasted allocations that are never used.
            (IntPtr sizePtr, IntPtr sharedUserdataPtr) = CallbackRegistry.Register<SizeDelegate, SizeDelegateNative>(id + ":size", size, SizeNative, callbacks);
            (IntPtr seekPtr, _) = CallbackRegistry.Register<SeekDelegate, SeekDelegateNative>(id + ":seek", seek, SeekNative);
            (IntPtr readPtr, _) = CallbackRegistry.Register<ReadDelegate, ReadDelegateNative>(id + ":read", read, ReadNative);
            (IntPtr writePtr, _) = CallbackRegistry.Register<WriteDelegate, WriteDelegateNative>(id + ":write", write, WriteNative);
            (IntPtr flushPtr, _) = CallbackRegistry.Register<FlushDelegate, FlushDelegateNative>(id + ":flush", flush, FlushNative);
            (IntPtr closePtr, _) = CallbackRegistry.Register<CloseDelegate, CloseDelegateNative>(id + ":close", close, CloseNative);

            Size = sizePtr;
            Seek = seekPtr;
            Read = readPtr;
            Write = writePtr;
            Flush = flushPtr;
            Close = closePtr;
            userdataPtr = sharedUserdataPtr;
            return id;
        }

        /// <summary>
        ///     Moves everything <see cref="Attach"/> registered under <paramref name="oldId"/> over to
        ///     <paramref name="newId"/>.
        /// </summary>
        /// <remarks>
        ///     The ids have to exist before <c>SDL_OpenIO</c> runs, because the function pointers they
        ///     produce go into the interface struct that call reads. Renaming them onto the stream's own
        ///     pointer afterwards is what lets <see cref="IOStream"/> be a value type: it finds its
        ///     callbacks by its pointer instead of carrying a Guid in a field.
        ///     Anything still registered under <paramref name="newId"/> belongs to a stream that used
        ///     to live at the same address and is gone (SDL freed it), so it is dropped first.
        /// </remarks>
        internal static void Rehome(string oldId, string newId) {
            Callbacks? callbacks = CallbackRegistry.TryGetUserdata<SizeDelegate, SizeDelegateNative>(oldId + ":size", out object? userdata)
                ? userdata as Callbacks
                : null;

            Detach(newId);
            bool moved = Move<SizeDelegate, SizeDelegateNative>(oldId + ":size", newId + ":size");
            moved &= Move<SeekDelegate, SeekDelegateNative>(oldId + ":seek", newId + ":seek");
            moved &= Move<ReadDelegate, ReadDelegateNative>(oldId + ":read", newId + ":read");
            moved &= Move<WriteDelegate, WriteDelegateNative>(oldId + ":write", newId + ":write");
            moved &= Move<FlushDelegate, FlushDelegateNative>(oldId + ":flush", newId + ":flush");
            moved &= Move<CloseDelegate, CloseDelegateNative>(oldId + ":close", newId + ":close");

            if (callbacks != null) {
                callbacks.Id = newId;
            }

            if (!moved || callbacks == null) {
                Log.Error($"Custom IO stream callbacks could not be moved from '{oldId}' to '{newId}'.");
            }
        }

        private static bool Move<TPublic, TNative>(string oldId, string newId)
            where TPublic : Delegate where TNative : Delegate {
            return CallbackRegistry.UpdateId<TPublic, TNative>(oldId, newId);
        }

        internal static void Detach(string id) {
            CallbackRegistry.Unregister<SizeDelegate, SizeDelegateNative>(id + ":size");
            CallbackRegistry.Unregister<SeekDelegate, SeekDelegateNative>(id + ":seek");
            CallbackRegistry.Unregister<ReadDelegate, ReadDelegateNative>(id + ":read");
            CallbackRegistry.Unregister<WriteDelegate, WriteDelegateNative>(id + ":write");
            CallbackRegistry.Unregister<FlushDelegate, FlushDelegateNative>(id + ":flush");
            CallbackRegistry.Unregister<CloseDelegate, CloseDelegateNative>(id + ":close");
        }
    }
}

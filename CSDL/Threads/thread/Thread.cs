// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using CSDL.Extensions;
namespace CSDL.Threads {
    /// <inheritdoc cref="CSDL.Internal.Docs.Thread"/>
    public readonly partial struct Thread {

        /// <inheritdoc cref="CSDL.Internal.Docs.Thread.CreateThread"/>
        public Thread(ThreadFunction fn, string name, object? userdata = null)
            : this(Start(fn, name, userdata), HandleKind.Owned) { }

        private static NativePtr<Opaque.SdlThread> Start(ThreadFunction fn, string name, object? userdata) {
            ArgumentNullException.ThrowIfNull(fn);
            ManagedThreadState state = new ManagedThreadState(fn, userdata);
            NativePtr<Opaque.SdlThread> handle = SDL.CreateThread(ManagedThreadEntry, name, state.StatePtr, IntPtr.Zero, IntPtr.Zero);
            if (handle.IsNull) {
                state.Release();
            }
            return handle.ThrowIfInvalid();
        }
        
        /// <inheritdoc cref="CSDL.Internal.Docs.Thread.GetThreadID"/>
        public ThreadID ID => SDL.GetThreadID(Handle);

        /// <inheritdoc cref="CSDL.Internal.Docs.Thread.GetCurrentThreadID"/>
        public static ThreadID GetCurrentThreadID => SDL.GetCurrentThreadID();

        /// <inheritdoc cref="CSDL.Internal.Docs.Thread.CleanupTLS"/>
        public static void CleanupTLS() {
            SDL.CleanupTLS();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Thread.CreateThreadWithProperties"/>
        /// <remarks>
        ///     <paramref name="props" />'s <see cref="ThreadProperties.EntryFunction" /> and
        ///     <see cref="ThreadProperties.Userdata" /> are raw native pointers set directly on the property
        ///     group, so the caller is responsible for keeping any managed delegate they marshalled from alive
        ///     for the lifetime of the thread.
        /// </remarks>
        public Thread(ThreadProperties props)
            : this(SDL.CreateThreadWithProperties(props.Handle, IntPtr.Zero, IntPtr.Zero).ThrowIfInvalid(), HandleKind.Owned) { }

        /// <inheritdoc cref="CSDL.Internal.Docs.Thread.GetThreadName"/>
        public string Name => SDL.GetThreadName(Handle).ToUtf8String() ?? string.Empty;

        /// <inheritdoc cref="CSDL.Internal.Docs.Thread.GetCurrentThreadName"/>
        public static string? CurrentThreadName => SDL.GetCurrentThreadName().ToUtf8String();

        /// <inheritdoc cref="CSDL.Internal.Docs.Thread.SetCurrentThreadPriority"/>
        public static bool SetCurrentThreadPriority(ThreadPriority priority) {
            return SDL.SetCurrentThreadPriority(priority).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Thread.GetThreadState"/>
        public ThreadState State => (ThreadState)SDL.GetThreadState(Handle);

        /// <inheritdoc cref="CSDL.Internal.Docs.Thread.DetachThread"/>
        /// <remarks>
        ///     Detaching makes the handle invalid for SDL, so it is retired here too.
        /// </remarks>
        public void Detach() {
            if (!IsValid) return;
            SDL.DetachThread(Handle);
            Invalidate();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Thread.WaitThread"/>
        public void Wait(out int status) {
            if (!IsValid) throw new InvalidOperationException("The thread has already been joined or detached.");
            SDL.WaitThread(Handle, out status);
            Invalidate();
        }
    }
}

// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using CSDL.Extensions;

namespace CSDL.File {
    public readonly partial struct IOStream : INativeHandle, IHandleOwner, IEquatable<IOStream> {
        private readonly HandleId<Opaque.SdlIOStream> _id;

        internal IOStream(NativePtr<Opaque.SdlIOStream> handle, bool ownsHandle = true)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal IOStream(NativePtr<Opaque.SdlIOStream> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal HandleId<Opaque.SdlIOStream> TableId => _id;

        internal OwnerId AsOwner => _id.AsOwner;

        OwnerId IHandleOwner.AsOwner => _id.AsOwner;

        internal static string CallbackIdFor(nint stream) {
            return $"iostream:{stream}";
        }

        internal NativePtr<Opaque.SdlIOStream> Handle => HandleTable.Resolve(_id);

        internal static IOStream FromTableId(long id) {
            return new IOStream(new HandleId<Opaque.SdlIOStream>(id));
        }

        internal bool AddRef() {
            return HandleTable.AddRef(_id);
        }

        internal void Invalidate() {
            HandleTable.Invalidate(_id);
        }

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <summary>
        ///     Retires the handle to the stream at <paramref name="stream"/>, if this process holds
        ///     one, after SDL took the stream over through a property group's autoclose flag.
        /// </summary>
        internal static void InvalidateTakenOver(nint stream) {
            if (stream != 0 && HandleTable.TryFind(new NativePtr<Opaque.SdlIOStream>(stream), out HandleId<Opaque.SdlIOStream> id)) {
                HandleTable.Invalidate(id);
            }
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Iostream.CloseIO" />
        /// <remarks>A mixer track that still reads from this stream keeps it open until the track lets go of it.</remarks>
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlIOStream> handle, out bool ownsHandle)) return;
            if (!ownsHandle || handle.IsNull) return;

            // A custom stream's callbacks are dropped by its close callback, which SDL_CloseIO
            // always calls. Detaching here, after SDL freed the stream, could hit a new custom
            // stream another thread just opened at the same address.
            SDL.CloseIO(handle).LogIfFalse();
        }

        public bool Equals(IOStream other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is IOStream other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(IOStream left, IOStream right) {
            return left.Equals(right);
        }

        public static bool operator !=(IOStream left, IOStream right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(IOStream)}({_id})";
        }

        private IOStream(HandleId<Opaque.SdlIOStream> id) {
            _id = id;
        }
    }
}

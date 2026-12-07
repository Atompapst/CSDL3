// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using CSDL.Extensions;

namespace CSDL.File {
    public readonly partial struct AsyncIO : INativeHandle, IEquatable<AsyncIO> {
        private readonly HandleId<Opaque.SdlAsyncIO> _id;

        internal AsyncIO(NativePtr<Opaque.SdlAsyncIO> handle, bool ownsHandle = true)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal AsyncIO(NativePtr<Opaque.SdlAsyncIO> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal HandleId<Opaque.SdlAsyncIO> TableId => _id;

        internal NativePtr<Opaque.SdlAsyncIO> Handle => HandleTable.Resolve(_id);

        internal void Invalidate() {
            HandleTable.Invalidate(_id);
        }

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Asyncio.CloseAsyncIO" />
        /// <remarks>Waits for the close to finish. Use <see cref="Close" /> to receive the result in your own queue.</remarks>
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlAsyncIO> handle, out bool ownsHandle)) return;
            if (!ownsHandle || handle.IsNull) return;

            using AsyncIOQueue queue = new AsyncIOQueue();
            SDL.CloseAsyncIO(handle, false, queue.Handle, IntPtr.Zero).LogIfFalse();
        }

        public bool Equals(AsyncIO other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is AsyncIO other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(AsyncIO left, AsyncIO right) {
            return left.Equals(right);
        }

        public static bool operator !=(AsyncIO left, AsyncIO right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(AsyncIO)}({_id})";
        }
    }
}

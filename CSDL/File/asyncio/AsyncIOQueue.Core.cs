// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.File {
    public readonly partial struct AsyncIOQueue : INativeHandle, IEquatable<AsyncIOQueue> {
        private readonly HandleId<Opaque.SdlAsyncIOQueue> _id;

        internal AsyncIOQueue(NativePtr<Opaque.SdlAsyncIOQueue> handle, bool ownsHandle = false)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal AsyncIOQueue(NativePtr<Opaque.SdlAsyncIOQueue> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal HandleId<Opaque.SdlAsyncIOQueue> TableId => _id;

        internal NativePtr<Opaque.SdlAsyncIOQueue> Handle => HandleTable.Resolve(_id);

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Asyncio.DestroyAsyncIOQueue" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlAsyncIOQueue> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.DestroyAsyncIOQueue(handle);
            }
        }

        public bool Equals(AsyncIOQueue other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is AsyncIOQueue other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(AsyncIOQueue left, AsyncIOQueue right) {
            return left.Equals(right);
        }

        public static bool operator !=(AsyncIOQueue left, AsyncIOQueue right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(AsyncIOQueue)}({_id})";
        }
    }
}

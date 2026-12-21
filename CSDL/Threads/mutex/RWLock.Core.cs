// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.Threads {
    public readonly partial struct RWLock : INativeHandle, IEquatable<RWLock> {
        private readonly HandleId<Opaque.SdlRwLock> _id;

        internal RWLock(NativePtr<Opaque.SdlRwLock> handle, bool ownsHandle = false)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal RWLock(NativePtr<Opaque.SdlRwLock> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal HandleId<Opaque.SdlRwLock> Id => _id;
        
        internal NativePtr<Opaque.SdlRwLock> Handle => HandleTable.Resolve(_id);
        
        internal void Invalidate() {
            HandleTable.Invalidate(_id);
        }

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Mutex.DestroyRWLock" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlRwLock> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.DestroyRWLock(handle);
            }
        }

        public bool Equals(RWLock other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is RWLock other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(RWLock left, RWLock right) {
            return left.Equals(right);
        }

        public static bool operator !=(RWLock left, RWLock right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(RWLock)}({_id})";
        }
    }
}

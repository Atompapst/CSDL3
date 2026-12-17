// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.Threads {
    public readonly partial struct Mutex : INativeHandle, IEquatable<Mutex> {
        private readonly HandleId<Opaque.SdlMutex> _id;

        internal Mutex(NativePtr<Opaque.SdlMutex> handle, bool ownsHandle = false)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal Mutex(NativePtr<Opaque.SdlMutex> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal HandleId<Opaque.SdlMutex> Id => _id;

        internal NativePtr<Opaque.SdlMutex> Handle => HandleTable.Resolve(_id);
        
        internal void Invalidate() {
            HandleTable.Invalidate(_id);
        }

        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Mutex.DestroyMutex" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlMutex> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.DestroyMutex(handle);
            }
        }
        
        /// <summary>Two wrappers around the same object are equal, whoever created them.</summary>
        public bool Equals(Mutex other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is Mutex other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(Mutex left, Mutex right) {
            return left.Equals(right);
        }

        public static bool operator !=(Mutex left, Mutex right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(Mutex)}({_id})";
        }
    }
}

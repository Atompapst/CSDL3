// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.Threads {
    public readonly partial struct Semaphore : INativeHandle, IEquatable<Semaphore> {
        private readonly HandleId<Opaque.SdlSemaphore> _id;

        internal Semaphore(NativePtr<Opaque.SdlSemaphore> handle, bool ownsHandle = false)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal Semaphore(NativePtr<Opaque.SdlSemaphore> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal HandleId<Opaque.SdlSemaphore> Id => _id;
        
        internal NativePtr<Opaque.SdlSemaphore> Handle => HandleTable.Resolve(_id);
        
        internal void Invalidate() {
            HandleTable.Invalidate(_id);
        }

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Mutex.DestroySemaphore" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlSemaphore> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.DestroySemaphore(handle);
            }
        }

        public bool Equals(Semaphore other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is Semaphore other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(Semaphore left, Semaphore right) {
            return left.Equals(right);
        }

        public static bool operator !=(Semaphore left, Semaphore right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(Semaphore)}({_id})";
        }
    }
}

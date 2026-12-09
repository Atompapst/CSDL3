// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.Threads {
    public readonly partial struct Thread : INativeHandle, IEquatable<Thread> {
        private readonly HandleId<Opaque.SdlThread> _id;

        internal Thread(NativePtr<Opaque.SdlThread> handle, bool ownsHandle = false)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal Thread(NativePtr<Opaque.SdlThread> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }
        
        internal HandleId<Opaque.SdlThread> Id => _id;
        
        internal NativePtr<Opaque.SdlThread> Handle => HandleTable.Resolve(_id);
        
        internal void Invalidate() {
            HandleTable.Invalidate(_id);
        }

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Thread.DetachThread" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlThread> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.DetachThread(handle);
            }
        }

        public bool Equals(Thread other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is Thread other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(Thread left, Thread right) {
            return left.Equals(right);
        }

        public static bool operator !=(Thread left, Thread right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(Thread)}({_id})";
        }
    }
}

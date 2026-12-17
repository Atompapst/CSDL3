// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.Threads {
    public readonly partial struct Condition : INativeHandle, IEquatable<Condition> {
        private readonly HandleId<Opaque.SdlCondition> _id;

        internal Condition(NativePtr<Opaque.SdlCondition> handle, bool ownsHandle = false)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal Condition(NativePtr<Opaque.SdlCondition> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }
        
        internal HandleId<Opaque.SdlCondition> Id => _id;
        
        internal NativePtr<Opaque.SdlCondition> Handle => HandleTable.Resolve(_id);
        
        internal void Invalidate() {
            HandleTable.Invalidate(_id);
        }

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Mutex.DestroyCondition" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlCondition> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.DestroyCondition(handle);
            }
        }
        
        public bool Equals(Condition other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is Condition other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(Condition left, Condition right) {
            return left.Equals(right);
        }

        public static bool operator !=(Condition left, Condition right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(Condition)}({_id})";
        }
    }
}

// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL {
    public readonly partial struct SharedObject : INativeHandle, IEquatable<SharedObject> {
        private readonly HandleId<Opaque.SdlSharedObject> _id;

        internal SharedObject(NativePtr<Opaque.SdlSharedObject> handle, bool ownsHandle = false)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal SharedObject(NativePtr<Opaque.SdlSharedObject> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal HandleId<Opaque.SdlSharedObject> TableId => _id;

        internal NativePtr<Opaque.SdlSharedObject> Handle => HandleTable.Resolve(_id);

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.SharedObject.UnloadObject" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlSharedObject> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.UnloadObject(handle);
            }
        }

        public bool Equals(SharedObject other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is SharedObject other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(SharedObject left, SharedObject right) {
            return left.Equals(right);
        }

        public static bool operator !=(SharedObject left, SharedObject right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(SharedObject)}({_id})";
        }
    }
}

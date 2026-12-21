// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.Video {
    public readonly partial struct MetalView : INativeHandle, IEquatable<MetalView> {
        private readonly HandleId<CSDL.Opaque.SdlMetalView> _id;

        internal MetalView(NativePtr<CSDL.Opaque.SdlMetalView> handle, bool ownsHandle = false)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal MetalView(NativePtr<CSDL.Opaque.SdlMetalView> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal HandleId<CSDL.Opaque.SdlMetalView> TableId => _id;

        internal NativePtr<CSDL.Opaque.SdlMetalView> Handle => HandleTable.Resolve(_id);

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Metal.Metal_DestroyView" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<CSDL.Opaque.SdlMetalView> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.Metal_DestroyView(handle);
            }
        }

        public bool Equals(MetalView other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is MetalView other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(MetalView left, MetalView right) {
            return left.Equals(right);
        }

        public static bool operator !=(MetalView left, MetalView right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(MetalView)}({_id})";
        }
    }
}

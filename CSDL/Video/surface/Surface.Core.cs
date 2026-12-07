// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.Video {

    public readonly partial struct Surface : INativeHandle, IHandleOwner, IEquatable<Surface> {
        private readonly HandleId<SurfaceData> _id;

        internal Surface(NativePtr<SurfaceData> canvas, bool ownsHandle = false)
            : this(canvas, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal Surface(NativePtr<SurfaceData> canvas, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(canvas, kind, owner);
        }

        internal HandleId<SurfaceData> Id => _id;

        internal OwnerId AsOwner => _id.AsOwner;

        OwnerId IHandleOwner.AsOwner => _id.AsOwner;

        internal NativePtr<SurfaceData> Handle => HandleTable.Resolve(_id);

        internal ref SurfaceData Ref => ref Handle.AsRef();

        internal void Invalidate() {
            HandleTable.Invalidate(_id);
        }

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Surface.DestroySurface" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<SurfaceData> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.DestroySurface(handle);
            }
        }

        public bool Equals(Surface other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is Surface other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(Surface left, Surface right) {
            return left.Equals(right);
        }

        public static bool operator !=(Surface left, Surface right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(Surface)}({_id})";
        }
    }
}

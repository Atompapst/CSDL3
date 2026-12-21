// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.Video {
    public readonly partial struct CameraDevice : INativeHandle, IHandleOwner, IEquatable<CameraDevice> {
        private readonly HandleId<CSDL.Opaque.SdlCamera> _id;

        internal CameraDevice(NativePtr<CSDL.Opaque.SdlCamera> handle, bool ownsHandle = false)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal CameraDevice(NativePtr<CSDL.Opaque.SdlCamera> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal HandleId<CSDL.Opaque.SdlCamera> TableId => _id;

        internal OwnerId AsOwner => _id.AsOwner;

        OwnerId IHandleOwner.AsOwner => _id.AsOwner;

        internal NativePtr<CSDL.Opaque.SdlCamera> Handle => HandleTable.Resolve(_id);

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Camera.CloseCamera" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<CSDL.Opaque.SdlCamera> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.CloseCamera(handle);
            }
        }

        public bool Equals(CameraDevice other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is CameraDevice other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(CameraDevice left, CameraDevice right) {
            return left.Equals(right);
        }

        public static bool operator !=(CameraDevice left, CameraDevice right) {
            return !left.Equals(right);
        }
    }
}

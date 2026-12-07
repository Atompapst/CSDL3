// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.GPU {
    public readonly partial struct GPUDevice : INativeHandle, IHandleOwner, IEquatable<GPUDevice> {
        private readonly HandleId<Opaque.SdlGPUDevice> _id;

        internal GPUDevice(NativePtr<Opaque.SdlGPUDevice> handle, bool ownsHandle = true)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal GPUDevice(NativePtr<Opaque.SdlGPUDevice> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal HandleId<Opaque.SdlGPUDevice> TableId => _id;

        internal OwnerId AsOwner => _id.AsOwner;

        OwnerId IHandleOwner.AsOwner => _id.AsOwner;

        internal NativePtr<Opaque.SdlGPUDevice> Handle => HandleTable.Resolve(_id);

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.DestroyGPUDevice" />
        /// <remarks>Every resource created on this device becomes invalid.</remarks>
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlGPUDevice> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                // SDL releases the claimed windows itself on the way out, while they are still alive.
                GPUWindowClaims.Forget(_id);
                SDL.DestroyGPUDevice(handle);
            }
        }

        public bool Equals(GPUDevice other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is GPUDevice other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(GPUDevice left, GPUDevice right) {
            return left.Equals(right);
        }

        public static bool operator !=(GPUDevice left, GPUDevice right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(GPUDevice)}({_id})";
        }
    }
}

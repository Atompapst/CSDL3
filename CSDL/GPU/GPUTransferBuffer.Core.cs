// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.GPU {
    public readonly partial struct GPUTransferBuffer : INativeHandle, IEquatable<GPUTransferBuffer> {
        private readonly HandleId<Opaque.SdlGPUTransferBuffer> _id;

        internal GPUTransferBuffer(NativePtr<Opaque.SdlGPUTransferBuffer> handle, uint sizeInBytes, HandleKind kind, OwnerId owner) {
            _id = HandleTable.Acquire(handle, kind, owner);
            SizeInBytes = sizeInBytes;
        }

        internal HandleId<Opaque.SdlGPUTransferBuffer> TableId => _id;

        internal NativePtr<Opaque.SdlGPUTransferBuffer> Handle => HandleTable.Resolve(_id);

        internal NativePtr<Opaque.SdlGPUTransferBuffer> Resolve(out NativePtr<Opaque.SdlGPUDevice> device) {
            NativePtr<Opaque.SdlGPUTransferBuffer> handle = HandleTable.Resolve(_id, out nint owner);
            device = new NativePtr<Opaque.SdlGPUDevice>(owner);
            return handle;
        }

        /// <summary>
        /// The size in bytes of this transfer buffer, as given at creation time.
        /// </summary>
        public uint SizeInBytes { get; }

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.ReleaseGPUTransferBuffer" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlGPUTransferBuffer> handle, out bool ownsHandle, out nint device)) return;
            if (ownsHandle && !handle.IsNull && device != 0) {
                SDL.ReleaseGPUTransferBuffer(new NativePtr<Opaque.SdlGPUDevice>(device), handle);
            }
        }

        public bool Equals(GPUTransferBuffer other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is GPUTransferBuffer other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(GPUTransferBuffer left, GPUTransferBuffer right) {
            return left.Equals(right);
        }

        public static bool operator !=(GPUTransferBuffer left, GPUTransferBuffer right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(GPUTransferBuffer)}({_id})";
        }
    }
}

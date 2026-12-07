// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.GPU {
    public readonly partial struct GPUBuffer : INativeHandle, IEquatable<GPUBuffer> {
        private readonly HandleId<Opaque.SdlGPUBuffer> _id;

        internal GPUBuffer(GPUDevice gpuDevice, NativePtr<Opaque.SdlGPUBuffer> handle, bool ownsHandle = true) {
            _id = HandleTable.Acquire(handle, ownsHandle, gpuDevice.AsOwner);
        }

        internal HandleId<Opaque.SdlGPUBuffer> Id => _id;

        internal NativePtr<Opaque.SdlGPUBuffer> Handle => HandleTable.Resolve(_id);

        internal NativePtr<Opaque.SdlGPUBuffer> Resolve(out NativePtr<Opaque.SdlGPUDevice> device) {
            NativePtr<Opaque.SdlGPUBuffer> handle = HandleTable.Resolve(_id, out nint owner);
            device = new NativePtr<Opaque.SdlGPUDevice>(owner);
            return handle;
        }

        /// <inheritdoc cref="GPUBufferCreateInfo.Size"/>
        public uint SizeInBytes { get; }

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.ReleaseGPUBuffer" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlGPUBuffer> handle, out bool ownsHandle, out nint device)) return;
            if (ownsHandle && !handle.IsNull && device != 0) {
                SDL.ReleaseGPUBuffer(new NativePtr<Opaque.SdlGPUDevice>(device), handle);
            }
        }

        public bool Equals(GPUBuffer other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is GPUBuffer other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(GPUBuffer left, GPUBuffer right) {
            return left.Equals(right);
        }

        public static bool operator !=(GPUBuffer left, GPUBuffer right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(GPUBuffer)}({_id})";
        }
    }
}

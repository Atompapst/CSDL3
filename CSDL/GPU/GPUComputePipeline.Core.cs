// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.GPU {
    public readonly partial struct GPUComputePipeline : INativeHandle, IEquatable<GPUComputePipeline> {
        private readonly HandleId<Opaque.SdlGPUComputePipeline> _id;

        internal GPUComputePipeline(GPUDevice gpuDevice, NativePtr<Opaque.SdlGPUComputePipeline> handle, bool ownsHandle = true) {
            _id = HandleTable.Acquire(handle, ownsHandle, gpuDevice.AsOwner);
        }

        internal HandleId<Opaque.SdlGPUComputePipeline> Id => _id;

        internal NativePtr<Opaque.SdlGPUComputePipeline> Handle => HandleTable.Resolve(_id);

        internal NativePtr<Opaque.SdlGPUComputePipeline> Resolve(out NativePtr<Opaque.SdlGPUDevice> device) {
            NativePtr<Opaque.SdlGPUComputePipeline> handle = HandleTable.Resolve(_id, out nint owner);
            device = new NativePtr<Opaque.SdlGPUDevice>(owner);
            return handle;
        }

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.ReleaseGPUComputePipeline" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlGPUComputePipeline> handle, out bool ownsHandle, out nint device)) return;
            if (ownsHandle && !handle.IsNull && device != 0) {
                SDL.ReleaseGPUComputePipeline(new NativePtr<Opaque.SdlGPUDevice>(device), handle);
            }
        }

        public bool Equals(GPUComputePipeline other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is GPUComputePipeline other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(GPUComputePipeline left, GPUComputePipeline right) {
            return left.Equals(right);
        }

        public static bool operator !=(GPUComputePipeline left, GPUComputePipeline right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(GPUComputePipeline)}({_id})";
        }
    }
}

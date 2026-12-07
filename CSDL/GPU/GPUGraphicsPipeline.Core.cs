// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.GPU {
    public readonly partial struct GPUGraphicsPipeline : INativeHandle, IEquatable<GPUGraphicsPipeline> {
        private readonly HandleId<Opaque.SdlGPUGraphicsPipeline> _id;

        internal GPUGraphicsPipeline(GPUDevice gpuDevice, NativePtr<Opaque.SdlGPUGraphicsPipeline> handle, bool ownsHandle = true) {
            _id = HandleTable.Acquire(handle, ownsHandle, gpuDevice.AsOwner);
        }

        internal HandleId<Opaque.SdlGPUGraphicsPipeline> Id => _id;

        internal NativePtr<Opaque.SdlGPUGraphicsPipeline> Handle => HandleTable.Resolve(_id);

        internal NativePtr<Opaque.SdlGPUGraphicsPipeline> Resolve(out NativePtr<Opaque.SdlGPUDevice> device) {
            NativePtr<Opaque.SdlGPUGraphicsPipeline> handle = HandleTable.Resolve(_id, out nint owner);
            device = new NativePtr<Opaque.SdlGPUDevice>(owner);
            return handle;
        }

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.ReleaseGPUGraphicsPipeline" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlGPUGraphicsPipeline> handle, out bool ownsHandle, out nint device)) return;
            if (ownsHandle && !handle.IsNull && device != 0) {
                SDL.ReleaseGPUGraphicsPipeline(new NativePtr<Opaque.SdlGPUDevice>(device), handle);
            }
        }

        public bool Equals(GPUGraphicsPipeline other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is GPUGraphicsPipeline other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(GPUGraphicsPipeline left, GPUGraphicsPipeline right) {
            return left.Equals(right);
        }

        public static bool operator !=(GPUGraphicsPipeline left, GPUGraphicsPipeline right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(GPUGraphicsPipeline)}({_id})";
        }
    }
}

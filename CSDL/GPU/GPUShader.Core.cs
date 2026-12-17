// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.GPU {
    public readonly partial struct GPUShader : INativeHandle, IEquatable<GPUShader> {
        private readonly HandleId<Opaque.SdlGPUShader> _id;

        internal GPUShader(GPUDevice gpuDevice, NativePtr<Opaque.SdlGPUShader> handle, bool ownsHandle = true) {
            _id = HandleTable.Acquire(handle, ownsHandle, gpuDevice.AsOwner);
        }

        internal HandleId<Opaque.SdlGPUShader> Id => _id;

        internal NativePtr<Opaque.SdlGPUShader> Handle => HandleTable.Resolve(_id);

        internal NativePtr<Opaque.SdlGPUShader> Resolve(out NativePtr<Opaque.SdlGPUDevice> device) {
            NativePtr<Opaque.SdlGPUShader> handle = HandleTable.Resolve(_id, out nint owner);
            device = new NativePtr<Opaque.SdlGPUDevice>(owner);
            return handle;
        }

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.ReleaseGPUShader" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlGPUShader> handle, out bool ownsHandle, out nint device)) return;
            if (ownsHandle && !handle.IsNull && device != 0) {
                SDL.ReleaseGPUShader(new NativePtr<Opaque.SdlGPUDevice>(device), handle);
            }
        }

        public bool Equals(GPUShader other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is GPUShader other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(GPUShader left, GPUShader right) {
            return left.Equals(right);
        }

        public static bool operator !=(GPUShader left, GPUShader right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(GPUShader)}({_id})";
        }
    }
}

// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.GPU {
    public readonly partial struct GPUFence : INativeHandle, IEquatable<GPUFence> {
        private readonly HandleId<Opaque.SdlGPUFence> _id;

        internal GPUFence(GPUDevice gpuDevice, NativePtr<Opaque.SdlGPUFence> handle, bool ownsHandle = true) {
            _id = HandleTable.Acquire(handle, ownsHandle, gpuDevice.AsOwner);
        }

        internal HandleId<Opaque.SdlGPUFence> Id => _id;

        internal NativePtr<Opaque.SdlGPUFence> Handle => HandleTable.Resolve(_id);

        internal NativePtr<Opaque.SdlGPUFence> Resolve(out NativePtr<Opaque.SdlGPUDevice> device) {
            NativePtr<Opaque.SdlGPUFence> handle = HandleTable.Resolve(_id, out nint owner);
            device = new NativePtr<Opaque.SdlGPUDevice>(owner);
            return handle;
        }

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.ReleaseGPUFence" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlGPUFence> handle, out bool ownsHandle, out nint device)) return;
            if (ownsHandle && !handle.IsNull && device != 0) {
                SDL.ReleaseGPUFence(new NativePtr<Opaque.SdlGPUDevice>(device), handle);
            }
        }

        public bool Equals(GPUFence other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is GPUFence other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(GPUFence left, GPUFence right) {
            return left.Equals(right);
        }

        public static bool operator !=(GPUFence left, GPUFence right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(GPUFence)}({_id})";
        }
    }
}

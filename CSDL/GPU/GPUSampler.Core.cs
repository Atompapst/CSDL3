// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.GPU {
    public readonly partial struct GPUSampler : INativeHandle, IEquatable<GPUSampler> {
        private readonly HandleId<Opaque.SdlGPUSampler> _id;

        internal GPUSampler(GPUDevice gpuDevice, NativePtr<Opaque.SdlGPUSampler> handle, bool ownsHandle = true) {
            _id = HandleTable.Acquire(handle, ownsHandle, gpuDevice.AsOwner);
        }

        internal HandleId<Opaque.SdlGPUSampler> Id => _id;

        internal NativePtr<Opaque.SdlGPUSampler> Handle => HandleTable.Resolve(_id);

        internal NativePtr<Opaque.SdlGPUSampler> Resolve(out NativePtr<Opaque.SdlGPUDevice> device) {
            NativePtr<Opaque.SdlGPUSampler> handle = HandleTable.Resolve(_id, out nint owner);
            device = new NativePtr<Opaque.SdlGPUDevice>(owner);
            return handle;
        }

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.ReleaseGPUSampler" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlGPUSampler> handle, out bool ownsHandle, out nint device)) return;
            if (ownsHandle && !handle.IsNull && device != 0) {
                SDL.ReleaseGPUSampler(new NativePtr<Opaque.SdlGPUDevice>(device), handle);
            }
        }

        public bool Equals(GPUSampler other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is GPUSampler other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(GPUSampler left, GPUSampler right) {
            return left.Equals(right);
        }

        public static bool operator !=(GPUSampler left, GPUSampler right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(GPUSampler)}({_id})";
        }
    }
}

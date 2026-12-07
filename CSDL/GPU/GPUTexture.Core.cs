// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.GPU {
    public readonly partial struct GPUTexture : INativeHandle, IEquatable<GPUTexture> {
        private readonly HandleId<Opaque.SdlGPUTexture> _id;

        internal GPUTexture(GPUDevice gpuDevice, NativePtr<Opaque.SdlGPUTexture> handle, uint width, uint height, bool ownsHandle = true)
            : this(gpuDevice.AsOwner, handle, width, height, ownsHandle) { }

        internal GPUTexture(OwnerId owner, NativePtr<Opaque.SdlGPUTexture> handle, uint width, uint height, bool ownsHandle = true) {
            _id = HandleTable.Acquire(handle, ownsHandle, owner);
            Width = width;
            Height = height;
        }

        internal HandleId<Opaque.SdlGPUTexture> Id => _id;

        internal NativePtr<Opaque.SdlGPUTexture> Handle => HandleTable.Resolve(_id);

        internal NativePtr<Opaque.SdlGPUTexture> Resolve(out NativePtr<Opaque.SdlGPUDevice> device) {
            NativePtr<Opaque.SdlGPUTexture> handle = HandleTable.Resolve(_id, out nint owner);
            device = new NativePtr<Opaque.SdlGPUDevice>(owner);
            return handle;
        }

        /// <summary>The width the texture was created with.</summary>
        public uint Width { get; }

        /// <summary>The height the texture was created with.</summary>
        public uint Height { get; }

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.ReleaseGPUTexture" />
        /// <remarks>Does nothing for a swapchain texture.</remarks>
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlGPUTexture> handle, out bool ownsHandle, out nint device)) return;
            if (ownsHandle && !handle.IsNull && device != 0) {
                SDL.ReleaseGPUTexture(new NativePtr<Opaque.SdlGPUDevice>(device), handle);
            }
        }

        public bool Equals(GPUTexture other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is GPUTexture other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(GPUTexture left, GPUTexture right) {
            return left.Equals(right);
        }

        public static bool operator !=(GPUTexture left, GPUTexture right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(GPUTexture)}({_id}, {Width}x{Height})";
        }
    }
}

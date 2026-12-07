// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using CSDL.Extensions;
using System;
namespace CSDL.GPU {
    public readonly ref partial struct GPUComputePass {
        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.BeginGPUComputePass"/>
        public GPUComputePass(GPUCommandBuffer gpuCommandBuffer, GPUStorageTextureReadWriteBinding[]? storageTextureBindings = null, GPUStorageBufferReadWriteBinding[]? storageBufferBindings = null)
            : this(gpuCommandBuffer, Begin(gpuCommandBuffer, storageTextureBindings, storageBufferBindings)) { }

        private static NativePtr<Opaque.SdlGPUComputePass> Begin(GPUCommandBuffer gpuCommandBuffer, GPUStorageTextureReadWriteBinding[]? storageTextureBindings, GPUStorageBufferReadWriteBinding[]? storageBufferBindings) {
            gpuCommandBuffer.ThrowIfInvalid(nameof(gpuCommandBuffer));
            gpuCommandBuffer.EnsureNoActivePass();
            storageTextureBindings ??= Array.Empty<GPUStorageTextureReadWriteBinding>();
            storageBufferBindings ??= Array.Empty<GPUStorageBufferReadWriteBinding>();

            unsafe {
                fixed (GPUStorageTextureReadWriteBinding* ptr = storageTextureBindings) {
                    fixed (GPUStorageBufferReadWriteBinding* ptr2 = storageBufferBindings) {
                        return SDL.BeginGPUComputePass(gpuCommandBuffer.Handle,
                            ptr, (uint)storageTextureBindings.Length,
                            ptr2, (uint)storageBufferBindings.Length).ThrowIfInvalid();
                    }
                }
            }
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.BindGPUComputePipeline"/>
        public void BindComputePipeline(GPUComputePipeline pipeline) {
            pipeline.ThrowIfInvalid(nameof(pipeline));
            SDL.BindGPUComputePipeline(Handle, pipeline.Handle);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.BindGPUComputeSamplers"/>
        public void BindComputeSamplers(uint firstSlot, GPUTextureSamplerBinding[] bindings) {
            if (bindings == null || bindings.Length == 0) return;
            unsafe {
                fixed (GPUTextureSamplerBinding* ptr = bindings) {
                    SDL.BindGPUComputeSamplers(Handle, firstSlot, ptr, (uint)bindings.Length);
                }
            }
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.BindGPUComputeSamplers"/>
        public void BindComputeSamplers(uint firstSlot, GPUTexture[] textures, GPUSampler[] samplers) {
            if (textures == null || samplers == null || textures.Length == 0) return;
            if (textures.Length != samplers.Length) {
                throw new ArgumentException("Textures length must match samplers length.", nameof(textures));
            }
            unsafe {
                GPUTextureSamplerBinding[] bindings = textures.Combine(samplers);
                fixed (GPUTextureSamplerBinding* ptr = bindings) {
                    SDL.BindGPUComputeSamplers(Handle, firstSlot, ptr, (uint)bindings.Length);
                }
            }
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.BindGPUComputeStorageTextures"/>
        public void BindComputeStorageTextures(uint firstSlot, GPUTexture[] textures) {
            if (textures == null || textures.Length == 0) return;
            unsafe {
                NativePtr<Opaque.SdlGPUComputePass> pass = Handle;
                textures.WithPointers((ptr, count) => {
                    SDL.BindGPUComputeStorageTextures(pass, firstSlot, ptr, count);
                });
            }
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.BindGPUComputeStorageBuffers"/>
        public void BindComputeStorageBuffers(uint firstSlot, GPUBuffer[] buffers) {
            if (buffers == null || buffers.Length == 0) return;

            unsafe {
                NativePtr<Opaque.SdlGPUComputePass> pass = Handle;
                buffers.WithPointers((ptr, count) => {
                    SDL.BindGPUComputeStorageBuffers(pass, firstSlot, ptr, count);
                });
            }
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.DispatchGPUCompute"/>
        public void Dispatch(uint groupcountX, uint groupcountY = 1, uint groupcountZ = 1) {
            SDL.DispatchGPUCompute(Handle, groupcountX, groupcountY, groupcountZ);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.DispatchGPUComputeIndirect"/>
        public void DispatchIndirect(GPUBuffer gpuBuffer, uint offset) {
            gpuBuffer.ThrowIfInvalid(nameof(gpuBuffer));
            SDL.DispatchGPUComputeIndirect(Handle, gpuBuffer.Handle, offset);
        }

    }
}

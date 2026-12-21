// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using CSDL.Extensions;
namespace CSDL.GPU {
    public readonly partial struct GPUTexture {
        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.CreateGPUTexture"/>
        public GPUTexture(GPUDevice gpuDevice, GPUTextureCreateInfo createInfo)
            : this(gpuDevice, SDL.CreateGPUTexture(gpuDevice.Handle, in createInfo).ThrowIfInvalid(),
                   createInfo.Width, createInfo.Height) { }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.SetGPUTextureName"/>
        public void SetGPUTextureName(string name) {
            NativePtr<Opaque.SdlGPUTexture> handle = Handle;

            // Not the immediate owner: a swapchain texture hangs off its command buffer, and SDL
            // would call through that as if it were a device.
            NativePtr<Opaque.SdlGPUDevice> device = HandleTable.ResolveAncestor<Opaque.SdlGPUTexture, Opaque.SdlGPUDevice>(Id);
            if (device.IsNull) {
                throw new InvalidOperationException("This texture is not registered under a GPU device.");
            }

            SDL.SetGPUTextureName(device, handle, name);
        }
    }
}

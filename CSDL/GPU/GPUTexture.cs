// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using CSDL.Extensions;
namespace CSDL.GPU {
    public readonly partial struct GPUTexture {
        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.CreateGPUTexture"/>
        public GPUTexture(GPUDevice gpuDevice, GPUTextureCreateInfo createInfo)
            : this(gpuDevice, SDL.CreateGPUTexture(gpuDevice.Handle, in createInfo).ThrowIfInvalid(),
                   createInfo.Width, createInfo.Height) { }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.SetGPUTextureName"/>
        public void SetGPUTextureName(string name) {
            NativePtr<Opaque.SdlGPUTexture> handle = Resolve(out NativePtr<Opaque.SdlGPUDevice> device);
            SDL.SetGPUTextureName(device, handle, name);
        }
    }
}

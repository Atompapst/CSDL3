// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using CSDL.Extensions;
namespace CSDL.GPU {
    public readonly partial struct GPUBuffer {
        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.CreateGPUBuffer"/>
        public GPUBuffer(GPUDevice gpuDevice, GPUBufferCreateInfo createInfo)
            : this(gpuDevice, SDL.CreateGPUBuffer(gpuDevice.Handle, in createInfo).ThrowIfInvalid()) {
            SizeInBytes = createInfo.Size;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.SetGPUBufferName"/>
        public void SetGPUBufferName(string name) {
            NativePtr<Opaque.SdlGPUBuffer> handle = Resolve(out NativePtr<Opaque.SdlGPUDevice> device);
            SDL.SetGPUBufferName(device, handle, name);
        }
    }
}

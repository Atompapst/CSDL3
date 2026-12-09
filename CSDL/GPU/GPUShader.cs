// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using CSDL.Extensions;
namespace CSDL.GPU {
    public readonly partial struct GPUShader {
        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.CreateGPUShader"/>
        public GPUShader(GPUDevice gpuDevice, GPUShaderCreateInfo createInfo)
            : this(gpuDevice, SDL.CreateGPUShader(gpuDevice.Handle, in createInfo).ThrowIfInvalid()) { }
    }
}

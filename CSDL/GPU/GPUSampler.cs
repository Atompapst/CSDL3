// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using CSDL.Extensions;
namespace CSDL.GPU {
    public readonly partial struct GPUSampler {
        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.CreateGPUSampler"/>
        public GPUSampler(GPUDevice gpuDevice, GPUSamplerCreateInfo createInfo)
            : this(gpuDevice, SDL.CreateGPUSampler(gpuDevice.Handle, in createInfo).ThrowIfInvalid()) { }
    }
}

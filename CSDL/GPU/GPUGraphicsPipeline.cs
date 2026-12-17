// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using CSDL.Extensions;
namespace CSDL.GPU {
    public readonly partial struct GPUGraphicsPipeline {
        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.CreateGPUGraphicsPipeline"/>
        public GPUGraphicsPipeline(GPUDevice gpuDevice, in GPUGraphicsPipelineCreateInfo createInfo)
            : this(gpuDevice, SDL.CreateGPUGraphicsPipeline(gpuDevice.Handle, in createInfo).ThrowIfInvalid()) { }
    }
}

// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using CSDL.Extensions;
namespace CSDL.GPU {
    public readonly partial struct GPUComputePipeline {
        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.CreateGPUComputePipeline"/>
        public GPUComputePipeline(GPUDevice gpuDevice, GPUComputePipelineCreateInfo createInfo)
            : this(gpuDevice, SDL.CreateGPUComputePipeline(gpuDevice.Handle, in createInfo).ThrowIfInvalid()) { }
    }
}

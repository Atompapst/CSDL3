// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using CSDL.Extensions;
namespace CSDL.GPU {
    public readonly ref partial struct GPUCopyPass {
        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.BeginGPUCopyPass"/>
        public GPUCopyPass(GPUCommandBuffer buffer)
            : this(buffer, Begin(buffer)) { }

        private static NativePtr<Opaque.SdlGPUCopyPass> Begin(GPUCommandBuffer buffer) {
            buffer.ThrowIfInvalid(nameof(buffer));
            buffer.EnsureNoActivePass();
            return SDL.BeginGPUCopyPass(buffer.Handle).ThrowIfInvalid();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.DownloadFromGPUBuffer"/>
        public void DownloadFromGPUBuffer(in GPUBufferRegion source, in GPUTransferBufferLocation destination) {
            SDL.DownloadFromGPUBuffer(Handle, source, destination);
        }

    }
}

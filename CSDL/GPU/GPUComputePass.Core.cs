// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.GPU {
    public readonly ref partial struct GPUComputePass : IDisposable {
        private readonly HandleId<Opaque.SdlGPUComputePass> _id;

        internal NativePtr<Opaque.SdlGPUComputePass> Handle => HandleTable.Resolve(_id);

        public nint NativePointer => HandleTable.PointerOrZero(_id);

        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.EndGPUComputePass" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlGPUComputePass> handle, out bool owns)) return;
            if (owns && !handle.IsNull) {
                SDL.EndGPUComputePass(handle);
            }
        }

        private GPUComputePass(GPUCommandBuffer commandBuffer, NativePtr<Opaque.SdlGPUComputePass> handle) {
            // The owner link is the whole registration. It is what makes the pass go stale when its
            // command buffer is submitted, and it is also how that command buffer finds a pass the
            // caller left open - so there is nothing to tell it and nothing to take back.
            _id = HandleTable.Acquire(handle, HandleKind.Owned, commandBuffer.AsOwner);
        }
    }
}

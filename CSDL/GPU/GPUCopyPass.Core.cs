// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.GPU {
    public readonly ref partial struct GPUCopyPass : IDisposable {
        private readonly HandleId<Opaque.SdlGPUCopyPass> _id;

        internal NativePtr<Opaque.SdlGPUCopyPass> Handle => HandleTable.Resolve(_id);

        public nint NativePointer => HandleTable.PointerOrZero(_id);

        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.EndGPUCopyPass" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlGPUCopyPass> handle, out bool owns)) return;
            if (owns && !handle.IsNull) {
                SDL.EndGPUCopyPass(handle);
            }
        }

        private GPUCopyPass(GPUCommandBuffer commandBuffer, NativePtr<Opaque.SdlGPUCopyPass> handle) {
            // The owner link is the whole registration. It is what makes the pass go stale when its
            // command buffer is submitted, and it is also how that command buffer finds a pass the
            // caller left open - so there is nothing to tell it and nothing to take back.
            _id = HandleTable.Acquire(handle, HandleKind.Owned, commandBuffer.AsOwner);
        }
    }
}

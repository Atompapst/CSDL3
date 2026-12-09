// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using CSDL.Extensions;

namespace CSDL.GPU {
    public readonly partial struct GPUCommandBuffer {
        /// <summary>
        /// Begins a render pass scoped to this command buffer. Dispose (or use in a <c>using</c> block)
        /// to end the pass via <see cref="CSDL.Internal.Docs.GPU.EndGPURenderPass"/>.
        /// </summary>
        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.BeginGPURenderPass"/>
        public GPURenderPass BeginRenderPass(GPUColorTargetInfo[]? colorTargetInfos = null, GPUDepthStencilTargetInfo? depthStencilTargetInfo = null) {
            return new GPURenderPass(this, colorTargetInfos, depthStencilTargetInfo);
        }

        /// <summary>
        /// Begins a compute pass scoped to this command buffer. Dispose (or use in a <c>using</c> block)
        /// to end the pass via <see cref="CSDL.Internal.Docs.GPU.EndGPUComputePass"/>.
        /// </summary>
        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.BeginGPUComputePass"/>
        public GPUComputePass BeginComputePass(GPUStorageTextureReadWriteBinding[]? storageTextureBindings = null, GPUStorageBufferReadWriteBinding[]? storageBufferBindings = null) {
            return new GPUComputePass(this, storageTextureBindings, storageBufferBindings);
        }

        /// <summary>
        /// Begins a copy pass scoped to this command buffer. Dispose (or use in a <c>using</c> block)
        /// to end the pass via <see cref="CSDL.Internal.Docs.GPU.EndGPUCopyPass"/>.
        /// </summary>
        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.BeginGPUCopyPass"/>
        public GPUCopyPass BeginCopyPass() {
            return new GPUCopyPass(this);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.SubmitGPUCommandBufferAndAcquireFence"/>
        /// <remarks>
        ///     Retires this handle, and every copy of it, before SDL is even called: SDL invalidates a
        ///     command buffer on a submission attempt including a failed one, so there is no state in
        ///     which the buffer is both submitted and still usable.
        /// </remarks>
        public GPUFence SubmitAndAcquireFence() {
            Recording open = Inspect();
            ThrowIfPassOpen(open);

            // The device comes out of the owner link, so it has to be read while the buffer is still
            // live. The fence needs it as an owner of its own.
            GPUDevice gpuDevice = Device;

            HandleTable.Release(_id, out NativePtr<Opaque.SdlGPUCommandBuffer> handle, out _);
            CloseRecording(open);

            return new GPUFence(gpuDevice, SDL.SubmitGPUCommandBufferAndAcquireFence(handle).ThrowIfInvalid());
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.SubmitGPUCommandBufferAndAcquireFence"/>
        public GPUFence SubmitAndAcquireFence(GPUDevice gpuDevice) {
            gpuDevice.ThrowIfInvalid(nameof(gpuDevice));
            if (gpuDevice != Device) {
                throw new ArgumentException("The fence must belong to the device that acquired this command buffer.", nameof(gpuDevice));
            }

            return SubmitAndAcquireFence();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.BlitGPUTexture"/>
        public void BlitGPUTexture(GPUBlitInfo info) {
            NativePtr<Opaque.SdlGPUCommandBuffer> handle = Handle;
            EnsureOutsidePass();
            SDL.BlitGPUTexture(handle, info);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.GenerateMipmapsForGPUTexture"/>
        public void GenerateMipmaps(GPUTexture texture) {
            texture.ThrowIfInvalid(nameof(texture));
            NativePtr<Opaque.SdlGPUCommandBuffer> handle = Handle;
            EnsureOutsidePass();
            SDL.GenerateMipmapsForGPUTexture(handle, texture.Handle);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.InsertGPUDebugLabel"/>
        public void InsertDebugLabel(string text) {
            SDL.InsertGPUDebugLabel(Handle, text);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.PushGPUDebugGroup"/>
        public void PushDebugGroup(string name) {
            SDL.PushGPUDebugGroup(Handle, name);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.PopGPUDebugGroup"/>
        public void PopDebugGroup() {
            SDL.PopGPUDebugGroup(Handle);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.SubmitGPUCommandBuffer"/>
        /// <returns>
        ///     <see langword="false"/> if this buffer was already submitted, canceled or disposed - by
        ///     this handle or by any copy of it - and nothing was sent.
        /// </returns>
        public bool Submit() {
            Recording open = Inspect();
            ThrowIfPassOpen(open);

            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlGPUCommandBuffer> handle, out _)) return false;

            CloseRecording(open);
            return SDL.SubmitGPUCommandBuffer(handle).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.CancelGPUCommandBuffer"/>
        /// <remarks>Cancelling a buffer that is already finished does nothing.</remarks>
        public void Cancel() {
            Recording open = Inspect();
            ThrowIfPassOpen(open);

            if (open.HasSwapchainTexture) {
                throw new InvalidOperationException("A command buffer that acquired a swapchain texture must be submitted, not canceled.");
            }

            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlGPUCommandBuffer> handle, out _)) return;

            SDL.CancelGPUCommandBuffer(handle).LogIfFalse();
        }

        /// <summary>Rejects opening a second pass, before any native call is made.</summary>
        /// <exception cref="ObjectDisposedException">The buffer is already finished.</exception>
        internal void EnsureNoActivePass() {
            _ = Handle;
            if (Inspect().HasPass) {
                throw new InvalidOperationException("A GPU command buffer can only have one active pass.");
            }
        }

        /// <summary>Rejects a command that SDL only accepts between passes.</summary>
        /// <exception cref="ObjectDisposedException">The buffer is already finished.</exception>
        internal void EnsureOutsidePass() {
            _ = Handle;
            if (Inspect().HasPass) {
                throw new InvalidOperationException("This command is only valid outside a GPU pass.");
            }
        }

        private static void ThrowIfPassOpen(Recording open) {
            if (open.HasPass) {
                throw new InvalidOperationException("End the active GPU pass before submitting or canceling its command buffer.");
            }
        }
    }
}

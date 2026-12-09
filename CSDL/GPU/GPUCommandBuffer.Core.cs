// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using CSDL.Extensions;

namespace CSDL.GPU {
    public readonly partial struct GPUCommandBuffer : INativeHandle, IEquatable<GPUCommandBuffer> {
        private readonly HandleId<Opaque.SdlGPUCommandBuffer> _id;
        private static readonly ushort RenderPassTag = HandleTable.TagOf<Opaque.SdlGPURenderPass>();
        private static readonly ushort CopyPassTag = HandleTable.TagOf<Opaque.SdlGPUCopyPass>();
        private static readonly ushort ComputePassTag = HandleTable.TagOf<Opaque.SdlGPUComputePass>();
        private static readonly ushort TextureTag = HandleTable.TagOf<Opaque.SdlGPUTexture>();

        internal GPUCommandBuffer(NativePtr<Opaque.SdlGPUCommandBuffer> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal HandleId<Opaque.SdlGPUCommandBuffer> TableId => _id;

        internal OwnerId AsOwner => _id.AsOwner;

        internal NativePtr<Opaque.SdlGPUCommandBuffer> Handle => HandleTable.Resolve(_id);

        internal GPUDevice Device {
            get {
                HandleTable.Resolve(_id, out nint device);
                return new GPUDevice(new NativePtr<Opaque.SdlGPUDevice>(device), HandleKind.Borrowed);
            }
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.AcquireGPUCommandBuffer" />
        public GPUCommandBuffer(GPUDevice gpuDevice)
            : this(Acquire(gpuDevice), HandleKind.Owned, gpuDevice.AsOwner) { }

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <summary>
        ///     Finishes this command buffer the way the caller most likely meant.
        /// </summary>
        /// <remarks>Submits if a swapchain texture was acquired, otherwise cancels.</remarks>
        public void Dispose() {
            // While the buffer is still live - its children stop resolving the moment its slot goes.
            Recording open = Inspect();

            // A pass is a child of this buffer, so it can only be released - and ended - while this
            // slot is still live. SDL refuses (or, without debug checks, corrupts) a submit or cancel
            // with a pass still open.
            EndOpenPass(open);

            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlGPUCommandBuffer> handle, out _)) return;

            CloseRecording(open);
            if (handle.IsNull) return;

            if (open.HasSwapchainTexture) {
                SDL.SubmitGPUCommandBuffer(handle).LogIfFalse();
            } else {
                SDL.CancelGPUCommandBuffer(handle).LogIfFalse();
            }
        }

        public bool Equals(GPUCommandBuffer other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is GPUCommandBuffer other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(GPUCommandBuffer left, GPUCommandBuffer right) {
            return left.Equals(right);
        }

        public static bool operator !=(GPUCommandBuffer left, GPUCommandBuffer right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(GPUCommandBuffer)}({_id})";
        }

        private static NativePtr<Opaque.SdlGPUCommandBuffer> Acquire(GPUDevice gpuDevice) {
            gpuDevice.ThrowIfInvalid(nameof(gpuDevice));
            return SDL.AcquireGPUCommandBuffer(gpuDevice.Handle).ThrowIfInvalid();
        }

        private readonly struct Recording {
            internal Recording(ushort passTag, long passId, long swapchainTextureId) {
                PassTag = passTag;
                PassId = passId;
                SwapchainTextureId = swapchainTextureId;
            }

            internal readonly ushort PassTag;

            internal readonly long PassId;

            internal readonly long SwapchainTextureId;

            internal bool HasPass => PassTag != 0;

            internal bool HasSwapchainTexture => SwapchainTextureId != 0;
        }

        private Recording Inspect() {
            Span<HandleTable.OwnedEntry> owned = stackalloc HandleTable.OwnedEntry[4];
            int count = HandleTable.FindOwned(_id.AsOwner, owned);

            ushort passTag = 0;
            long passId = 0;
            long textureId = 0;

            for (int i = 0; i < count; i++) {
                HandleTable.OwnedEntry entry = owned[i];
                if (entry.Tag == RenderPassTag || entry.Tag == CopyPassTag || entry.Tag == ComputePassTag) {
                    passTag = entry.Tag;
                    passId = entry.Id;
                } else if (entry.Tag == TextureTag) {
                    textureId = entry.Id;
                }
            }

            return new Recording(passTag, passId, textureId);
        }

        private static void CloseRecording(Recording open) {
            if (open.HasSwapchainTexture) {
                HandleTable.Invalidate(new HandleId<Opaque.SdlGPUTexture>(open.SwapchainTextureId));
            }
        }

        /// <summary>
        ///     Ends the pass <paramref name="open" /> found. Must run before this buffer's own slot is
        ///     released: the pass is owned by it and stops being releasable the moment it goes.
        /// </summary>
        private static void EndOpenPass(Recording open) {
            if (!open.HasPass) return;

            if (open.PassTag == RenderPassTag) {
                HandleId<Opaque.SdlGPURenderPass> id = new HandleId<Opaque.SdlGPURenderPass>(open.PassId);
                if (HandleTable.Release(id, out NativePtr<Opaque.SdlGPURenderPass> pass, out _)) {
                    SDL.EndGPURenderPass(pass);
                }
            } else if (open.PassTag == CopyPassTag) {
                HandleId<Opaque.SdlGPUCopyPass> id = new HandleId<Opaque.SdlGPUCopyPass>(open.PassId);
                if (HandleTable.Release(id, out NativePtr<Opaque.SdlGPUCopyPass> pass, out _)) {
                    SDL.EndGPUCopyPass(pass);
                }
            } else if (open.PassTag == ComputePassTag) {
                HandleId<Opaque.SdlGPUComputePass> id = new HandleId<Opaque.SdlGPUComputePass>(open.PassId);
                if (HandleTable.Release(id, out NativePtr<Opaque.SdlGPUComputePass> pass, out _)) {
                    SDL.EndGPUComputePass(pass);
                }
            }
        }
    }
}

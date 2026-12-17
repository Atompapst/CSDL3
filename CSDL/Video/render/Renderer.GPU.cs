// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using CSDL.Extensions;
using CSDL.GPU;

namespace CSDL.Video {
    public readonly partial struct Renderer {
        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetGPURendererDevice"/>
        /// <returns>The device this renderer draws with, or <see langword="default"/> if it is not a GPU renderer.</returns>
        public GPUDevice GPUDevice => GetGPUDevice();

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.CreateGPURenderer"/>
        /// <param name="device">the GPU device to render with, or <see langword="default"/> to let SDL create one.
        /// A device created by SDL is owned by the renderer and can be read back from <see cref="GPUDevice"/>.</param>
        /// <param name="window">the window to display in, or <see langword="default"/> for an offscreen renderer.
        /// In that case set a render target with <see cref="SetTarget"/> before drawing.</param>
        /// <remarks>
        ///     When a <paramref name="window"/> is given it owns the renderer, exactly as it does for a
        ///     2D one. An offscreen renderer has no owner and has to be disposed on its own.
        /// </remarks>
        public Renderer(GPUDevice device = default, Window window = default)
            : this(CreateGPURenderer(device, window), HandleKind.Owned, window.AsOwner, outlivesWindow: true) { }

        private static NativePtr<CSDL.Opaque.SdlRenderer> CreateGPURenderer(GPUDevice device, Window window) {
            return SDL.CreateGPURenderer(
                device.IsDefault ? NativePtr<CSDL.Opaque.SdlGPUDevice>.Zero : device.Handle,
                window.IsDefault ? NativePtr<CSDL.Opaque.SdlWindow>.Zero : window.Handle).ThrowIfInvalid();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetGPURendererDevice"/>
        private GPUDevice GetGPUDevice() {
            // The wrapper handed out here never owns the device. One the caller passed in is already
            // known, so this is a view of the caller's handle and keeps its lifetime. One SDL created
            // itself is destroyed by SDL_DestroyRenderer (SDL_render_gpu.c GPU_DestroyRenderer), so
            // it is registered under this renderer and goes stale with it - together with every
            // shader, buffer or texture made from it.
            return new GPUDevice(SDL.GetGPURendererDevice(Handle), HandleKind.Borrowed, AsOwner);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetRenderMetalCommandEncoder"/>
        public IntPtr GetMetalCommandEncoder() {
            IntPtr ptr = SDL.GetRenderMetalCommandEncoder(Handle);
            return ptr;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetRenderMetalLayer"/>
        public IntPtr GetRenderMetalLayer() {
            IntPtr ptr = SDL.GetRenderMetalLayer(Handle);
            return ptr;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.AddVulkanRenderSemaphores"/>
        public void AddVulkanSemaphores(uint waitStageMask, long waitSemaphore, long signalSemaphore) {
            SDL.AddVulkanRenderSemaphores(Handle, waitStageMask, waitSemaphore, signalSemaphore).ThrowIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.CreateGPURenderState"/>
        public GPURenderState CreateGPUState(GPUShader fragmentShader, GPUTextureSamplerBinding[]? samplerBindings = null, GPUTexture[]? storageTextures = null, GPUBuffer[]? storageBuffers = null) {
            return new GPURenderState(this, fragmentShader, samplerBindings, storageTextures, storageBuffers);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetGPURenderState"/>
        public bool SetGPUState(GPURenderState? state) {
            return SDL.SetGPURenderState(Handle, state?.Handle ?? NativePtr<CSDL.Opaque.SdlGPURenderState>.Zero).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GDKResumeRenderer"/>
        /// <remarks>
        /// Only exported by GDK (Xbox) builds of SDL; calling this against a non-GDK native
        /// library throws an <see cref="System.EntryPointNotFoundException"/>.
        /// </remarks>
        public void GdkResume() {
            SDL.GDKResumeRenderer(Handle);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GDKSuspendRenderer"/>
        /// <remarks>
        /// Only exported by GDK (Xbox) builds of SDL; calling this against a non-GDK native
        /// library throws an <see cref="System.EntryPointNotFoundException"/>.
        /// </remarks>
        public void GdkSuspend() {
            SDL.GDKSuspendRenderer(Handle);
        }

        private static string[] GetDrivers() {
            int count = SDL.GetNumRenderDrivers();
            string[] drivers = new string[count];
            for (int i = 0; i < count; i++) {
                drivers[i] = SDL.GetRenderDriver(i).ToUtf8StringOrLog() ?? string.Empty;
            }
            return drivers;
        }
    }
}

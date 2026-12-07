// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using CSDL.Extensions;
using CSDL.Video;

namespace CSDL.GPU {
    
    public readonly partial struct GPUDevice {
        /// <summary>
        /// Get the GPU drivers compiled into SDL.
        /// </summary>
        /// <seealso cref="CSDL.Internal.Docs.GPU.GetNumGPUDrivers">GetNumGPUDrivers</seealso>
        /// <seealso cref="CSDL.Internal.Docs.GPU.GetGPUDriver">GetGPUDriver</seealso>
        public static string[] Drivers => GetDrivers();
        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.GetGPUShaderFormats"/>
        public GPUShaderFormat ActiveDrivers => SDL.GetGPUShaderFormats(Handle);

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.GetGPUDeviceDriver"/>
        public string? Driver => SDL.GetGPUDeviceDriver(Handle).ToUtf8StringOrLog();

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.GetGPUDeviceProperties"/>
        /// <remarks>
        /// The returned group is owned by SDL and describes this device; it is read-only and must
        /// not be disposed.
        /// </remarks>
        public GPUDeviceInfo Info => new GPUDeviceInfo(SDL.GetGPUDeviceProperties(Handle));
        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.CreateGPUDevice"/>
        public GPUDevice(GPUShaderFormat shaderFormat, bool debug = false, string? name = null)
            : this(SDL.CreateGPUDevice(shaderFormat, debug, name).ThrowIfInvalid(), HandleKind.Owned) { }
        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.CreateGPUDeviceWithProperties"/>
        public GPUDevice(GPUDeviceProperties properties)
            : this(SDL.CreateGPUDeviceWithProperties(properties.Handle).ThrowIfInvalid(), HandleKind.Owned) { }


        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.ClaimWindowForGPUDevice"/>
        /// <remarks>
        ///     Disposing <paramref name="window"/> releases it from this device first, so window and
        ///     device can be disposed in either order. (SDL itself does not: a device destroyed after
        ///     its claimed window reads the freed window.)
        /// </remarks>
        public void ClaimWindow(Window window) {
            NativePtr<Opaque.SdlWindow> windowHandle = window.Handle;
            if (!SDL.ClaimWindowForGPUDevice(Handle, windowHandle)) {
                Error.ThrowIfError(nameof(ClaimWindow));
                return;
            }

            GPUWindowClaims.Add(_id, windowHandle.Ptr);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.ReleaseWindowFromGPUDevice"/>
        /// <remarks>Does nothing for a window that was already disposed - that released it.</remarks>
        public void ReleaseWindow(Window window) {
            nint windowPointer = window.NativePointer;
            if (windowPointer == 0) return;

            GPUWindowClaims.Remove(_id, windowPointer);
            SDL.ReleaseWindowFromGPUDevice(Handle, new NativePtr<Opaque.SdlWindow>(windowPointer));
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.GPUSupportsProperties"/>
        public static bool SupportsProperties(GPUDeviceProperties properties) {
            return SDL.GPUSupportsProperties(properties.Handle);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.GPUSupportsShaderFormats"/>
        public static bool SupportsShaderFormats(GPUShaderFormat formatFlags, string? name = null) {
            return SDL.GPUSupportsShaderFormats(formatFlags, name);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.GDKResumeGPU"/>
        /// <remarks>
        /// Only exported by GDK (Xbox) builds of SDL; calling this against a non-GDK native
        /// library throws an <see cref="System.EntryPointNotFoundException"/>.
        /// </remarks>
        public void GdkResume() {
            SDL.GDKResumeGPU(Handle);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.GDKSuspendGPU"/>
        /// <remarks>
        /// Only exported by GDK (Xbox) builds of SDL; calling this against a non-GDK native
        /// library throws an <see cref="System.EntryPointNotFoundException"/>.
        /// </remarks>
        public void GdkSuspend() {
            SDL.GDKSuspendGPU(Handle);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.GPUTextureSupportsFormat"/>
        public bool TextureSupportsFormat(GPUTextureFormat format, GPUTextureType type, GPUTextureUsageFlags usage) {
            return SDL.GPUTextureSupportsFormat(Handle, format, type, usage);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.GPUTextureSupportsSampleCount"/>
        public bool TextureSupportsSampleCount(GPUTextureFormat format, GPUSampleCount sampleCount) {
            return SDL.GPUTextureSupportsSampleCount(Handle, format, sampleCount);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.SetGPUAllowedFramesInFlight"/>
        public bool SetAllowedFramesInFlight(uint allowedFramesInFlight) {
            return SDL.SetGPUAllowedFramesInFlight(Handle, allowedFramesInFlight).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.WaitForGPUIdle"/>
        public bool WaitForIdle() {
            return SDL.WaitForGPUIdle(Handle).LogIfFalse();
        }

        /// <seealso cref="CSDL.Internal.Docs.GPU.GetNumGPUDrivers">GetNumGPUDrivers</seealso>
        /// <seealso cref="CSDL.Internal.Docs.GPU.GetGPUDriver">GetGPUDriver</seealso>
        private static string[] GetDrivers() {
            int count = SDL.GetNumGPUDrivers();
            string[] formats = new string[count];
            for (int i = 0; i < count; i++) {
                formats[i] = SDL.GetGPUDriver(i).ToUtf8StringOrLog() ?? string.Empty;
            }
            return formats;
        }

    }
}

// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using CSDL.Extensions;
using CSDL.GPU;
using CSDL.Video;
using CSDL3.Tests.TestSupport;
using Assert = Xunit.Assert;

namespace CSDL3.Tests.GPU {
    /// <summary>
    ///     GPU resources whose lifetime SDL ties to something other than their device: the swapchain
    ///     texture to its command buffer, a claim to its window - and pointer arrays SDL reads without
    ///     NULL checks.
    /// </summary>
    [Collection(SdlCollection.Name)]
    public sealed class GPUOwnershipTests : VideoSubsystemScope {
        private const GPUShaderFormat AnyFormat = GPUShaderFormat.Spirv | GPUShaderFormat.Dxil | GPUShaderFormat.Msl;

        [Fact]
        public unsafe void PointerArrays_RejectDefaultElements() {
            GPUBuffer[] buffers = { default };
            bool called = false;

            ObjectDisposedException error = Assert.Throws<ObjectDisposedException>(() =>
                buffers.WithPointers((_, _) => called = true));

            Assert.Contains("Element 0", error.Message);
            Assert.False(called);
        }

        [Fact]
        public unsafe void PointerArrays_RejectADisposedBuffer() {
            if (!TryCreateDevice(out GPUDevice device)) return;
            using (device) {
                GPUBufferCreateInfo info = new GPUBufferCreateInfo {
                    Usage = GPUBufferUsageFlags.GraphicsStorageRead, Size = 64
                };
                using GPUBuffer live = new GPUBuffer(device, info);
                GPUBuffer disposed = new GPUBuffer(device, info);
                disposed.Dispose();

                GPUBuffer[] buffers = { live, disposed };
                ObjectDisposedException error = Assert.Throws<ObjectDisposedException>(() =>
                    buffers.WithPointers((_, _) => { }));
                Assert.Contains("Element 1", error.Message);
            }
        }

        [Fact]
        public void AClaimedWindow_CanBeDisposedBeforeItsDevice() {
            if (!TryCreateDevice(out GPUDevice device)) return;
            Window window = new Window("CSDL3 claim", 32, 32, WindowFlags.Hidden);
            nint windowPointer = window.NativePointer;

            device.ClaimWindow(window);
            Assert.True(GPUWindowClaims.IsClaimed(windowPointer));

            // Window.Dispose releases the claim before SDL_DestroyWindow, so destroying the device
            // afterwards no longer reads the freed window.
            window.Dispose();
            Assert.False(GPUWindowClaims.IsClaimed(windowPointer));

            // Releasing a disposed window is a no-op instead of ObjectDisposedException.
            device.ReleaseWindow(window);
            device.Dispose();
        }

        [Fact]
        public void AChildWindow_IsReleasedWhenItsParentIsDisposed() {
            if (!TryCreateDevice(out GPUDevice device)) return;
            using (device) {
                Window parent = new Window("CSDL3 parent", 32, 32, WindowFlags.Hidden);
                Window child = new Window("CSDL3 child", 32, 32, WindowFlags.Hidden);
                child.SetWindowParent(parent);
                nint childPointer = child.NativePointer;

                device.ClaimWindow(child);
                Assert.True(GPUWindowClaims.IsClaimed(childPointer));

                // SDL_DestroyWindow takes the child along.
                parent.Dispose();
                Assert.False(GPUWindowClaims.IsClaimed(childPointer));
                Assert.False(child.IsValid);
            }
        }

        [Fact]
        public void ADeviceDisposedFirst_ForgetsItsClaims() {
            if (!TryCreateDevice(out GPUDevice device)) return;
            using Window window = new Window("CSDL3 claim", 32, 32, WindowFlags.Hidden);
            nint windowPointer = window.NativePointer;

            device.ClaimWindow(window);
            device.Dispose();

            // SDL released the window while destroying the device; nothing is left to release.
            Assert.False(GPUWindowClaims.IsClaimed(windowPointer));
        }

        [Fact]
        public void ASwapchainTexture_IsAViewUnderItsCommandBuffer() {
            if (!TryCreateDevice(out GPUDevice device)) return;
            Window window = new Window("CSDL3 swapchain", 32, 32, WindowFlags.Hidden);
            GPURenderer renderer = new GPURenderer(device, window);
            try {
                GPUCommandBuffer buffer = renderer.AcquireCommandBuffer();
                if (!renderer.AcquireSwapchainTexture(buffer, out GPUTexture texture) || texture.IsDefault) {
                    buffer.Cancel();
                    return; // no swapchain image for a hidden window on this backend
                }

                // Its owner is the command buffer; naming it used to hand that to SDL as the device.
                texture.SetGPUTextureName("csdl-swapchain");

                // Disposing the view must not retire anything SDL still owns.
                texture.Dispose();
                Assert.True(texture.IsValid);

                Assert.True(buffer.Submit());
                Assert.False(texture.IsValid);
            } finally {
                renderer.Dispose();
                window.Dispose();
                device.Dispose();
            }
        }

        private static bool TryCreateDevice(out GPUDevice device) {
            try {
                device = new GPUDevice(AnyFormat);
                return true;
            } catch (CSDL.SDLException) {
                device = default;
                return false; // no GPU backend here
            }
        }
    }
}

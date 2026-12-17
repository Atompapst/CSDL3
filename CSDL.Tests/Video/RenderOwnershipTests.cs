// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using CSDL.GPU;
using CSDL.Video;
using CSDL3.Tests.TestSupport;

namespace CSDL3.Tests.Video {
    /// <summary>
    ///     Owner links the render API has to set up so that a handle goes stale when SDL frees the
    ///     resource behind it. Without them the handle keeps resolving to freed memory.
    /// </summary>
    [Collection(SdlCollection.Name)]
    public sealed class RenderOwnershipTests : VideoSubsystemScope {
        [Fact]
        public void ARendererFromProperties_IsOwnedByTheSurfaceItDrawsInto() {
            using Surface surface = new Surface(16, 16, PixelFormat.Argb8888);
            Renderer renderer;
            using (RendererCreateProperties properties = new RendererCreateProperties()) {
                Assert.True(properties.Surface.Set(surface.NativePointer));
                renderer = new Renderer(properties);
            }

            using Texture texture = new Texture(renderer, 4, 4, PixelFormat.Argb8888, TextureAccess.Static);
            Assert.True(texture.IsValid);

            // Exactly as with new Renderer(surface): the surface is the root of the chain.
            surface.Dispose();
            Assert.False(renderer.IsValid);
            Assert.False(texture.IsValid);
        }

        [Fact]
        public void SetSoftwareTarget_MovesTheRendererUnderTheNewSurface() {
            // Added after SDL 3.4; the bundled runtime may predate it.
            if (!NativeExports.Sdl("SDL_SetSoftwareRendererSurface")) return;

            using Surface first = new Surface(16, 16, PixelFormat.Argb8888);
            using Surface second = new Surface(16, 16, PixelFormat.Argb8888);
            Renderer renderer = new Renderer(first);

            Assert.True(renderer.SetSoftwareTarget(second));

            // SDL no longer draws into the first surface, so freeing it must not kill the renderer...
            first.Dispose();
            Assert.True(renderer.IsValid);

            // ...but freeing the one it now draws into must.
            second.Dispose();
            Assert.False(renderer.IsValid);
        }

        [Fact]
        public void LockToSurface_TheSurfaceGoesStaleOnUnlock() {
            using Surface target = new Surface(16, 16, PixelFormat.Argb8888);
            using Renderer renderer = new Renderer(target);
            using Texture texture = new Texture(renderer, 8, 8, PixelFormat.Argb8888, TextureAccess.Streaming);

            Surface locked = texture.LockToSurface(null);
            Surface copy = locked;
            Assert.True(locked.IsValid);
            Assert.Equal(8, locked.Width);

            // SDL_UnlockTexture destroys the locked surface.
            texture.Unlock();
            Assert.False(locked.IsValid);
            Assert.False(copy.IsValid);
            Assert.Throws<ObjectDisposedException>(() => locked.Width);

            // Locking again hands out a fresh, live surface.
            Surface again = texture.LockToSurface(null);
            Assert.True(again.IsValid);
            texture.Unlock();
        }

        [Fact]
        public void LockToSurface_TheSurfaceGoesStaleWithTheTexture() {
            using Surface target = new Surface(16, 16, PixelFormat.Argb8888);
            using Renderer renderer = new Renderer(target);
            Texture texture = new Texture(renderer, 8, 8, PixelFormat.Argb8888, TextureAccess.Streaming);

            Surface locked = texture.LockToSurface(null);
            texture.Dispose();

            Assert.False(locked.IsValid);
        }

        [Fact]
        public void AGPURenderersOwnDevice_GoesStaleWithTheRenderer() {
            Renderer renderer;
            try {
                renderer = new Renderer(default(GPUDevice), default(Window));
            } catch (CSDL.SDLException) {
                return; // no GPU backend here
            }

            GPUDevice device = renderer.GPUDevice;
            Assert.True(device.IsValid);

            // SDL created this device itself, and GPU_DestroyRenderer destroys it.
            renderer.Dispose();
            Assert.False(device.IsValid);
        }

        [Fact]
        public void AGPURenderersExternalDevice_StaysTheCallersHandle() {
            GPUDevice device;
            try {
                device = new GPUDevice(GPUShaderFormat.Spirv | GPUShaderFormat.Dxil | GPUShaderFormat.Msl);
            } catch (CSDL.SDLException) {
                return; // no GPU backend here
            }

            using (device) {
                Renderer renderer = new Renderer(device, default(Window));
                Assert.Equal(device, renderer.GPUDevice);

                renderer.Dispose();
                Assert.True(device.IsValid);
            }
        }
    }
}

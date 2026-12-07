// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System.Runtime.CompilerServices;
using CSDL.GPU;
using CSDL.Video;
using CSDL3.Tests.TestSupport;
using Assert = Xunit.Assert;

namespace CSDL3.Tests.Video {
    /// <summary>
    ///     The remaining video-side handles as value types: the camera, the two platform views, and
    ///     the GPU render state.
    /// </summary>
    /// <remarks>
    ///     Three of these need hardware or a platform a test machine does not have - a camera, a Metal
    ///     surface, a GPU renderer - so what runs here is the zero value plus the one ownership
    ///     decision that came out of reading SDL's source: the render state belongs to its renderer,
    ///     and the two views deliberately belong to nobody.
    /// </remarks>
    [Collection(SdlCollection.Name)]
    public sealed class VideoResourceHandleTests {
        [Fact]
        public void EachOfTheseIsAnEightByteValue() {
            Assert.Equal(sizeof(long), Unsafe.SizeOf<CameraDevice>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<MetalView>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<GLContext>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<GPURenderState>());
        }

        [Fact]
        public void TheDefaultHandlesAreInert() {
            Assert.True(default(CameraDevice).IsDefault);
            Assert.True(default(MetalView).IsDefault);
            Assert.True(default(GLContext).IsDefault);
            Assert.True(default(GPURenderState).IsDefault);

            Assert.False(default(CameraDevice).IsValid);
            Assert.False(default(MetalView).IsValid);
            Assert.False(default(GLContext).IsValid);
            Assert.False(default(GPURenderState).IsValid);

            default(CameraDevice).Dispose();
            default(MetalView).Dispose();
            default(GLContext).Dispose();
            default(GPURenderState).Dispose();

            Assert.Throws<ObjectDisposedException>(() => default(MetalView).Layer);
            Assert.Throws<ObjectDisposedException>(() => default(CameraDevice).Id);
            // Non-empty on purpose: these methods short-circuit on an empty array before they ever
            // look at the handle, so an empty one would prove nothing.
            Assert.Throws<ObjectDisposedException>(() => default(GPURenderState).SetSamplerBindings(new GPUTextureSamplerBinding[1]));
        }

        [Fact]
        public void AGLContextOutlivesItsWindow_BecauseSdlDoesNotDestroyItWithIt() {
            // Read out of SDL_video.c: SDL_DestroyWindow only makes the context non-current, it never
            // destroys it. Wiring the window as owner would have been wrong - a context may legally be
            // made current on a different window afterwards - so this asserts the absence of a cascade.
            using Window window = new Window("video-res/gl", 32, 32, WindowFlags.Hidden | WindowFlags.Opengl);

            GLContext context;
            try {
                context = window.CreateOpenGLContext();
            } catch (CSDL.SDLException) {
                return; // no GL on this machine; nothing to assert
            }

            using (context) {
                Assert.True(context.IsValid);
                window.Dispose();

                // Still ours to destroy - and that is the point.
                Assert.True(context.IsValid);
            }

            Assert.False(context.IsValid);
        }

        [Fact]
        public void AGLContextHandle_RetiresForEveryCopy() {
            using Window window = new Window("video-res/gl-copies", 32, 32, WindowFlags.Hidden | WindowFlags.Opengl);

            GLContext context;
            try {
                context = window.CreateOpenGLContext();
            } catch (CSDL.SDLException) {
                return;
            }

            GLContext copy = context;
            Assert.Equal(context, copy);

            context.Dispose();

            Assert.False(context.IsValid);
            Assert.False(copy.IsValid);
            copy.Dispose(); // must not destroy it a second time
        }

        [Fact]
        public void ADestroyedHandleIsNotTheZeroHandle() {
            // The distinction the whole `default instead of Nullable` decision rests on, restated for
            // this corner: "never given one" and "had one, it is gone" have to stay tellable apart.
            using Window window = new Window("video-res/distinction", 32, 32, WindowFlags.Hidden | WindowFlags.Opengl);

            GLContext context;
            try {
                context = window.CreateOpenGLContext();
            } catch (CSDL.SDLException) {
                return;
            }

            Assert.False(context.IsDefault);
            context.Dispose();

            Assert.False(context.IsValid);
            Assert.False(context.IsDefault);
            Assert.NotEqual(default, context);
        }

        [Fact]
        public void ARenderStateThatWasNeverCreated_CannotReachSdl() {
            // The owner edge this step adds - GPURenderState -> Renderer - cannot be exercised here:
            // creating one needs a GPU renderer and a fragment shader, and a test machine has neither.
            // What is checkable is the half that protects the same paths: every operation goes through
            // the handle, so a state that has no renderer behind it throws instead of letting SDL read
            // through the renderer pointer it keeps inside the state.
            GPURenderState state = default;

            // Non-empty arguments: every one of these returns early on an empty input, before it
            // reaches the handle at all.
            Assert.Throws<ObjectDisposedException>(() => state.SetSamplerBindings(new GPUTextureSamplerBinding[1]));
            Assert.Throws<ObjectDisposedException>(() => state.SetFragmentUniforms(0, [1, 2, 3, 4]));
            Assert.Throws<ObjectDisposedException>(() => state.SetStorageBuffers(new CSDL.GPU.GPUBuffer[1]));
        }

    }
}

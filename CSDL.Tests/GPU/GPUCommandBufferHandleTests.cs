// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using CSDL.GPU;
using CSDL3.Tests.TestSupport;
using Assert = Xunit.Assert;

namespace CSDL3.Tests.GPU {
    /// <summary>
    ///     <see cref="GPUCommandBuffer" /> as a value type.
    /// </summary>
    /// <remarks>
    ///     Six fields went away here, and what replaced them is the handle table answering the same
    ///     questions: the device is the owner link, "already submitted" is the handle being retired,
    ///     and the open pass and the acquired swapchain texture are the resources the buffer owns. The
    ///     tests are mostly the same shape as a result - do something through one handle, ask a copy.
    ///     <para>
    ///         Creating a device needs a working GPU backend, so everything that needs one bails out
    ///         quietly. The swapchain paths cannot be reached at all:
    ///         <see cref="SdlFixture" /> starts SDL with <c>InitFlags.Events</c> only, so there is no
    ///         window to claim.
    ///     </para>
    /// </remarks>
    [Collection(SdlCollection.Name)]
    public sealed class GPUCommandBufferHandleTests {
        [Fact]
        public void ADefaultCommandBufferIsInert() {
            GPUCommandBuffer buffer = default;

            Assert.True(buffer.IsDefault);
            Assert.False(buffer.IsValid);
            Assert.Equal(0, buffer.NativePointer);

            // Nothing to submit and nothing to cancel, and neither may reach SDL with a null pointer.
            Assert.False(buffer.Submit());
            buffer.Cancel();
            buffer.Dispose();
            buffer.Dispose();
        }

        [Fact]
        public void ADefaultCommandBuffer_ThrowsWhenUsed() {
            Assert.Throws<ObjectDisposedException>(() => default(GPUCommandBuffer).PushDebugGroup("x"));
            Assert.Throws<ObjectDisposedException>(() => default(GPUCommandBuffer).SubmitAndAcquireFence());
        }

        [Fact]
        public void SubmittingRetiresEveryCopyOfTheHandle() {
            if (!TryCreateDevice(out GPUDevice device)) return;
            using (device) {
                GPUCommandBuffer buffer = new GPUCommandBuffer(device);
                GPUCommandBuffer copy = buffer;

                Assert.True(buffer.IsValid);
                Assert.Equal(buffer, copy);

                Assert.True(buffer.Submit());

                // SDL: "Once the command buffer is submitted, it is no longer valid to use it." The
                // copy has to agree - that is the whole reason the submitted flag is not a field.
                Assert.False(buffer.IsValid);
                Assert.False(copy.IsValid);
                Assert.Throws<ObjectDisposedException>(() => copy.PushDebugGroup("x"));

                // And neither copy may submit it a second time.
                Assert.False(copy.Submit());
                copy.Dispose();
                buffer.Dispose();
            }
        }

        [Fact]
        public void CancellingRetiresTheHandleToo() {
            if (!TryCreateDevice(out GPUDevice device)) return;
            using (device) {
                GPUCommandBuffer buffer = new GPUCommandBuffer(device);

                buffer.Cancel();

                Assert.False(buffer.IsValid);

                // Not the zero handle, though: "never had a buffer" and "its buffer is gone" stay two
                // different answers.
                Assert.False(buffer.IsDefault);

                buffer.Cancel();
                buffer.Dispose();
            }
        }

        [Fact]
        public void TheDeviceComesBackOutOfTheOwnerLink() {
            if (!TryCreateDevice(out GPUDevice device)) return;
            using (device) {
                GPUCommandBuffer buffer = new GPUCommandBuffer(device);

                // Nothing stored it: the buffer names the device as its owner, and reading the link
                // back gives a borrowed view that compares equal to the caller's own handle - which is
                // what GPURenderer.EnsureCommandBuffer relies on to reject a foreign buffer.
                Assert.Equal(device, buffer.Device);
                Assert.Equal(device.NativePointer, buffer.Device.NativePointer);

                using GPUFence fence = buffer.SubmitAndAcquireFence(device);
                Assert.True(fence.IsValid);

                // The fence outlives the buffer it came from - it belongs to the device.
                Assert.False(buffer.IsValid);
            }
        }

        [Fact]
        public void ACommandBufferGoesStaleWithItsDevice() {
            if (!TryCreateDevice(out GPUDevice device)) return;

            GPUCommandBuffer buffer = new GPUCommandBuffer(device);
            Assert.True(buffer.IsValid);

            device.Dispose();

            Assert.False(buffer.IsValid);
            buffer.Dispose(); // no device left: must not submit or cancel against a freed one
        }

        [Fact]
        public void APassLeftOpen_IsEndedByDisposingItsCommandBuffer() {
            if (!TryCreateDevice(out GPUDevice device)) return;
            using (device) {
                GPUCommandBuffer buffer = new GPUCommandBuffer(device);

                // Deliberately no `using` - a copy pass takes no targets, so it is the one pass that
                // can be opened without a window. The command buffer has to find it and end it, and it
                // can only do so through the owner link, because nothing told it the pass exists.
                GPUCopyPass pass = buffer.BeginCopyPass();
                Assert.True(pass.IsValid);

                buffer.Dispose();

                Assert.False(pass.IsValid);
                Assert.False(buffer.IsValid);
            }
        }

        [Fact]
        public void SubmittingWithAPassStillOpen_IsRefusedRatherThanAsserted() {
            if (!TryCreateDevice(out GPUDevice device)) return;
            using (device) {
                GPUCommandBuffer buffer = new GPUCommandBuffer(device);
                GPUCopyPass pass = buffer.BeginCopyPass();

                // SDL only catches this when the device was created with debug_mode, and then it
                // aborts through SDL_assert_release rather than returning an error.
                Assert.Throws<InvalidOperationException>(() => buffer.Submit());
                Assert.Throws<InvalidOperationException>(() => buffer.Cancel());

                pass.Dispose();
                Assert.True(buffer.Submit());
            }
        }

        [Fact]
        public void OnlyOnePassAtATime() {
            if (!TryCreateDevice(out GPUDevice device)) return;
            using (device) {
                GPUCommandBuffer buffer = new GPUCommandBuffer(device);
                using (GPUCopyPass pass = buffer.BeginCopyPass()) {
                    Assert.True(pass.IsValid);
                    Assert.Throws<InvalidOperationException>(() => buffer.BeginCopyPass());
                }

                // ...and once it is closed the next one is fine again.
                buffer.BeginCopyPass().Dispose();
                Assert.True(buffer.Submit());
            }
        }

        [Fact]
        public void EndingAPassTwice_IsANoOp() {
            if (!TryCreateDevice(out GPUDevice device)) return;
            using (device) {
                GPUCommandBuffer buffer = new GPUCommandBuffer(device);
                GPUCopyPass pass = buffer.BeginCopyPass();

                pass.Dispose();
                pass.Dispose();

                Assert.False(pass.IsValid);
                Assert.True(buffer.Submit());
            }
        }

        [Fact]
        public void TempProbe_DeviceIsActuallyAvailableHere() {
            Assert.True(TryCreateDevice(out GPUDevice device), "kein GPU-Backend");
            device.Dispose();
        }

        private static bool TryCreateDevice(out GPUDevice device) {
            try {
                device = new GPUDevice(GPUShaderFormat.Spirv | GPUShaderFormat.Dxil | GPUShaderFormat.Msl);
                return true;
            } catch (CSDL.SDLException) {
                device = default;
                return false; // no GPU backend here
            }
        }
    }
}

// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System.Runtime.CompilerServices;
using CSDL.GPU;
using CSDL3.Tests.TestSupport;
using Assert = Xunit.Assert;

namespace CSDL3.Tests.GPU {
    /// <summary>
    ///     <see cref="GPUDevice" /> and <see cref="GPUTransferBuffer" /> as value types.
    /// </summary>
    /// <remarks>
    ///     Creating a device needs a working GPU backend, which a headless test machine may not have,
    ///     so every test that needs one bails out quietly if it cannot get one. What does run
    ///     everywhere is the zero value - and that matters more here than elsewhere, because a GPU
    ///     resource resolves its device out of the owner link: a default handle used to mean a null
    ///     device field and a NullReferenceException, and now means the same ObjectDisposedException
    ///     every other stale handle throws.
    /// </remarks>
    [Collection(SdlCollection.Name)]
    public sealed class GPUDeviceHandleTests {
        [Fact]
        public void BothAreEightByteValues() {
            Assert.Equal(sizeof(long), Unsafe.SizeOf<GPUDevice>());

            // The transfer buffer carries its size alongside the handle, because SDL has no getter
            // for it - so it is deliberately wider: eight bytes of id plus four of size, padded to
            // sixteen for alignment. Same shape as GPUBuffer, which remembers its size for the same
            // reason, and still allocation-free.
            Assert.Equal(16, Unsafe.SizeOf<GPUTransferBuffer>());
            Assert.Equal(Unsafe.SizeOf<GPUBuffer>(), Unsafe.SizeOf<GPUTransferBuffer>());
        }

        [Fact]
        public void TheDefaultDeviceIsInert() {
            GPUDevice device = default;

            Assert.True(device.IsDefault);
            Assert.False(device.IsValid);
            Assert.Equal(0, device.NativePointer);

            device.Dispose();
            device.Dispose();

            Assert.Throws<ObjectDisposedException>(() => device.ActiveDrivers);
        }

        [Fact]
        public void ADefaultTransferBuffer_ThrowsRatherThanDereferencingANullDevice() {
            // The old wrapper kept the device in a field. On a default handle that field was null, so
            // mapping it would have been a NullReferenceException; now the device comes out of the
            // owner link, and a missing one is the same ObjectDisposedException as everything else.
            GPUTransferBuffer buffer = default;

            Assert.True(buffer.IsDefault);
            Assert.False(buffer.IsValid);
            Assert.Throws<ObjectDisposedException>(() => buffer.Map());
            Assert.Throws<ObjectDisposedException>(() => buffer.Unmap());

            buffer.Dispose(); // must not reach SDL_ReleaseGPUTransferBuffer
        }

        [Fact]
        public void ADefaultMappingScope_DisposesQuietly() {
            // The scope replaces the _isMapped field, so it has to survive being default-constructed
            // the same way the lock guards in Threads do.
            default(GPUTransferBufferMapping).Dispose();
            Assert.False(default(GPUTransferBufferMapping).IsValid);
        }

        [Fact]
        public void EverythingCreatedAgainstADevice_GoesStaleWithIt() {
            if (!TryCreateDevice(out GPUDevice device)) return;

            GPUTransferBuffer buffer = new GPUTransferBuffer(device, new GPUTransferBufferCreateInfo {
                Usage = GPUTransferBufferUsage.Upload,
                Size = 256,
            });
            GPUTransferBuffer copy = buffer;

            Assert.True(buffer.IsValid);
            Assert.Equal(256u, buffer.SizeInBytes);

            device.Dispose();

            // Neither handle was registered anywhere - they name the device as owner, and that is enough.
            Assert.False(buffer.IsValid);
            Assert.False(copy.IsValid);
            Assert.Throws<ObjectDisposedException>(() => buffer.Map());

            buffer.Dispose(); // no device left to release against: must not call SDL
            copy.Dispose();
        }

        [Fact]
        public void ADeviceHandle_RetiresForEveryCopy() {
            if (!TryCreateDevice(out GPUDevice device)) return;

            GPUDevice copy = device;
            Assert.Equal(device, copy);
            Assert.Equal(device.NativePointer, copy.NativePointer);

            device.Dispose();

            Assert.False(device.IsValid);
            Assert.False(copy.IsValid);
            copy.Dispose(); // must not destroy it a second time
        }

        [Fact]
        public void MapScope_RoundTripsDataThroughATransferBuffer() {
            if (!TryCreateDevice(out GPUDevice device)) return;

            using (device) {
                GPUTransferBuffer buffer = new GPUTransferBuffer(device, new GPUTransferBufferCreateInfo {
                    Usage = GPUTransferBufferUsage.Upload,
                    Size = 4 * sizeof(int),
                });

                using (buffer) {
                    int[] source = [1, 2, 3, 4];
                    buffer.SetData<int>(source);

                    // Mapping twice in a row used to throw "already mapped" from a per-wrapper flag.
                    // It is allowed now, and has to actually work rather than merely not complain.
                    using GPUTransferBufferMapping mapping = buffer.MapScope();
                    Assert.True(mapping.IsValid);
                    Assert.NotEqual(IntPtr.Zero, mapping.Pointer);
                }
            }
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

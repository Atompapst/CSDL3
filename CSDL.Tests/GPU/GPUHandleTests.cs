// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System.Runtime.CompilerServices;
using CSDL.GPU;
using Assert = Xunit.Assert;
using CSDL3.Tests.TestSupport;

namespace CSDL3.Tests.GPU {
    /// <summary>
    ///     The GPU resource wrappers as value types, exercised through their public surface only and
    ///     without a GPU device. That limits this to the zero value, but the zero value is where a
    ///     struct wrapper is most exposed: <see langword="default" /> is a legal value nobody opts into,
    ///     and every one of these is freed as <c>SDL_ReleaseGPU*(device, resource)</c> - so a zero
    ///     handle must not reach SDL with a null device either.
    /// </summary>
    [Collection(SdlCollection.Name)]
    public sealed class GPUHandleTests {
        [Fact]
        public void PurePointerHandles_AreEightByteValuesWithNoAllocation() {
            Assert.Equal(sizeof(long), Unsafe.SizeOf<GPUSampler>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<GPUShader>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<GPUGraphicsPipeline>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<GPUComputePipeline>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<GPUFence>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<GPUCommandBuffer>());
        }

        [Fact]
        public void HandlesThatCacheCreationInfo_StayWithinOneCacheLineAnyway() {
            // SDL offers no getter for either of these, so the wrapper has to remember them. Both are
            // still allocation-free values - 16 bytes against the 128 the class wrapper used to cost.
            Assert.Equal(16, Unsafe.SizeOf<GPUBuffer>());  // 8 identity + SizeInBytes
            Assert.Equal(16, Unsafe.SizeOf<GPUTexture>()); // 8 identity + Width + Height
        }

        [Fact]
        public void Default_IsInertForEveryResourceType() {
            AssertInert(default(GPUBuffer), b => b.IsValid, b => b.NativePointer, b => b.Dispose());
            AssertInert(default(GPUSampler), s => s.IsValid, s => s.NativePointer, s => s.Dispose());
            AssertInert(default(GPUShader), s => s.IsValid, s => s.NativePointer, s => s.Dispose());
            AssertInert(default(GPUGraphicsPipeline), p => p.IsValid, p => p.NativePointer, p => p.Dispose());
            AssertInert(default(GPUComputePipeline), p => p.IsValid, p => p.NativePointer, p => p.Dispose());
            AssertInert(default(GPUFence), f => f.IsValid, f => f.NativePointer, f => f.Dispose());
            AssertInert(default(GPUTexture), t => t.IsValid, t => t.NativePointer, t => t.Dispose());
            AssertInert(default(GPUCommandBuffer), c => c.IsValid, c => c.NativePointer, c => c.Dispose());
        }

        [Fact]
        public void Default_WhenUsed_ThrowsInsteadOfCallingSdlWithANullDevice() {
            // SetGPUBufferName resolves the handle and the device together; a zero handle has neither.
            Assert.Throws<ObjectDisposedException>(() => default(GPUBuffer).SetGPUBufferName("x"));
            Assert.Throws<ObjectDisposedException>(() => default(GPUTexture).SetGPUTextureName("x"));
            Assert.Throws<ObjectDisposedException>(() => default(GPUCommandBuffer).PopDebugGroup());
        }

        [Fact]
        public void Default_ComparesEqualToItself() {
            Assert.True(default(GPUBuffer) == default(GPUBuffer));
            Assert.False(default(GPUTexture) != default(GPUTexture));
            Assert.Equal(default(GPUFence).GetHashCode(), default(GPUFence).GetHashCode());
        }

        [Fact]
        public void ResourceHandles_CanBeStoredInArrays() {
            // The binding calls take GPUTexture[]/GPUSampler[]/GPUBuffer[] - a ref struct could not do
            // this, and working around it is what pushed NativePtr<Opaque.*> into the public API before.
            GPUTexture[] textures = new GPUTexture[4];
            GPUSampler[] samplers = new GPUSampler[4];
            GPUBuffer[] buffers = new GPUBuffer[4];
            GPUFence[] fences = new GPUFence[2];

            Assert.Equal(4, textures.Length);
            Assert.Equal(4, samplers.Length);
            Assert.Equal(4, buffers.Length);
            Assert.Equal(2, fences.Length);
            Assert.All(textures, t => Assert.False(t.IsValid));
        }

        [Fact]
        public void Passes_AreRefStructsSoTheyCannotOutliveTheirScope() {
            // A pass is a lease on a command buffer, valid only between Begin and End. This is what
            // stops it being stored in a field (CS8345), put in a List<> (CS9244), captured by a lambda
            // (CS8175), boxed into IDisposable (CS0029) or held across an await (CS4007) - none of
            // which a runtime check could catch.
            Assert.True(typeof(GPURenderPass).IsByRefLike);
            Assert.True(typeof(GPUCopyPass).IsByRefLike);
            Assert.True(typeof(GPUComputePass).IsByRefLike);

            // The resource handles deliberately are not: they have to survive in arrays and caches.
            Assert.False(typeof(GPUTexture).IsByRefLike);
            Assert.False(typeof(GPUBuffer).IsByRefLike);

            // Nor is the command buffer, and SDL's own wording is the reason. It calls a pass handle
            // "transient and should not be held"; about a command buffer it says only that it must stay
            // on the thread that acquired it and stops being valid once submitted. A ref struct would
            // forbid the two-buffers-per-frame layout SDL itself recommends - and would not have bought
            // the safety anyway, because it stops a value escaping to the heap, not being copied.
            Assert.False(typeof(GPUCommandBuffer).IsByRefLike);
        }

        [Fact]
        public void Passes_AreValueTypesWithNothingButTheirLease() {
            // Nothing but handle-table identity. They used to carry their command buffer as well, to
            // report the pass opening and closing; the owner link they are acquired with says the same
            // thing, so there is nothing left to report and nothing left to hold.
            Assert.Equal(sizeof(long), Unsafe.SizeOf<GPURenderPass>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<GPUCopyPass>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<GPUComputePass>());
        }

        private static void AssertInert<T>(T handle, Func<T, bool> isValid, Func<T, nint> pointer, Action<T> dispose) {
            Assert.False(isValid(handle));
            Assert.Equal(0, pointer(handle));
            dispose(handle); // must not reach SDL_ReleaseGPU*
            dispose(handle);
            Assert.False(isValid(handle));
        }
    }
}

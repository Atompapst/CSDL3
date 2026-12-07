// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System.Runtime.CompilerServices;
using CSDL.Video;
using Assert = Xunit.Assert;
using CSDL3.Tests.TestSupport;

namespace CSDL3.Tests.Video {
    /// <summary>
    ///     <see cref="Surface" /> as a value type, exercised through its public surface only and without
    ///     a live SDL video subsystem.
    /// </summary>
    [Collection(SdlCollection.Name)]
    public sealed class SurfaceHandleTests {
        [Fact]
        public void Surface_IsAnEightByteValueWithNoAllocation() {
            Assert.Equal(sizeof(long), Unsafe.SizeOf<Surface>());
        }

        [Fact]
        public void Default_IsInertRatherThanAPointerToNothing() {
            Surface surface = default;

            Assert.False(surface.IsValid);
            Assert.Equal(0, surface.NativePointer);
            surface.Dispose(); // must not reach SDL_DestroySurface
            surface.Dispose();
            Assert.False(surface.IsValid);
        }

        [Fact]
        public void Default_WhenRead_ThrowsInsteadOfDereferencingNull() {
            Surface surface = default;

            // Width reads SurfaceData straight through the handle - the most direct way a bad pointer
            // would turn into an access violation instead of an exception.
            Assert.Throws<ObjectDisposedException>(() => surface.Width);
        }

        [Fact]
        public void Default_ComparesEqualToItself() {
            Surface first = default;
            Surface second = default;

            Assert.True(first == second);
            Assert.False(first != second);
            Assert.Equal(first.GetHashCode(), second.GetHashCode());
        }

        [Fact]
        public void TheZeroHandleIsHowTheApiSaysNoResource() {
            // Window.GetWindowSurface() used to return Surface? and the caller checked HasValue. The API says it with the
            // zero handle now, so there is one notion of "nothing" instead of two - and unlike null,
            // it is still distinguishable from a handle whose resource was destroyed.
            Surface none = default;

            Assert.True(none.IsDefault);
            Assert.False(none.IsValid);
            Assert.Equal(0, none.NativePointer);
        }

        [Fact]
        public void Surface_CanBeStoredInAnArray() {
            // The shape of Surface.GetAlternateImages() and Animation.Frames, and the thing a
            // ref struct could not do.
            Surface[] frames = new Surface[3];

            Assert.Equal(3, frames.Length);
            Assert.All(frames, frame => Assert.False(frame.IsValid));
        }
    }
}

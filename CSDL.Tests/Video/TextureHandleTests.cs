// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System.Runtime.CompilerServices;
using CSDL.Video;
using Assert = Xunit.Assert;
using CSDL3.Tests.TestSupport;

namespace CSDL3.Tests.Video {
    /// <summary>
    ///     <see cref="Texture" /> as a value type, exercised through its public surface only and without
    ///     a live SDL renderer. That limits this to the zero value - every other texture needs a real
    ///     renderer to exist - but the zero value is exactly where a handle-carrying struct used to be
    ///     dangerous, because <see langword="default" /> is a legal value nobody has to opt into.
    /// </summary>
    [Collection(SdlCollection.Name)]
    public sealed class TextureHandleTests {
        [Fact]
        public void Texture_IsAnEightByteValueWithNoAllocation() {
            Assert.Equal(sizeof(long), Unsafe.SizeOf<Texture>());
        }

        [Fact]
        public void Default_IsInertRatherThanAPointerToNothing() {
            Texture texture = default;

            Assert.False(texture.IsValid);
            Assert.Equal(0, texture.NativePointer);
            texture.Dispose(); // must not reach SDL_DestroyTexture
            texture.Dispose(); // and must stay harmless on a second call
            Assert.False(texture.IsValid);
        }

        [Fact]
        public void Default_WhenUsed_ThrowsInsteadOfCallingSdlWithGarbage() {
            Texture texture = default;

            // Size goes through the handle, so an uninitialised texture is caught at the boundary
            // rather than handed to SDL as a null pointer.
            Assert.Throws<ObjectDisposedException>(() => texture.Size);
        }

        [Fact]
        public void Default_ComparesEqualToItself() {
            Texture first = default;
            Texture second = default;

            Assert.True(first == second);
            Assert.False(first != second);
            Assert.Equal(first.GetHashCode(), second.GetHashCode());
        }

        [Fact]
        public void TheZeroHandleIsHowTheApiSaysNoResource() {
            // Renderer.GetTarget() used to return Texture? and the caller checked HasValue. The API says it with the
            // zero handle now, so there is one notion of "nothing" instead of two - and unlike null,
            // it is still distinguishable from a handle whose resource was destroyed.
            Texture none = default;

            Assert.True(none.IsDefault);
            Assert.False(none.IsValid);
            Assert.Equal(0, none.NativePointer);
        }
    }
}

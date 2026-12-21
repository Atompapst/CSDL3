// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System.Runtime.CompilerServices;
using CSDL.Video;
using Assert = Xunit.Assert;
using CSDL3.Tests.TestSupport;

namespace CSDL3.Tests.Video {
    /// <summary>
    ///     <see cref="Palette" /> as a value type, exercised through its public surface only and without
    ///     a live SDL video subsystem.
    /// </summary>
    [Collection(SdlCollection.Name)]
    public sealed class PaletteHandleTests {
        [Fact]
        public void Palette_IsAnEightByteValueWithNoAllocation() {
            Assert.Equal(sizeof(long), Unsafe.SizeOf<Palette>());
        }

        [Fact]
        public void Default_IsInertRatherThanAPointerToNothing() {
            Palette palette = default;

            Assert.False(palette.IsValid);
            Assert.Equal(0, palette.NativePointer);
            palette.Dispose(); // must not reach SDL_DestroyPalette
            palette.Dispose();
            Assert.False(palette.IsValid);
        }

        [Fact]
        public void Default_WhenUsed_ThrowsInsteadOfCallingSdlWithGarbage() {
            Palette palette = default;

            Assert.Throws<ObjectDisposedException>(() => palette.SetColors(new[] { Color.Red }));
        }

        [Fact]
        public void Default_ComparesEqualToItself() {
            Palette first = default;
            Palette second = default;

            Assert.True(first == second);
            Assert.False(first != second);
            Assert.Equal(first.GetHashCode(), second.GetHashCode());
        }

        [Fact]
        public void TheZeroHandleIsHowTheApiSaysNoResource() {
            // Surface.Palette and Texture.Palette used to return Palette? and the caller checked HasValue. The API says it with the
            // zero handle now, so there is one notion of "nothing" instead of two - and unlike null,
            // it is still distinguishable from a handle whose resource was destroyed.
            Palette none = default;

            Assert.True(none.IsDefault);
            Assert.False(none.IsValid);
            Assert.Equal(0, none.NativePointer);
        }
    }
}

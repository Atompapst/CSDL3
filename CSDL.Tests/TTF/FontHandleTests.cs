// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System.Runtime.CompilerServices;
using CSDL.TTF;
using Assert = Xunit.Assert;

namespace CSDL3.Tests.TTF {
    /// <summary>
    ///     <see cref="Font" /> as a value type.
    /// </summary>
    /// <remarks>
    ///     Deliberately outside <c>SdlCollection</c> and free of any native call: SDL_ttf is not
    ///     present on every machine that runs this suite, and none of this needs it. That is worth
    ///     pinning on its own - the old wrapper called <c>TTF_Init</c> from a static constructor, so
    ///     asking a default handle whether it was valid pulled the library in and threw.
    ///     <para>
    ///         Behaviour that needs the library - opening a face, handing a stream over with
    ///         <c>closeStream</c> - lives in <c>TtfNativeTests</c>, which runs wherever SDL_ttf exists.
    ///     </para>
    /// </remarks>
    public sealed class FontHandleTests {
        [Fact]
        public void AFontIsAnEightByteValue() {
            Assert.Equal(sizeof(long), Unsafe.SizeOf<Font>());
        }

        [Fact]
        public void TheDefaultFontIsInert_WithoutLoadingSdlTtf() {
            Font font = default;

            Assert.True(font.IsDefault);
            Assert.False(font.IsValid);
            Assert.Equal(0, font.NativePointer);

            font.Dispose();
            font.Dispose();
        }

        [Fact]
        public void AZeroFont_ThrowsWhenUsed() {
            Assert.Throws<ObjectDisposedException>(() => default(Font).Height);
            Assert.Throws<ObjectDisposedException>(() => default(Font).Size);
        }

        [Fact]
        public void FontsCompareByIdentity() {
            Assert.Equal(default(Font), default(Font));
            Assert.True(default(Font) == default(Font));
            Assert.False(default(Font) != default(Font));
            Assert.Equal(default(Font).GetHashCode(), default(Font).GetHashCode());
        }

        [Fact]
        public void AFontPassedByValue_IsStillTheSameFont() {
            Font original = default;
            Font copy = PassedByValue(original);

            Assert.Equal(original, copy);
            Assert.Equal(original.IsValid, copy.IsValid);
        }

        private static Font PassedByValue(Font font) {
            return font;
        }
    }
}

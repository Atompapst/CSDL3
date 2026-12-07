// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System.Runtime.CompilerServices;
using CSDL.Image;
using Assert = Xunit.Assert;

namespace CSDL3.Tests.Image {
    /// <summary>
    ///     The animation codecs as value types.
    /// </summary>
    /// <remarks>
    ///     Deliberately outside <c>SdlCollection</c> and free of any native call: SDL3_image is not
    ///     present on every machine that runs this suite, and none of this needs it. The behaviour that
    ///     does need it - a decoder's frames going stale with the decoder - is covered by
    ///     <c>ImageNativeTests</c>, which runs wherever the library exists.
    ///     <para>
    ///         <see cref="Animation" /> is not here on purpose: it stays a class, because it holds a
    ///         playback position and a cached frame array rather than just a handle.
    ///     </para>
    /// </remarks>
    public sealed class ImageHandleTests {
        [Fact]
        public void BothCodecsAreEightByteValues() {
            Assert.Equal(sizeof(long), Unsafe.SizeOf<AnimationDecoder>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<AnimationEncoder>());
        }

        [Fact]
        public void TheDefaultCodecsAreInert_WithoutLoadingSdlImage() {
            Assert.True(default(AnimationDecoder).IsDefault);
            Assert.True(default(AnimationEncoder).IsDefault);

            Assert.False(default(AnimationDecoder).IsValid);
            Assert.False(default(AnimationEncoder).IsValid);

            Assert.Equal(0, default(AnimationDecoder).NativePointer);
            Assert.Equal(0, default(AnimationEncoder).NativePointer);
        }

        [Fact]
        public void DisposingAZeroCodecNeverReachesSdl() {
            // Closing also finalises the output for an encoder, so a stray Dispose on a zero handle
            // must be quiet rather than merely harmless.
            default(AnimationDecoder).Dispose();
            default(AnimationDecoder).Dispose();
            default(AnimationEncoder).Dispose();
            default(AnimationEncoder).Dispose();
        }

        [Fact]
        public void AZeroCodec_ThrowsWhenUsed() {
            Assert.Throws<ObjectDisposedException>(() => default(AnimationDecoder).Status);
            Assert.Throws<ObjectDisposedException>(() => default(AnimationDecoder).Reset());
        }

        [Fact]
        public void CodecsCompareByIdentity() {
            Assert.Equal(default(AnimationDecoder), default(AnimationDecoder));
            Assert.True(default(AnimationEncoder) == default(AnimationEncoder));
            Assert.False(default(AnimationEncoder) != default(AnimationEncoder));
            Assert.Equal(default(AnimationDecoder).GetHashCode(), default(AnimationDecoder).GetHashCode());
        }

        [Fact]
        public void ADecoderPassedByValue_IsStillTheSameDecoder() {
            AnimationDecoder original = default;
            AnimationDecoder copy = PassedByValue(original);

            Assert.Equal(original, copy);
            Assert.Equal(original.IsValid, copy.IsValid);
        }

        private static AnimationDecoder PassedByValue(AnimationDecoder decoder) {
            return decoder;
        }
    }
}

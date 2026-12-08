// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

#nullable enable

using System.Runtime.InteropServices;
using CSDL;
using CSDL.File;
using CSDL.Image;
using CSDL.TTF;
using CSDL.Video;
using CSDL3.Tests.TestSupport;
using Assert = Xunit.Assert;
using ImageApi = CSDL.Image.Image;
using MixerAudio = CSDL.Mixer.Audio;
using AudioLoadProperties = CSDL.Mixer.AudioLoadProperties;
using NetApi = CSDL.Net.Net;
using TtfApi = CSDL.TTF.TTF;

namespace CSDL3.Tests.TTF {
    /// <summary>Regression tests for the TTF/Image/Net review round (stream ownership, engines, sockets).</summary>
    [Collection(SdlCollection.Name)]
    public sealed class TtfImageNetReviewRegressionTests {
        private static readonly string FontPath = System.IO.Path.Combine(
            AppContext.BaseDirectory, "Assets", "TTF", "pixelbasel.medium.ttf");

        private static readonly byte[] Garbage = { 0x13, 0x37, 0xDE, 0xAD, 0xBE, 0xEF, 0x00, 0x01, 0x02, 0x03, 0x04, 0x05 };

        /// <summary>An in-memory custom stream that counts how often SDL closes it.</summary>
        private sealed class CountingStream {
            public int Closes;
            private long _position;
            private readonly byte[] _data;

            public CountingStream(byte[] data) {
                _data = data;
                Stream = IOStream.FromCustom(
                    _ => _data.Length,
                    (_, offset, whence) => {
                        long origin = whence switch {
                            IOWhence.Set => 0,
                            IOWhence.Cur => _position,
                            _ => _data.Length,
                        };
                        _position = Math.Clamp(origin + offset, 0, _data.Length);
                        return _position;
                    },
                    (object? _, nint ptr, nuint size, out IOStatus status) => {
                        int count = (int)Math.Min((long)size, _data.Length - _position);
                        if (count > 0) Marshal.Copy(_data, (int)_position, ptr, count);
                        _position += count;
                        status = count == 0 ? IOStatus.Eof : IOStatus.Ready;
                        return (nuint)count;
                    },
                    (object? _, nint _, nuint size, out IOStatus status) => {
                        status = IOStatus.Ready;
                        return size;
                    },
                    (object? _, out IOStatus status) => {
                        status = IOStatus.Ready;
                        return true;
                    },
                    _ => {
                        Closes++;
                        return true;
                    });
            }

            public IOStream Stream { get; }
        }

        [Fact]
        public void Animation_FromStreamWithCloseAfter_RetiresTheStreamEvenWhenLoadingFails() {
            CountingStream counting = new CountingStream(Garbage);

            Assert.ThrowsAny<Exception>(() => new Animation(counting.Stream, closeAfter: true));

            // IMG_LoadAnimation_IO closed it; Dispose must not close it a second time.
            Assert.Equal(1, counting.Closes);
            Assert.False(counting.Stream.IsValid);
            counting.Stream.Dispose();
            Assert.Equal(1, counting.Closes);
        }

        [Fact]
        public void Save_WithCloseAfter_ClosesTheStreamAlsoWhenSdlImageBailsOutEarly() {
            using Surface indexed = new Surface(4, 4, PixelFormat.Index8);
            // IMG_SaveBMP_IO rejects an indexed surface without a palette and returns without closing.
            CSDL.Video.SDL.SetSurfacePalette(indexed.Handle, default);
            CountingStream counting = new CountingStream(Array.Empty<byte>());

            Assert.False(ImageApi.SaveBMP(indexed, counting.Stream, closeAfter: true));

            Assert.Equal(1, counting.Closes);
            Assert.False(counting.Stream.IsValid);
        }

        [Fact]
        public void Save_WithCloseAfter_ClosesTheStreamExactlyOnceOnSuccess() {
            using Surface surface = new Surface(4, 4, PixelFormat.RGBA8888);
            CountingStream counting = new CountingStream(Array.Empty<byte>());

            Assert.True(ImageApi.SaveBMP(surface, counting.Stream, closeAfter: true));

            Assert.Equal(1, counting.Closes);
            Assert.False(counting.Stream.IsValid);
        }

        [Fact]
        public void AnimationDecoder_WithAutoCloseProperties_RetiresTheStreamSdlTookOver() {
            CountingStream counting = new CountingStream(Garbage);
            using AnimationDecoderProperties properties = new AnimationDecoderProperties();
            properties.IOStream.Set(counting.Stream.NativePointer);
            properties.IOStreamAutoClose.Set(true);
            properties.Type.Set("gif");

            // Whether SDL_image accepts the bytes or not, it owns the stream from here on: the decoder
            // closes it, or creation already did.
            AnimationDecoder decoder = default;
            try {
                decoder = new AnimationDecoder(properties);
            } catch (SDLException) {
            }

            Assert.False(counting.Stream.IsValid);
            decoder.Dispose();
            Assert.Equal(1, counting.Closes);
        }

        [Fact]
        public void AnimationDecoder_TimeBaseFromItsOwnKeys_IsHonouredBySdlImage() {
            CountingStream counting = new CountingStream(Garbage);
            using AnimationDecoderProperties properties = new AnimationDecoderProperties();
            properties.IOStream.Set(counting.Stream.NativePointer);
            properties.IOStreamAutoClose.Set(true);
            properties.Type.Set("gif");
            properties.Numerator.Set(0);

            // SDL_image rejects the time base before it touches the stream - but only if it sees the
            // decoder's numerator, which it reads from the encoder key.
            Assert.ThrowsAny<Exception>(() => new AnimationDecoder(properties));

            Assert.Equal(0, counting.Closes);
            Assert.True(counting.Stream.IsValid);
            counting.Stream.Dispose();
            Assert.Equal(1, counting.Closes);
        }

        [Fact]
        public void Font_WithAutoCloseProperties_RetiresTheStreamTheFontNowOwns() {
            IOStream stream = new IOStream(FontPath, "rb");
            using FontCreateProperties properties = new FontCreateProperties();
            properties.IOStream.Set(stream.NativePointer);
            properties.IOStreamAutoClose.Set(true);
            properties.Size.Set(16f);

            using (Font font = new Font(properties)) {
                Assert.True(font.IsValid);
                Assert.False(stream.IsValid);
            }

            stream.Dispose(); // must not close it a second time
        }

        [Fact]
        public void AudioLoad_WithCloseIOSetDirectly_RetiresTheStream() {
            CountingStream counting = new CountingStream(Garbage);
            using AudioLoadProperties properties = new AudioLoadProperties();
            properties.IOStream.Set(counting.Stream.NativePointer);
            properties.CloseIO.Set(true);

            Assert.ThrowsAny<Exception>(() => MixerAudio.Load(properties));

            Assert.Equal(1, counting.Closes);
            Assert.False(counting.Stream.IsValid);
        }

        [Fact]
        public void TextWithoutEngine_DrawViaRenderer_FailsInsteadOfDereferencingNull() {
            using Font font = new Font(FontPath, 16f);
            using TextObject text = new TextObject(default, font, "no engine");

            Assert.False(text.DrawViaRenderer(0, 0));
            Assert.Empty(text.GetGLDrawData());
            Assert.Empty(text.GetGPUDrawData());
        }

        [Fact]
        public void TTF_IsInitializedOnce_NotOncePerFont() {
            using Font first = new Font(FontPath, 16f);
            using Font second = new Font(FontPath, 20f);

            Assert.Equal(1, TtfApi.WasInit());
        }

        [Fact]
        public void TextEngine_Dispose_DestroysTheTextsItLaysOut() {
            using Font font = new Font(FontPath, 16f);
            SurfaceTextEngine engine = new SurfaceTextEngine();
            TextObject text = new TextObject(engine, font, "goes with the engine");
            nint pointer = text.NativePointer;

            engine.Dispose();

            Assert.False(text.IsValid);
            // Released, not merely stale: the TTF_Text was destroyed while the engine was alive.
            Assert.False(HandleTable.IsInterned(pointer));
            text.Dispose();
        }

        [Fact]
        public void WaitUntilInputAvailable_RejectsHandlesThatAreNotSockets() {
            using Surface surface = new Surface(1, 1, PixelFormat.RGBA8888);

            Assert.Throws<ArgumentException>(() => NetApi.WaitUntilInputAvailable(new INativeHandle[] { surface }, 0));
        }

        [Fact]
        public void TagToString_KeepsBytesAbove0x7F() {
            Assert.Equal("\u0080ABC", TtfApi.TagToString(0x80414243u));
        }
    }
}

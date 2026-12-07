// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System.Runtime.CompilerServices;
using CSDL.Image;
using CSDL.Video;
using CSDL3.Tests.TestSupport;
using Assert = Xunit.Assert;

namespace CSDL3.Tests.Image {
    /// <summary>
    ///     <see cref="Animation" /> as a value, and the cursor that had to move out of it to make that
    ///     possible.
    /// </summary>
    /// <remarks>
    ///     An animation used to be a class holding two arrays, three counters and a playback position.
    ///     The arrays and counters were only ever a cache of what the native struct already said, so
    ///     they are gone. The playback position was the real obstacle: a cursor in a handle is state,
    ///     and state in a value type is what makes two copies of it disagree. It lives in
    ///     <see cref="AnimationPlayback" /> now, one per thing that is playing.
    /// </remarks>
    [Collection(SdlCollection.Name)]
    public sealed class AnimationHandleTests : IDisposable {
        private const int Width = 16;
        private const int Height = 12;

        private readonly SdlFixture _sdl;
        private readonly List<string> _files = new List<string>();

        public AnimationHandleTests(SdlFixture sdl) {
            _sdl = sdl;
        }

        public void Dispose() {
            foreach (string file in _files) {
                try {
                    System.IO.File.Delete(file);
                } catch (System.IO.IOException) {
                }
            }
        }

        [Fact]
        public void AnAnimationIsAnEightByteValueWithNoAllocation() {
            Assert.Equal(sizeof(long), Unsafe.SizeOf<Animation>());
        }

        [Fact]
        public void Default_IsInertRatherThanAPointerToNothing() {
            Animation animation = default;

            Assert.True(animation.IsDefault);
            Assert.False(animation.IsValid);
            Assert.Equal(0, animation.NativePointer);
            animation.Dispose(); // must not reach IMG_FreeAnimation
            animation.Dispose();
        }

        [Fact]
        public void TheSameFrameAskedForTwice_IsOneHandle() {
            using Animation animation = new Animation(CreateGif());

            Surface first = animation.GetFrame(0);
            Surface again = animation.GetFrame(0);

            // Nothing is cached in an array any more, so this only holds because the pointer is
            // interned - which is also what makes the two handles one identity.
            Assert.Equal(first, again);
            Assert.Equal(first.NativePointer, again.NativePointer);
        }

        [Fact]
        public void FramesGoStaleWithTheAnimation_AndTheirDisposeStaysHarmless() {
            Surface escaped;

            using (Animation animation = new Animation(CreateGif())) {
                Assert.Equal(2, animation.Count);
                Assert.Equal(Width, animation.Width);
                Assert.Equal(Height, animation.Height);

                escaped = animation.GetFrame(1);
                Assert.True(escaped.IsValid);
            }

            // IMG_FreeAnimation reclaimed the frames, and the owner link is what tells every handle to
            // them so - without it the slots would stay live onto memory SDL already freed.
            Assert.False(escaped.IsValid);
            Assert.Throws<ObjectDisposedException>(() => escaped.Width);
            escaped.Dispose(); // borrowed: must not reach SDL_DestroySurface
        }

        [Fact]
        public void AnIndexPastTheEnd_IsRejectedRatherThanRead() {
            using Animation animation = new Animation(CreateGif());

            Assert.Throws<ArgumentOutOfRangeException>(() => animation.GetFrame(animation.Count));
            Assert.Throws<ArgumentOutOfRangeException>(() => animation.GetFrame(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => animation.GetDelay(animation.Count));
        }

        [Fact]
        public void DelaysAreAWindowOntoSdl_AndGetDelayIsTheUsableOne() {
            using Animation animation = new Animation(CreateGif());

            Assert.Equal(animation.Count, animation.Delays.Length);

            int sum = 0;
            for (int i = 0; i < animation.Count; i++) {
                // A codec that wrote a zero shows through the raw span; GetDelay never returns one,
                // because a zero-length frame makes a playback loop spin on it forever.
                Assert.True(animation.GetDelay(i) > 0);
                sum += animation.GetDelay(i);
            }

            Assert.Equal(sum, animation.LoopDurationMs);
        }

        [Fact]
        public void CopyFramesTo_StopsAtTheDestinationsLength() {
            using Animation animation = new Animation(CreateGif());

            Span<Surface> all = stackalloc Surface[8];
            Assert.Equal(animation.Count, animation.CopyFramesTo(all));

            Span<Surface> one = stackalloc Surface[1];
            Assert.Equal(1, animation.CopyFramesTo(one));
            Assert.Equal(animation.GetFrame(0), one[0]);
        }

        // ------------------------------------------------------------------ the cursor

        [Fact]
        public void TwoPlaybacksOfOneAnimation_AdvanceIndependently() {
            // The whole reason the cursor is not in the handle. Two things drawing the same animation
            // are at different points in it, and with the position in the handle one of them would
            // have been stepping the other's.
            using Animation animation = new Animation(CreateGif());

            AnimationPlayback slow = new AnimationPlayback(animation);
            AnimationPlayback fast = new AnimationPlayback(animation);

            int firstDelay = animation.GetDelay(0);
            fast.Advance(firstDelay, out _);

            Assert.Equal(0, slow.FrameIndex);
            Assert.Equal(1 % animation.Count, fast.FrameIndex);
            Assert.Equal(animation, slow.Animation);
        }

        [Fact]
        public void APlaybackWraps_AndSkipsWholeLoopsInOneStep() {
            using Animation animation = new Animation(CreateGif());

            AnimationPlayback playback = new AnimationPlayback(animation);
            int loop = animation.LoopDurationMs;

            playback.Advance(loop, out _);
            Assert.Equal(0, playback.FrameIndex);
            Assert.Equal(0, playback.ElapsedMs);

            // A frame time of several whole loops must not walk the frames several thousand times.
            playback.Advance(loop * 1000 + animation.GetDelay(0), out int delay);
            Assert.Equal(1 % animation.Count, playback.FrameIndex);
            Assert.True(delay > 0);

            playback.Reset();
            Assert.Equal(0, playback.FrameIndex);
            Assert.Equal(0, playback.ElapsedMs);
        }

        [Fact]
        public void APlaybackOfADisposedAnimation_ThrowsRatherThanDrawingFreedPixels() {
            Animation animation = new Animation(CreateGif());
            AnimationPlayback playback = new AnimationPlayback(animation);

            animation.Dispose();

            Assert.False(playback.IsValid);
            Assert.Throws<ObjectDisposedException>(() => playback.Advance(16, out _));
            Assert.Throws<ArgumentException>(() => new AnimationPlayback(animation));
        }

        private string CreateGif() {
            string path = _sdl.ScratchPath($"anim-{Guid.NewGuid():N}.gif");
            _files.Add(path);

            using Surface first = new Surface(Width, Height, PixelFormats.RGBA32);
            using Surface second = new Surface(Width, Height, PixelFormats.RGBA32);
            Assert.True(first.Clear(1f, 0f, 0f, 1f));
            Assert.True(second.Clear(0f, 1f, 0f, 1f));

            using (AnimationEncoder encoder = new AnimationEncoder(path)) {
                Assert.True(encoder.AddFrame(first, 100));
                Assert.True(encoder.AddFrame(second, 150));
            }

            return path;
        }
    }
}

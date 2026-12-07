// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using CSDL.Extensions;
using CSDL.File;
using CSDL.Video;

namespace CSDL.Image {
    public readonly partial struct Animation {
        /// <inheritdoc cref="CSDL.Internal.Docs.Image.LoadAnimation"/>
        public Animation(string path)
            : this(SDL.LoadAnimation(path).ThrowIfInvalid()) { }

        /// <inheritdoc cref="CSDL.Internal.Docs.Image.LoadAnimation_IO"/>
        public Animation(IOStream stream, bool closeAfter = false)
            : this(SDL.LoadAnimation_IO(stream.Handle, closeAfter).ThrowIfInvalid()) { }

        /// <inheritdoc cref="CSDL.Internal.Docs.Image.LoadAnimationTyped_IO"/>
        public Animation(IOStream stream, ImageType type, bool closeAfter = false)
            : this(SDL.LoadAnimationTyped_IO(stream.Handle, closeAfter, type.ToString()).ThrowIfInvalid()) { }

        /// <summary>The width of every frame, in pixels.</summary>
        public int Width => Ref.W;

        /// <summary>The height of every frame, in pixels.</summary>
        public int Height => Ref.H;

        /// <summary>How many frames the animation has.</summary>
        public int Count => Ref.Count;

        /// <summary>
        ///     The delays of all frames, in milliseconds, as SDL_image stored them.
        /// </summary>
        public unsafe ReadOnlySpan<int> Delays {
            get {
                ref AnimationData data = ref Ref;
                return data.Count <= 0
                    ? ReadOnlySpan<int>.Empty
                    : new ReadOnlySpan<int>((void*)data.Delays, data.Count);
            }
        }

        /// <summary>
        ///     Gets a frame by index.
        /// </summary>
        /// <remarks>
        ///     Borrowed and owned by this animation: <c>IMG_FreeAnimation</c> reclaims the frames, so
        ///     disposing the returned surface does nothing, and every handle to it goes stale the moment
        ///     this animation does.
        /// </remarks>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is not a frame.</exception>
        public Surface GetFrame(int index) {
            ref AnimationData data = ref Ref;
            ThrowIfOutOfRange(index, data.Count);

            return new Surface(new NativePtr<nint>(data.Frames)[index], HandleKind.Borrowed, AsOwner);
        }

        /// <summary>
        ///     Gets a frame's delay in milliseconds, as something safe to step time with.
        /// </summary>
        /// <remarks>
        ///     Never zero. A frame with no delay of its own would make a playback loop spin forever on
        ///     it, so it counts as one millisecond.
        /// </remarks>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="index"/> is not a frame.</exception>
        public int GetDelay(int index) {
            ref AnimationData data = ref Ref;
            ThrowIfOutOfRange(index, data.Count);

            int delay = new NativePtr<int>(data.Delays)[index];
            return delay > 0 ? delay : 1;
        }

        /// <summary>
        ///     Copies the frames into <paramref name="destination"/>, for a caller that wants them all
        ///     at once.
        /// </summary>
        /// <returns>The number of frames written, limited by <paramref name="destination"/>'s length.</returns>
        public int CopyFramesTo(Span<Surface> destination) {
            ref AnimationData data = ref Ref;
            OwnerId owner = AsOwner;
            NativePtr<nint> frames = new NativePtr<nint>(data.Frames);

            int count = Math.Min(data.Count, destination.Length);
            for (int i = 0; i < count; i++) {
                destination[i] = new Surface(frames[i], HandleKind.Borrowed, owner);
            }

            return count;
        }

        /// <summary>The sum of every <see cref="GetDelay" />, i.e. how long one loop takes.</summary>
        public int LoopDurationMs {
            get {
                ref AnimationData data = ref Ref;
                NativePtr<int> delays = new NativePtr<int>(data.Delays);
                int total = 0;
                for (int i = 0; i < data.Count; i++) {
                    int delay = delays[i];
                    total += delay > 0 ? delay : 1;
                }

                return total;
            }
        }

        private static void ThrowIfOutOfRange(int index, int count) {
            if ((uint)index >= (uint)count) {
                throw new ArgumentOutOfRangeException(nameof(index), index,
                    $"The animation has {count} frame(s).");
            }
        }
    }
}

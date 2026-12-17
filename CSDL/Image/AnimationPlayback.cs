// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using CSDL.Extensions;
using CSDL.Video;

namespace CSDL.Image {
    /// <summary>
    /// Where one playback of an <see cref="Animation"/> has got to.
    /// </summary>
    /// <remarks>
    /// This is the half of the old <c>Animation</c> struct that could not become a value with the rest
    /// of it. A cursor is state, and state in a handle is what makes two copies of that handle
    /// disagree: an animation drawn in two places would have advanced twice as fast in one of them, or
    /// not at all, depending on which copy the caller happened to tick.
    /// <para>
    /// So the cursor is the caller's to hold, one per thing that is playing, and the animation stays a
    /// handle that several of them can share. Keep it in a field and tick it - it is a mutable struct
    /// on purpose, so pass it by <see langword="ref"/> rather than copying it around.
    /// </para>
    /// <example>
    /// <code>
    /// AnimationPlayback playback = new AnimationPlayback(animation);
    /// // every frame:
    /// Surface frame = playback.Advance(deltaMs, out int delayMs);
    /// </code>
    /// </example>
    /// </remarks>
    public struct AnimationPlayback {
        private readonly Animation _animation;
        private readonly int _loopDurationMs;
        private int _frameIndex;
        private int _elapsedMs;

        /// <summary>Starts a playback of <paramref name="animation"/> at its first frame.</summary>
        /// <exception cref="ArgumentException">The animation is not live.</exception>
        public AnimationPlayback(Animation animation) {
            animation.ThrowIfInvalid(nameof(animation));

            _animation = animation;
            _loopDurationMs = animation.LoopDurationMs;
        }

        /// <summary>The animation being played.</summary>
        public readonly Animation Animation => _animation;

        /// <summary>The frame <see cref="Advance"/> would return without any time passing.</summary>
        public readonly int FrameIndex => _frameIndex;

        /// <summary>How far into <see cref="FrameIndex"/>'s delay playback has got, in milliseconds.</summary>
        public readonly int ElapsedMs => _elapsedMs;

        /// <summary>Whether the animation behind this playback is still alive.</summary>
        public readonly bool IsValid => _animation.IsValid;

        /// <summary>
        /// Advances playback by <paramref name="deltaMs"/> and returns the frame now showing.
        /// </summary>
        /// <param name="deltaMs">Elapsed time since the last call, in milliseconds.</param>
        /// <param name="delayMs">How long the returned frame is meant to show for.</param>
        /// <returns>The current frame, or <see langword="default"/> if the animation has no frames.</returns>
        /// <exception cref="ObjectDisposedException">The animation has been disposed.</exception>
        public Surface Advance(int deltaMs, out int delayMs) {
            int count = _animation.Count;
            if (count == 0) {
                delayMs = 0;
                return default;
            }

            if (_frameIndex >= count) ResetInternal();

            int remainingInCurrent = _animation.GetDelay(_frameIndex) - _elapsedMs;
            int t = deltaMs;

            if (t < remainingInCurrent) {
                _elapsedMs += t;
                delayMs = _animation.GetDelay(_frameIndex);
                return _animation.GetFrame(_frameIndex);
            }

            t -= remainingInCurrent;
            int index = _frameIndex + 1;
            if (index == count) index = 0;

            // Skip whole loops in one modulo, then at most one pass across the frames.
            int loop = _loopDurationMs > 0 ? _loopDurationMs : count;
            if (t >= loop) t %= loop;

            while (true) {
                int delay = _animation.GetDelay(index);
                if (t < delay) {
                    _frameIndex = index;
                    _elapsedMs = t;
                    delayMs = delay;
                    return _animation.GetFrame(index);
                }

                t -= delay;
                index++;
                if (index == count) index = 0;
            }
        }

        /// <inheritdoc cref="Advance(int, out int)"/>
        /// <param name="deltaSeconds">Elapsed time since the last call, in seconds.</param>
        /// <param name="delaySeconds">How long the returned frame is meant to show for, in seconds.</param>
        public Surface Advance(float deltaSeconds, out float delaySeconds) {
            Surface surface = Advance((int)(deltaSeconds * 1000f), out int delayMs);
            delaySeconds = delayMs / 1000f;
            return surface;
        }

        /// <summary>The frame currently showing, without advancing anything.</summary>
        /// <returns>The current frame, or <see langword="default"/> if the animation has no frames.</returns>
        public readonly Surface CurrentFrame() {
            int count = _animation.Count;
            return count == 0 ? default : _animation.GetFrame(_frameIndex < count ? _frameIndex : 0);
        }

        /// <summary>Rewinds to the first frame.</summary>
        public void Reset() {
            ResetInternal();
        }

        private void ResetInternal() {
            _frameIndex = 0;
            _elapsedMs = 0;
        }
    }
}

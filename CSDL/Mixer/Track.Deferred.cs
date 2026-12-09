// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using System.Collections.Generic;
using System.Threading;

namespace CSDL.Mixer {
    // MIX_DestroyTrack called from one of the track's own callbacks only marks the track
    // (destroy_requested); SDL_mixer keeps mixing it - reading its input, calling its cooked
    // callback - and destroys it once it is done with it, still holding the mixer lock. Whatever
    // the wrapper holds for such a track is therefore given back only after that lock was free once.
    public readonly partial struct Track {
        [ThreadStatic] private static List<nint>? t_runningCallbacks;

        /// <summary>Serializes mixer destruction against <see cref="FlushDeferred" /> locking it.</summary>
        internal static readonly object MixerLifetimeLock = new object();

        private static readonly object DeferredLock = new object();
        private static readonly Dictionary<nint, List<DeferredRelease>> Deferred = new Dictionary<nint, List<DeferredRelease>>();

        internal sealed class DeferredRelease {
            internal DeferredRelease(long stream, long io, List<(string Id, bool Stopped)> callbacks) {
                Stream = stream;
                IO = io;
                Callbacks = callbacks;
            }

            internal long Stream { get; }
            internal long IO { get; }
            internal List<(string Id, bool Stopped)> Callbacks { get; }
        }

        /// <summary>Marks the track as busy (SDL_mixer's <c>currently_inuse</c>) for the callback's duration.</summary>
        internal static MIX_TrackMixCallbackNative Guard(MIX_TrackMixCallbackNative inner) {
            return (userData, track, spec, pcm, samples) => {
                Enter(track);
                try {
                    inner(userData, track, spec, pcm, samples);
                }
                finally {
                    Exit();
                }
            };
        }

        /// <inheritdoc cref="Guard(MIX_TrackMixCallbackNative)" />
        internal static MIX_TrackStoppedCallbackNative Guard(MIX_TrackStoppedCallbackNative inner) {
            return (userData, track) => {
                Enter(track);
                try {
                    inner(userData, track);
                }
                finally {
                    Exit();
                }
            };
        }

        private static void Enter(nint track) {
            (t_runningCallbacks ??= new List<nint>()).Add(track);
        }

        private static void Exit() {
            List<nint> running = t_runningCallbacks!;
            running.RemoveAt(running.Count - 1);
        }

        /// <summary>Whether this thread is inside one of <paramref name="track" />'s own callbacks.</summary>
        internal static bool IsInOwnCallback(nint track) {
            return t_runningCallbacks is { Count: > 0 } running && running.Contains(track);
        }

        /// <summary>
        ///     Moves the track's callback registrations to ids nobody will ask for again, so that a new
        ///     track SDL_mixer puts at the same address cannot collide with them, and returns those ids.
        /// </summary>
        private static List<(string Id, bool Stopped)> RetireCallbackRegistrations(nint track) {
            List<(string, bool)> retired = new List<(string, bool)>(3);
            string suffix = $":retired:{Guid.NewGuid()}";
            foreach (string id in new[] { CookedCallbackIdFor(track), RawCallbackIdFor(track) }) {
                if (CallbackRegistry.UpdateId<TrackMixCallback, MIX_TrackMixCallbackNative>(id, id + suffix)) {
                    retired.Add((id + suffix, false));
                }
            }
            string stopped = StoppedCallbackIdFor(track);
            if (CallbackRegistry.UpdateId<TrackStoppedCallback, MIX_TrackStoppedCallbackNative>(stopped, stopped + suffix)) {
                retired.Add((stopped + suffix, true));
            }
            return retired;
        }

        /// <summary>Drops every callback registration filed under the track's address.</summary>
        internal static void ReleaseCallbackRegistrations(nint track) {
            CallbackRegistry.Unregister<TrackMixCallback, MIX_TrackMixCallbackNative>(CookedCallbackIdFor(track));
            CallbackRegistry.Unregister<TrackMixCallback, MIX_TrackMixCallbackNative>(RawCallbackIdFor(track));
            CallbackRegistry.Unregister<TrackStoppedCallback, MIX_TrackStoppedCallbackNative>(StoppedCallbackIdFor(track));
        }

        private static void Defer(nint mixer, DeferredRelease work) {
            bool schedule;
            lock (DeferredLock) {
                schedule = !Deferred.TryGetValue(mixer, out List<DeferredRelease>? pending);
                if (schedule) {
                    pending = new List<DeferredRelease>();
                    Deferred[mixer] = pending;
                }
                pending!.Add(work);
            }

            if (schedule) {
                // Not inline: this thread is inside the mixer lock right now (that is why SDL deferred).
                ThreadPool.QueueUserWorkItem(static state => FlushDeferred((nint)state!), mixer);
            }
        }

        private static void FlushDeferred(nint mixer) {
            List<DeferredRelease>? work;
            lock (MixerLifetimeLock) {
                lock (DeferredLock) {
                    if (!Deferred.ContainsKey(mixer)) return; // Mixer.Dispose took it over
                }

                NativePtr<Opaque.SdlMixer> handle = new NativePtr<Opaque.SdlMixer>(mixer);
                SDL.LockMixer(handle);
                SDL.UnlockMixer(handle);
                work = TakeDeferred(mixer);
            }
            RunDeferred(work);
        }

        /// <summary>Removes and returns what is still waiting on <paramref name="mixer" />.</summary>
        internal static List<DeferredRelease>? TakeDeferred(nint mixer) {
            lock (DeferredLock) {
                return Deferred.Remove(mixer, out List<DeferredRelease>? pending) ? pending : null;
            }
        }

        internal static void RunDeferred(List<DeferredRelease>? work) {
            if (work == null) return;
            foreach (DeferredRelease release in work) {
                foreach ((string id, bool stopped) in release.Callbacks) {
                    if (stopped) CallbackRegistry.Unregister<TrackStoppedCallback, MIX_TrackStoppedCallbackNative>(id);
                    else CallbackRegistry.Unregister<TrackMixCallback, MIX_TrackMixCallbackNative>(id);
                }
                ReleaseInputs(release.Stream, release.IO);
            }
        }
    }
}

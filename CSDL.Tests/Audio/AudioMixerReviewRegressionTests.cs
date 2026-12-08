// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

#nullable enable

using CSDL3.Tests.TestSupport;
using Sdl = CSDL;
using AudioSpec = CSDL.Audio.AudioSpec;
using AudioStream = CSDL.Audio.AudioStream;
using MixerApi = CSDL.Mixer.Mixer;

namespace CSDL3.Tests.Audio {
    /// <summary>Regression tests for the audio/mixer review round (subsystem references, callback and input lifetimes).</summary>
    [Collection(SdlCollection.Name)]
    public sealed class AudioMixerReviewRegressionTests {
        private static AudioSpec TestSpec => new AudioSpec(Sdl.Audio.AudioFormats.S16, 48000, 2);
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

        [Fact]
        public void OwnedStream_KeepsAudioUpWhenSomebodyElseGivesBackTheLastReference() {
            // Bring audio all the way down, remembering how many references that took away.
            int taken = 0;
            while (Sdl.Init.WasInit(Sdl.InitFlags.Audio) != 0 && taken < 64) {
                Sdl.SDL.QuitSubSystem(Sdl.InitFlags.Audio);
                taken++;
            }
            Assert.True(Sdl.Init.WasInit(Sdl.InitFlags.Audio) == 0, "precondition: something else keeps audio up");

            bool audioStayedUp = false;
            AudioStream stream = default;
            try {
                // MIX_CreateMixerDevice: SDL_Init(AUDIO). The wrapper stream comes second, so
                // Init.InitSubSystem sees audio up and takes nothing.
                Assert.True(Sdl.SDL.InitSubSystem(Sdl.InitFlags.Audio));
                stream = new AudioStream(TestSpec, TestSpec);

                // MIX_DestroyMixer: SDL_QuitSubSystem(AUDIO) - SDL_QuitAudio would destroy the
                // auto-cleanup stream above, which Dispose then frees a second time.
                Sdl.SDL.QuitSubSystem(Sdl.InitFlags.Audio);
                audioStayedUp = Sdl.Init.WasInit(Sdl.InitFlags.Audio) != 0;

                Assert.True(audioStayedUp, "audio was quit under a live wrapper stream");
                Assert.True(stream.PutData(new byte[64]), Sdl.Error.GetError());
            }
            finally {
                if (audioStayedUp) stream.Dispose(); // otherwise SDL already destroyed it
                for (int i = 0; i < taken; i++) {
                    Sdl.SDL.InitSubSystem(Sdl.InitFlags.Audio);
                }
            }
        }

        [Fact]
        public async Task MixerPostMix_KeepsThePreviousCallbackUntilSdlMixerSwappedItOut() {
            using MixerApi mixer = new MixerApi(TestSpec);
            using Sdl.Mixer.Audio tone = Sdl.Mixer.Audio.CreateSineWave(mixer, 440, 0.5f, 200);
            using Sdl.Mixer.Track track = mixer.CreateTrack();
            Assert.True(track.SetAudio(tone) && track.Play(), Sdl.Error.GetError());

            using ManualResetEventSlim entered = new ManualResetEventSlim();
            using ManualResetEventSlim release = new ManualResetEventSlim();
            object firstUserdata = new object();
            Sdl.Mixer.PostMixCallback first = (object? _, nint _, in AudioSpec _, Span<float> _, int _) => {
                entered.Set();
                release.Wait(Timeout);
            };
            Sdl.Mixer.PostMixCallback second = (object? _, nint _, in AudioSpec _, Span<float> _, int _) => { };

            Assert.True(mixer.SetPostMixCallback(first, firstUserdata));
            try {
                Task generate = Task.Run(() => mixer.Generate(new byte[4096]));
                Assert.True(entered.Wait(Timeout), "the post-mix callback never ran");

                Task replace = Task.Run(() => mixer.SetPostMixCallback(second));
                await Task.Delay(200);
                bool stillRegistered = IsRegistered<Sdl.Mixer.PostMixCallback, Sdl.Mixer.MIX_PostMixCallbackNative>(first, firstUserdata);

                release.Set();
                await Task.WhenAll(generate, replace).WaitAsync(Timeout);
                Assert.True(stillRegistered, "the running post-mix callback was released before SDL_mixer swapped it out");
                Assert.False(IsRegistered<Sdl.Mixer.PostMixCallback, Sdl.Mixer.MIX_PostMixCallbackNative>(first, firstUserdata));
            }
            finally {
                release.Set();
                mixer.ClearPostMixCallback();
            }
        }

        [Fact]
        public async Task GroupDispose_KeepsTheRunningPostMixCallbackUntilTheGroupIsGone() {
            using MixerApi mixer = new MixerApi(TestSpec);
            using Sdl.Mixer.Audio tone = Sdl.Mixer.Audio.CreateSineWave(mixer, 440, 0.5f, 200);
            using Sdl.Mixer.Track track = mixer.CreateTrack();
            Sdl.Mixer.Group group = mixer.CreateGroup();
            Assert.True(track.SetGroup(group) && track.SetAudio(tone) && track.Play(), Sdl.Error.GetError());

            using ManualResetEventSlim entered = new ManualResetEventSlim();
            using ManualResetEventSlim release = new ManualResetEventSlim();
            object userdata = new object();
            Sdl.Mixer.GroupMixCallback callback = (object? _, nint _, in AudioSpec _, Span<float> _, int _) => {
                entered.Set();
                release.Wait(Timeout);
            };
            Assert.True(group.SetPostMixCallback(callback, userdata));

            try {
                Task generate = Task.Run(() => mixer.Generate(new byte[4096]));
                Assert.True(entered.Wait(Timeout), "the group callback never ran");

                Task dispose = Task.Run(group.Dispose);
                await Task.Delay(200);
                bool stillRegistered = IsRegistered<Sdl.Mixer.GroupMixCallback, Sdl.Mixer.MIX_GroupMixCallbackNative>(callback, userdata);

                release.Set();
                await Task.WhenAll(generate, dispose).WaitAsync(Timeout);
                Assert.True(stillRegistered, "the group callback was released while SDL_mixer was still running it");
                Assert.False(IsRegistered<Sdl.Mixer.GroupMixCallback, Sdl.Mixer.MIX_GroupMixCallbackNative>(callback, userdata));
            }
            finally {
                release.Set();
                group.Dispose();
            }
        }

        [Fact]
        public void MixerDispose_ReleasesTheCallbacksOfTheTracksAndGroupsItDestroys() {
            Sdl.Mixer.TrackStoppedCallback stopped = (_, _) => { };
            Sdl.Mixer.TrackMixCallback cooked = (object? _, nint _, in AudioSpec _, Span<float> _, int _) => { };
            Sdl.Mixer.GroupMixCallback groupMix = (object? _, nint _, in AudioSpec _, Span<float> _, int _) => { };

            MixerApi mixer = new MixerApi(TestSpec);
            Sdl.Mixer.Track track = mixer.CreateTrack();
            Sdl.Mixer.Group group = mixer.CreateGroup();
            Assert.True(track.SetStoppedCallback(stopped));
            Assert.True(track.SetCookedCallback(cooked));
            Assert.True(group.SetPostMixCallback(groupMix));

            mixer.Dispose(); // destroys track and group with it - neither is disposed on its own

            Assert.False(IsRegistered<Sdl.Mixer.TrackStoppedCallback, Sdl.Mixer.MIX_TrackStoppedCallbackNative>(stopped, null));
            Assert.False(IsRegistered<Sdl.Mixer.TrackMixCallback, Sdl.Mixer.MIX_TrackMixCallbackNative>(cooked, null));
            Assert.False(IsRegistered<Sdl.Mixer.GroupMixCallback, Sdl.Mixer.MIX_GroupMixCallbackNative>(groupMix, null));
        }

        [Fact]
        public async Task TrackDisposedFromItsOwnCallback_KeepsItsInputUntilSdlMixerDestroyedIt() {
            using MixerApi mixer = new MixerApi(TestSpec);
            Sdl.Mixer.Track track = mixer.CreateTrack();

            AudioStream input = new AudioStream(TestSpec, TestSpec);
            AudioStream observer = input; // same slot, read after the caller's reference is gone
            Assert.True(input.PutData(new byte[48000]));
            Assert.True(track.SetAudioStream(input), Sdl.Error.GetError());
            input.Dispose(); // the track now holds the only reference

            bool? inputLiveAfterDispose = null;
            Sdl.Mixer.TrackMixCallback cooked = (object? _, nint _, in AudioSpec _, Span<float> _, int _) => {
                if (inputLiveAfterDispose.HasValue) return;
                track.Dispose(); // SDL_mixer defers this: the track is in use right now
                inputLiveAfterDispose = observer.IsValid;
            };
            Assert.True(track.SetCookedCallback(cooked));
            Assert.True(track.Play(), Sdl.Error.GetError());

            mixer.Generate(new byte[4096]);

            Assert.True(inputLiveAfterDispose.HasValue, "the cooked callback never ran");
            Assert.True(inputLiveAfterDispose.Value, "the input was released while SDL_mixer still had the track in use");

            // Given back once SDL_mixer actually destroyed the track.
            DateTime deadline = DateTime.UtcNow + Timeout;
            while (observer.IsValid && DateTime.UtcNow < deadline) {
                await Task.Delay(10);
            }
            Assert.False(observer.IsValid, "the deferred release never happened");
            Assert.False(IsRegistered<Sdl.Mixer.TrackMixCallback, Sdl.Mixer.MIX_TrackMixCallbackNative>(cooked, null));
        }

        [Fact]
        public void GetTaggedTracks_WithoutATag_ListsTheMixersTracks() {
            using MixerApi mixer = new MixerApi(TestSpec);
            using Sdl.Mixer.Track first = mixer.CreateTrack();
            using Sdl.Mixer.Track second = mixer.CreateTrack();

            nint[] listed = mixer.GetTaggedTracks().Select(t => t.NativePointer).ToArray();

            Assert.Equal(new[] { first.NativePointer, second.NativePointer }.OrderBy(p => p), listed.OrderBy(p => p));
        }

        [Fact]
        public void TrackGetAudio_ForAnInputNoLongerKnownHere_GoesStaleWithTheTrack() {
            using MixerApi mixer = new MixerApi(TestSpec);
            Sdl.Mixer.Track track = mixer.CreateTrack();
            // Precached: the bundled SDL_mixer 3.2 only hands those out through MIX_GetTrackAudio.
            Sdl.Mixer.Audio tone = Sdl.Mixer.Audio.LoadRaw(mixer, new byte[4800], TestSpec);
            Assert.True(track.SetAudio(tone));
            tone.Dispose(); // SDL_mixer keeps the clip alive for the track; its slot here is gone

            Sdl.Mixer.Audio view = track.GetAudio();
            Assert.True(view.IsValid);

            track.Dispose(); // frees the clip together with the track
            Assert.False(view.IsValid, "a view of the track's clip outlived the track");
        }

        [Fact]
        public void AudioDecoderCount_InitializesSdlMixerFirst() {
            Assert.True(Sdl.Mixer.AudioDecoder.Count > 0);
        }

        private static bool IsRegistered<TPublic, TNative>(TPublic callback, object? userdata)
            where TPublic : Delegate where TNative : Delegate {
            return Sdl.CallbackRegistry.TryFindByManagedCallback<TPublic, TNative>(callback, userdata, out _, out TNative? _, out _);
        }
    }
}

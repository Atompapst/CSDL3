// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System.Runtime.InteropServices;
using CSDL.Audio;
using CSDL.File;
using CSDL3.Tests.TestSupport;
using MixerApi = CSDL.Mixer.Mixer;

namespace CSDL3.Tests.Audio {
    [Collection(SdlCollection.Name)]
    public class TrackInputReferenceTests {
        private static AudioSpec Spec => new AudioSpec(AudioFormats.S16, 48000, 2);

        [Fact]
        public void SetRawIOStream_DisposedByCaller_StaysOpenUntilTheTrackIsDisposed() {
            IntPtr mem = Marshal.AllocHGlobal(48000 * 4);
            try {
                using MixerApi mixer = new MixerApi(Spec);
                IOStream io = IOStream.FromConstMem(mem, (UIntPtr)(48000 * 4));
                CSDL.Mixer.Track track = mixer.CreateTrack();
                Assert.True(track.SetRawIOStream(io, Spec));
                io.Dispose();
                Assert.True(io.IsValid);           // the track still holds it
                Assert.True(track.Play());
                byte[] buf = new byte[4096];
                mixer.Generate(buf);
                track.Dispose();
                Assert.False(io.IsValid);          // the track held the last reference
            } finally { Marshal.FreeHGlobal(mem); }
        }

        [Fact]
        public void SetRawIOStream_ReplacedOrCleared_GivesThePreviousStreamBack() {
            IntPtr mem = Marshal.AllocHGlobal(4800);
            try {
                using MixerApi mixer = new MixerApi(Spec);
                using CSDL.Mixer.Track track = mixer.CreateTrack();
                IOStream a = IOStream.FromConstMem(mem, (UIntPtr)4800);
                IOStream b = IOStream.FromConstMem(mem, (UIntPtr)4800);
                Assert.True(track.SetRawIOStream(a, Spec));
                a.Dispose();
                Assert.True(a.IsValid);
                Assert.True(track.SetRawIOStream(b, Spec));
                Assert.False(a.IsValid);
                b.Dispose();
                Assert.True(b.IsValid);
                Assert.True(track.ClearInput());
                Assert.False(b.IsValid);
            } finally { Marshal.FreeHGlobal(mem); }
        }

        [Fact]
        public void SetRawIOStream_MixerDisposedBeforeTheTrack_ClosesTheStream() {
            IntPtr mem = Marshal.AllocHGlobal(4800);
            try {
                IOStream io = IOStream.FromConstMem(mem, (UIntPtr)4800);
                MixerApi mixer = new MixerApi(Spec);
                CSDL.Mixer.Track track = mixer.CreateTrack();
                Assert.True(track.SetRawIOStream(io, Spec));
                mixer.Dispose();
                io.Dispose();
                Assert.False(io.IsValid);
            } finally { Marshal.FreeHGlobal(mem); }
        }
    }
}

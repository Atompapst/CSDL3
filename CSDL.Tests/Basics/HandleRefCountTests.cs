// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using CSDL;
using CSDL.File;
using CSDL3.Tests.TestSupport;
using Assert = Xunit.Assert;

namespace CSDL3.Tests.Basics {
    /// <summary>
    ///     The reference count in <see cref="HandleTable" />, through the two things that needed it.
    /// </summary>
    /// <remarks>
    ///     A single owner link answers "who destroys this with themselves". It cannot answer "how many
    ///     people are still using this", and two cases in the library need that: an address SDL_net
    ///     reference-counts and hands back by the same pointer, and a stream a mixer track keeps open
    ///     past the wrapper's own disposal. Both used to be hand-rolled in fields - a lease counter, a
    ///     handle stashed for a deferred close - which a value type has nowhere to keep.
    ///     <para>
    ///         Exercised here through <see cref="IOStream" />, because core SDL is present on every
    ///         machine that runs this suite while SDL_net is not.
    ///     </para>
    /// </remarks>
    [Collection(SdlCollection.Name)]
    public sealed class HandleRefCountTests {
        private readonly SdlFixture _sdl;

        public HandleRefCountTests(SdlFixture sdl) {
            _sdl = sdl;
        }

        [Fact]
        public void AnExtraReference_KeepsTheResourceAliveAcrossDispose() {
            IOStream stream = OpenScratchStream();
            Assert.True(stream.AddRef());

            stream.Dispose();

            // One reference left, so the stream is still usable - the wrapper's own Dispose only gave
            // back the reference it held.
            Assert.True(stream.IsValid);
            Assert.True(stream.Size >= 0);

            stream.Dispose();

            Assert.False(stream.IsValid);
            Assert.Throws<ObjectDisposedException>(() => _ = stream.Size);
        }

        [Fact]
        public void TheLastReleaseIsTheOneThatFrees_WhicheverItIs() {
            IOStream stream = OpenScratchStream();
            stream.AddRef();
            stream.AddRef();

            stream.Dispose();
            Assert.True(stream.IsValid);
            stream.Dispose();
            Assert.True(stream.IsValid);
            stream.Dispose();
            Assert.False(stream.IsValid);

            // And past zero it stays a no-op rather than going negative and reviving.
            stream.Dispose();
            Assert.False(stream.IsValid);
        }

        [Fact]
        public void AddRef_OnADeadHandle_TakesNothing() {
            IOStream stream = OpenScratchStream();
            stream.Dispose();

            Assert.False(stream.AddRef());
            Assert.False(stream.IsValid);
        }

        [Fact]
        public void InvalidateIgnoresTheCount_BecauseSdlReclaimedTheResource() {
            // A reference count records how many callers still mean to release something. SDL taking
            // it back settles that for all of them at once, so Invalidate is unconditional - here via
            // Save(closeIO: true), which closes the stream inside SDL and then retires the handle.
            IOStream stream = IOStream.OpenWrite(_sdl.ScratchPath($"refcount-invalidate-{Guid.NewGuid():N}.bin"));
            stream.AddRef();
            stream.AddRef();

            Assert.True(stream.Save([1, 2, 3], closeIO: true), CSDL.Error.GetError());

            Assert.False(stream.IsValid);
            Assert.Throws<ObjectDisposedException>(() => _ = stream.Size);

            // The outstanding references must not resurrect it or double-close it.
            stream.Dispose();
            stream.Dispose();
            stream.Dispose();
            Assert.False(stream.IsValid);
        }

        [Fact]
        public void ACountedResourceIsStillOneIdentity() {
            IOStream stream = OpenScratchStream();
            try {
                stream.AddRef();
                nint pointer = stream.NativePointer;

                stream.Dispose();

                // Same slot, same pointer: a reference is not a second resource.
                Assert.Equal(pointer, stream.NativePointer);
            } finally {
                stream.Dispose();
            }
        }

        [Fact]
        public void TheSlotIsReturnedOnlyAfterTheLastRelease() {
            int before = HandleTable.SlotsUsed;

            for (int i = 0; i < 200; i++) {
                IOStream stream = OpenScratchStream();
                stream.AddRef();
                stream.Dispose();
                stream.Dispose();
            }

            // If a counted slot were retired on the first release, the second would have taken a
            // fresh one every iteration and the table would have grown by 200.
            Assert.InRange(HandleTable.SlotsUsed - before, 0, 8);
        }

        [Fact]
        public void AReferenceCanBeNotedAsANumber_AndGivenBackFromTheNote() {
            // What a mixer track does with its input: it cannot keep the handle in a field, so it
            // writes the id into the track's SDL property set and rebuilds the handle from that long
            // when the reference is due back.
            IOStream stream = OpenScratchStream();
            stream.AddRef();

            long note = stream.TableId.Value;
            Assert.NotEqual(0, note);

            stream.Dispose();
            Assert.True(stream.IsValid);

            IOStream fromNote = IOStream.FromTableId(note);
            Assert.Equal(stream, fromNote);
            Assert.Equal(stream.NativePointer, fromNote.NativePointer);

            fromNote.Dispose();
            Assert.False(stream.IsValid);

            // A note left over from a handle that is already gone releases nothing a second time.
            IOStream stale = IOStream.FromTableId(note);
            Assert.False(stale.IsValid);
            stale.Dispose();
            stale.Dispose();
        }

        private IOStream OpenScratchStream() {
            string path = _sdl.ScratchPath($"refcount-{Guid.NewGuid():N}.bin");
            System.IO.File.WriteAllBytes(path, [1, 2, 3, 4]);
            return IOStream.OpenRead(path);
        }
    }
}

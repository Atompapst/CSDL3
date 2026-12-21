// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System.Runtime.CompilerServices;
using CSDL.File;
using CSDL3.Tests.TestSupport;
using Assert = Xunit.Assert;

namespace CSDL3.Tests.Files {
    /// <summary>
    ///     The file-side handles as value types.
    /// </summary>
    /// <remarks>
    ///     Unlike most subsystems in this migration, this one has a real native library on every
    ///     machine that runs the suite - core SDL - so these are behaviour tests rather than
    ///     zero-value tests. <see cref="IOStream" /> is deliberately still a class and is only used
    ///     here as the thing a storage container is not.
    /// </remarks>
    [Collection(SdlCollection.Name)]
    public sealed class FileHandleTests {
        private readonly SdlFixture _sdl;

        public FileHandleTests(SdlFixture sdl) {
            _sdl = sdl;
        }

        [Fact]
        public void EachOfTheseIsAnEightByteValue() {
            Assert.Equal(sizeof(long), Unsafe.SizeOf<AsyncIO>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<AsyncIOQueue>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<Storage>());
        }

        [Fact]
        public void TheDefaultHandlesAreInert() {
            Assert.True(default(AsyncIO).IsDefault);
            Assert.True(default(AsyncIOQueue).IsDefault);
            Assert.True(default(Storage).IsDefault);

            default(AsyncIO).Dispose();
            default(AsyncIOQueue).Dispose();
            default(Storage).Dispose();

            Assert.Throws<ObjectDisposedException>(() => default(AsyncIO).Size);
            Assert.Throws<ObjectDisposedException>(() => default(Storage).IsReady);
            Assert.Throws<ObjectDisposedException>(() => default(AsyncIOQueue).Signal());
        }

        [Fact]
        public void AQueueSharedByCopies_IsOneQueue() {
            using AsyncIOQueue queue = new AsyncIOQueue();
            AsyncIOQueue copy = queue;

            Assert.Equal(queue, copy);
            Assert.Equal(queue.NativePointer, copy.NativePointer);

            // Signalling through one and waiting through the other only works if they are the same
            // native queue - which is the whole claim a value type has to keep making.
            copy.Signal();
            Assert.False(queue.WaitResult(out AsyncIOOutcome _, 0));
        }

        [Fact]
        public void DisposingAQueueThroughOneCopy_RetiresEveryCopy() {
            AsyncIOQueue queue = new AsyncIOQueue();
            AsyncIOQueue copy = queue;

            queue.Dispose();

            Assert.False(queue.IsValid);
            Assert.False(copy.IsValid);
            copy.Dispose(); // must not destroy it a second time
            Assert.Throws<ObjectDisposedException>(() => copy.Signal());
        }

        [Fact]
        public void ClosingAnAsyncFile_RetiresEveryCopyOfTheHandle() {
            string path = _sdl.ScratchPath($"asyncio-{Guid.NewGuid():N}.bin");
            System.IO.File.WriteAllBytes(path, [1, 2, 3, 4]);

            AsyncIO file = new AsyncIO(path, "r");
            AsyncIO copy = file;

            Assert.Equal(4, file.Size);
            Assert.Equal(file, copy);

            using AsyncIOQueue queue = new AsyncIOQueue();
            Assert.True(file.Close(flush: false, queue, IntPtr.Zero), CSDL.Error.GetError());

            // SDL_CloseAsyncIO invalidates the handle the moment it is queued, not when the task
            // finishes - and the copy has to know that too.
            Assert.False(file.IsValid);
            Assert.False(copy.IsValid);
            Assert.Throws<ObjectDisposedException>(() => copy.Size);

            file.Dispose(); // already closed: must not queue a second close
            copy.Dispose();
        }

        [Fact]
        public void AFileStorageContainer_WorksThroughAnyCopy() {
            using Storage storage = Storage.OpenFile(_sdl.ScratchDirectory);
            Storage copy = storage;

            Assert.Equal(storage, copy);
            Assert.True(copy.IsReady, CSDL.Error.GetError());

            string name = $"storage-{Guid.NewGuid():N}.txt";
            System.IO.File.WriteAllText(System.IO.Path.Combine(_sdl.ScratchDirectory, name), "hello");

            // Written through the filesystem, read back through a copy of the handle.
            Assert.True(copy.GetFileSize(name, out ulong length), CSDL.Error.GetError());
            Assert.Equal(5ul, length);
        }

        [Fact]
        public void ClosingAStorageContainer_RetiresEveryCopy() {
            Storage storage = Storage.OpenFile(_sdl.ScratchDirectory);
            Storage copy = storage;

            storage.Dispose();

            Assert.False(storage.IsValid);
            Assert.False(copy.IsValid);
            copy.Dispose(); // must not close it a second time
            Assert.Throws<ObjectDisposedException>(() => copy.IsReady);
        }

        [Fact]
        public void AClosedContainerIsNotTheZeroHandle() {
            Storage storage = Storage.OpenFile(_sdl.ScratchDirectory);
            storage.Dispose();

            Assert.False(storage.IsValid);
            Assert.False(storage.IsDefault);
            Assert.NotEqual(default, storage);
        }
    }
}

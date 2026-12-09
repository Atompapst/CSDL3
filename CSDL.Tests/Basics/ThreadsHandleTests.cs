// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System.Runtime.CompilerServices;
using CSDL.Threads;
using CSDL3.Tests.TestSupport;
using Assert = Xunit.Assert;
// System.Threading has its own Mutex, Semaphore and Thread; these are SDL's.
using Mutex = CSDL.Threads.Mutex;
using Semaphore = CSDL.Threads.Semaphore;
using Thread = CSDL.Threads.Thread;

namespace CSDL3.Tests.Basics {
    /// <summary>
    ///     The synchronisation primitives as value types, against a live SDL.
    /// </summary>
    /// <remarks>
    ///     These are the wrappers most likely to be copied into a closure and handed to another
    ///     thread, which is the whole reason the disposed flag cannot live in the wrapper: two copies
    ///     of a mutex must not be able to destroy it twice, and a worker still holding one after the
    ///     owner destroyed it must get an exception rather than a pointer into freed memory.
    /// </remarks>
    [Collection(SdlCollection.Name)]
    public sealed class ThreadsHandleTests {
        [Fact]
        public void EveryPrimitiveIsAnEightByteValue() {
            Assert.Equal(sizeof(long), Unsafe.SizeOf<Mutex>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<Condition>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<RWLock>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<Semaphore>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<Thread>());
        }

        [Fact]
        public void ACopyOfAMutex_LocksAndUnlocksTheSameMutex() {
            using Mutex mutex = new Mutex();
            Mutex copy = mutex;

            Assert.Equal(mutex, copy);
            Assert.Equal(mutex.NativePointer, copy.NativePointer);
            Assert.Equal(mutex.GetHashCode(), copy.GetHashCode());

            // SDL's mutexes are recursive, so a TryLock from this thread would succeed whether or not
            // the copy's Unlock did anything. Ask another thread, where recursion cannot mask it.
            mutex.Lock();
            Assert.False(TryLockFromAnotherThread(mutex), "the mutex should be held");
            copy.Unlock();
            Assert.True(TryLockFromAnotherThread(mutex), "the copy should have released the original's lock");
        }

        [Fact]
        public void DisposingThroughOneCopy_RetiresEveryOtherCopy() {
            Mutex mutex = new Mutex();
            Mutex copy = mutex;

            mutex.Dispose();

            Assert.False(mutex.IsValid);
            Assert.False(copy.IsValid);

            // The copy must not free it a second time, and must not reach SDL at all.
            copy.Dispose();
            Assert.Throws<ObjectDisposedException>(() => copy.Lock());
        }

        [Fact]
        public void AScopeGuardOverADestroyedLock_DisposesQuietly() {
            // The trap this conversion walked into: the guards used to read `_mutex.Handle` to test
            // for null. On a value type that throws ObjectDisposedException - inside a Dispose(),
            // where nothing was throwing before. They ask IsValid now.
            Mutex mutex = new Mutex();
            Guard guard = mutex.AcquireScope();

            mutex.Unlock();  // hand the lock back before pulling the mutex out from under the guard
            mutex.Dispose();

            guard.Dispose(); // must not throw
            default(Guard).Dispose(); // nor must a guard that never guarded anything
        }

        [Fact]
        public void AScopeGuardOverALiveLock_StillUnlocks() {
            using Mutex mutex = new Mutex();

            using (mutex.AcquireScope()) {
                Assert.False(TryLockFromAnotherThread(mutex), "the scope should hold the lock");
            }

            Assert.True(TryLockFromAnotherThread(mutex), "the scope should have released the lock");
        }

        [Fact]
        public void RWLockGuards_SurviveTheirLockBeingDestroyed() {
            RWLock rwlock = new RWLock();
            RWLockReadGuard read = rwlock.AcquireReadScope();
            rwlock.Unlock();

            rwlock.Dispose();

            read.Dispose();
            default(RWLockReadGuard).Dispose();
            default(RWLockWriteGuard).Dispose();
        }

        [Fact]
        public void AMutexCapturedByAWorkerThread_IsTheSameMutex() {
            using Mutex mutex = new Mutex();
            int counter = 0;

            Parallel.For(0, 64, _ => {
                Mutex captured = mutex; // a copy, in a closure, on another thread
                captured.Lock();
                try {
                    counter++;
                } finally {
                    captured.Unlock();
                }
            });

            Assert.Equal(64, counter);
        }

        [Fact]
        public void ASemaphoreCountIsSharedByEveryCopy() {
            using Semaphore semaphore = new Semaphore(0);
            Semaphore copy = semaphore;

            copy.Signal();
            copy.Signal();

            // The count lives in SDL, not in the wrapper - which is exactly why copying is safe.
            Assert.Equal(2u, semaphore.Value);
            Assert.True(semaphore.TryWait());
            Assert.Equal(1u, copy.Value);
        }

        [Fact]
        public void JoiningAThread_RetiresTheHandleForEveryCopy() {
            Thread thread = new Thread(_ => 42, "csdl-join-test");
            Thread copy = thread;

            thread.Wait(out int status);
            Assert.Equal(42, status);

            // SDL_WaitThread makes the handle invalid; a nulled field on one wrapper could never have
            // told the copy about it.
            Assert.False(thread.IsValid);
            Assert.False(copy.IsValid);
            Assert.Throws<InvalidOperationException>(() => copy.Wait(out _));

            thread.Dispose(); // already retired: must not reach SDL_DetachThread
            copy.Dispose();
        }

        [Fact]
        public void TheDefaultPrimitivesAreInert() {
            Mutex mutex = default;
            Semaphore semaphore = default;
            Thread thread = default;

            Assert.True(mutex.IsDefault);
            Assert.True(semaphore.IsDefault);
            Assert.True(thread.IsDefault);

            Assert.False(mutex.IsValid);
            Assert.Equal(0, semaphore.NativePointer);

            mutex.Dispose();
            semaphore.Dispose();
            thread.Dispose();

            Assert.Throws<ObjectDisposedException>(() => mutex.Lock());
            Assert.Throws<ObjectDisposedException>(() => semaphore.Value);
            Assert.Throws<InvalidOperationException>(() => thread.Wait(out _));
        }

        [Fact]
        public void AConditionRejectsAMutexThatIsGone() {
            using Condition condition = new Condition();
            Mutex mutex = new Mutex();
            mutex.Dispose();

            // Used to be a null check, which a value type can never fail. The question that actually
            // matters is whether the mutex is still there.
            Assert.Throws<ArgumentException>(() => condition.WaitTimeout(mutex, 0));
            Assert.Throws<ArgumentException>(() => condition.WaitTimeout(default, 0));
        }

        /// <summary>
        ///     Takes the lock from a different thread and gives it straight back, reporting whether it
        ///     was free. SDL's mutexes are recursive, so this is the only way to ask honestly.
        /// </summary>
        /// <remarks>
        ///     A dedicated thread rather than <c>Task.Run</c>: blocking on a task lets the runtime
        ///     inline it onto the calling thread, and then recursion masks the very thing being asked.
        /// </remarks>
        private static bool TryLockFromAnotherThread(Mutex mutex) {
            bool acquired = false;
            System.Threading.Thread probe = new System.Threading.Thread(() => {
                acquired = mutex.TryLock();
                if (acquired) mutex.Unlock();
            });
            probe.Start();
            probe.Join();
            return acquired;
        }
    }
}

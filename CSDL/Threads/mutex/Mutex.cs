// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using CSDL.Extensions;
namespace CSDL.Threads {
    /// <inheritdoc cref="CSDL.Internal.Docs.Mutex"/>
    public readonly partial struct Mutex {
        /// <inheritdoc cref="CSDL.Internal.Docs.Mutex.CreateMutex"/>
        public Mutex() : this(SDL.CreateMutex().ThrowIfInvalid(), HandleKind.Owned) { }

        /// <inheritdoc cref="CSDL.Internal.Docs.Mutex.LockMutex"/>
        public void Lock() {
            SDL.LockMutex(Handle);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Mutex.TryLockMutex"/>
        public bool TryLock() {
            return SDL.TryLockMutex(Handle);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Mutex.UnlockMutex"/>
        public void Unlock() {
            SDL.UnlockMutex(Handle);
        }

        /// <summary>
        /// Acquire the mutex and return a scope guard that unlocks on Dispose.
        /// Usage: <c>using var _ = mutex.AcquireScope();</c>
        /// </summary>
        public Guard AcquireScope() {
            Lock();
            return new Guard(this);
        }

        /// <summary>
        /// Try to acquire the mutex without blocking. Returns true and a valid guard on success.
        /// </summary>
        public bool TryAcquireScope(out Guard guard) {
            if (SDL.TryLockMutex(Handle)) {
                guard = new Guard(this);
                return true;
            }
            guard = default;
            return false;
        }

    }
}

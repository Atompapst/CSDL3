// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.Threads {
    /// <summary>
    /// Scope guard that unlocks a write lock on Dispose.
    /// </summary>
    public readonly struct RWLockWriteGuard : IDisposable {
        private readonly RWLock _rwlock;

        internal RWLockWriteGuard(RWLock rwlock) {
            _rwlock = rwlock;
        }

        /// <remarks>
        ///     <see cref="RWLock" /> is a value now, so the old null check is gone - and reading its
        ///     Handle to test for null would throw on a default guard rather than pass quietly. Asking
        ///     whether the lock is still live is both the honest question and the safe one: a guard
        ///     over a lock that was destroyed has nothing left to unlock.
        /// </remarks>
        public void Dispose() {
            if (_rwlock.IsValid) {
                _rwlock.Unlock();
            }
        }
    }
}

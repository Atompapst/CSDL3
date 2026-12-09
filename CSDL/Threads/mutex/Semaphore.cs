// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using CSDL.Extensions;
namespace CSDL.Threads {
    /// <inheritdoc cref="CSDL.Internal.Docs.Mutex"/>
    public readonly partial struct Semaphore {
        /// <inheritdoc cref="CSDL.Internal.Docs.Mutex.CreateSemaphore"/>
        public Semaphore(uint initialValue)
            : this(SDL.CreateSemaphore(initialValue).ThrowIfInvalid(), HandleKind.Owned) { }

        /// <inheritdoc cref="CSDL.Internal.Docs.Mutex.WaitSemaphore"/>
        public void Wait() {
            SDL.WaitSemaphore(Handle);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Mutex.TryWaitSemaphore"/>
        public bool TryWait() {
            return SDL.TryWaitSemaphore(Handle);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Mutex.WaitSemaphoreTimeout"/>
        public bool WaitTimeout(int timeoutMS) {
            return SDL.WaitSemaphoreTimeout(Handle, timeoutMS);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Mutex.SignalSemaphore"/>
        public void Signal() {
            SDL.SignalSemaphore(Handle);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Mutex.GetSemaphoreValue"/>
        public uint Value => SDL.GetSemaphoreValue(Handle);

    }
}

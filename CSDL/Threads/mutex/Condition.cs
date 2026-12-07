// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using CSDL.Extensions;

namespace CSDL.Threads {
    /// <inheritdoc cref="CSDL.Internal.Docs.Mutex"/>
    public readonly partial struct Condition {
        /// <inheritdoc cref="CSDL.Internal.Docs.Mutex.CreateCondition"/>
        public Condition() : this(SDL.CreateCondition().ThrowIfInvalid(), HandleKind.Owned) { }

        /// <inheritdoc cref="CSDL.Internal.Docs.Mutex.SignalCondition"/>
        public void Signal() {
            SDL.SignalCondition(Handle);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Mutex.BroadcastCondition"/>
        public void Broadcast() {
            SDL.BroadcastCondition(Handle);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Mutex.WaitCondition"/>
        public void Wait(Mutex mutex) {
            mutex.ThrowIfInvalid(nameof(mutex));
            SDL.WaitCondition(Handle, mutex.Handle);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Mutex.WaitConditionTimeout"/>
        public bool WaitTimeout(Mutex mutex, int timeoutMS) {
            mutex.ThrowIfInvalid(nameof(mutex));
            return SDL.WaitConditionTimeout(Handle, mutex.Handle, timeoutMS);
        }

    }
}

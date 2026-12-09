// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using CSDL.Extensions;

namespace CSDL.Threads {
    /// <summary>
    /// Extension methods for <see cref="TLSID"/> - a thread-local-storage slot. Declare one
    /// (typically as a <see langword="static"/> field, left at its default value) and use it from
    /// any thread; SDL lazily assigns the slot the first time it's used via <see cref="Get"/> or
    /// <see cref="Set"/>, and each thread thereafter gets its own independent value for it.
    /// </summary>
    public static class TLSIDExtension {
        // One native thunk per managed destructor. SDL may call it on any thread at thread exit or
        // SDL_CleanupTLS, long after Set returned, so it has to stay rooted for good - but only once
        // per delegate, not once per Set call.
        private static readonly ConcurrentDictionary<TLSDestructorCallback, SDL_TLSDestructorCallbackNative> Destructors =
            new ConcurrentDictionary<TLSDestructorCallback, SDL_TLSDestructorCallbackNative>();

        /// <inheritdoc cref="CSDL.Internal.Docs.Thread.GetTLS"/>
        public static IntPtr Get(this ref TLSID id) {
            return SDL.GetTLS(ref Slot(ref id));
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Thread.SetTLS"/>
        public static bool Set(this ref TLSID id, IntPtr value, TLSDestructorCallback? destructor = null) {
            SDL_TLSDestructorCallbackNative native = null!;
            if (destructor != null) {
                native = Destructors.GetOrAdd(destructor, static d => TLSDestructorCallbackWrapper.Create(d));
            }

            return SDL.SetTLS(ref Slot(ref id), value, native).LogIfFalse();
        }

        // SDL assigns the id lazily with a compare-and-swap on the SDL_TLSID itself, so it has to
        // work on the caller's storage - a copy would let two threads each win their own CAS and
        // end up with different ids. TLSID is a single AtomicInt, so the reinterpretation is exact.
        private static ref AtomicInt Slot(ref TLSID id) {
            return ref Unsafe.As<TLSID, AtomicInt>(ref id);
        }
    }
}

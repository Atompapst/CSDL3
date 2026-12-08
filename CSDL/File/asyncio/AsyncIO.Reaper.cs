// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System.Threading;
using CSDL.Extensions;

namespace CSDL.File {
    /// <summary>
    ///     Process-wide queue that <see cref="AsyncIO.Dispose" /> hands its close request to.
    /// </summary>
    /// <remarks>
    ///     SDL_CloseAsyncIO only queues the close once every other task of the file has been
    ///     collected; until then it keeps a pointer to the queue it was given. A queue that is
    ///     destroyed right after the call (as a temporary one would be) can therefore be written
    ///     to after it was freed. The reaper outlives every close it is handed and is drained
    ///     lazily, because SDL only frees the SDL_AsyncIO once its close result was collected.
    ///     It is not a <see cref="HandleTable" /> entry, so a reset cannot drop it; it is
    ///     destroyed by <see cref="Init.Quit" /> before SDL_Quit unloads the async IO backend.
    /// </remarks>
    internal static class AsyncIOReaper {
        private static readonly Lock Sync = new Lock();
        private static NativePtr<Opaque.SdlAsyncIOQueue> _queue;

        internal static bool Close(NativePtr<Opaque.SdlAsyncIO> handle) {
            lock (Sync) {
                if (_queue.IsNull) {
                    _queue = SDL.CreateAsyncIOQueue();
                    if (_queue.IsNull) {
                        Error.LogError(nameof(SDL.CreateAsyncIOQueue));
                        return false;
                    }
                }

                DrainLocked();
                return SDL.CloseAsyncIO(handle, false, _queue, System.IntPtr.Zero).LogIfFalse();
            }
        }

        /// <summary>Collects finished closes so SDL can free their SDL_AsyncIO.</summary>
        internal static void Drain() {
            lock (Sync) {
                DrainLocked();
            }
        }

        /// <summary>Waits for the closes in flight and destroys the queue.</summary>
        internal static void Shutdown() {
            lock (Sync) {
                if (_queue.IsNull) {
                    return;
                }

                SDL.DestroyAsyncIOQueue(_queue);
                _queue = default;
            }
        }

        private static void DrainLocked() {
            if (_queue.IsNull) {
                return;
            }

            AsyncIOOutcome outcome = default;
            while (SDL.GetAsyncIOResult(_queue, ref outcome)) {
                outcome = default;
            }
        }
    }
}

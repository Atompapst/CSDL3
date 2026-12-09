// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using CSDL.Extensions;
namespace CSDL.File {
    public readonly partial struct AsyncIO {
        /// <inheritdoc cref="CSDL.Internal.Docs.Asyncio.AsyncIOFromFile"/>
        public AsyncIO(string file, string mode)
            : this(SDL.AsyncIOFromFile(file, mode).ThrowIfInvalid(), HandleKind.Owned) { }

        /// <inheritdoc cref="CSDL.Internal.Docs.Asyncio.GetAsyncIOSize"/>
        public long Size => SDL.GetAsyncIOSize(Handle);

        /// <inheritdoc cref="CSDL.Internal.Docs.Asyncio.ReadAsyncIO"/>
        public bool Read(IntPtr ptr, ulong offset, ulong size, AsyncIOQueue queue, IntPtr userdata) {
            return SDL.ReadAsyncIO(Handle, ptr, offset, size, queue.Handle, userdata).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Asyncio.WriteAsyncIO"/>
        public bool Write(IntPtr ptr, ulong offset, ulong size, AsyncIOQueue queue, IntPtr userdata) {
            return SDL.WriteAsyncIO(Handle, ptr, offset, size, queue.Handle, userdata).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Asyncio.CloseAsyncIO"/>
        public bool Close(bool flush, AsyncIOQueue queue, IntPtr userdata) {
            if (!SDL.CloseAsyncIO(Handle, flush, queue.Handle, userdata).LogIfFalse()) {
                return false;
            }

            Invalidate();
            return true;
        }

    }

}

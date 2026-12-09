// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using CSDL.Extensions;

namespace CSDL.File {
    public readonly partial struct IOStream {
        /// <summary>
        /// Creates an <see cref="IOStream"/> backed by application-provided callbacks, matching
        /// <c>SDL_OpenIO</c>. <paramref name="userData"/> (if any) is handed back to every one of the
        /// callbacks unchanged - it does not need to be pinned or otherwise kept alive by the caller,
        /// this instance already does that for as long as the stream is open.
        /// </summary>
        public static IOStream FromCustom(
            IOStreamInterface.SizeDelegate size,
            IOStreamInterface.SeekDelegate seek,
            IOStreamInterface.ReadDelegate read,
            IOStreamInterface.WriteDelegate write,
            IOStreamInterface.FlushDelegate flush,
            IOStreamInterface.CloseDelegate close,
            object? userData = null) {
            IOStreamInterface iface = default;
            iface.InitVersion();
            string id = iface.Attach(size, seek, read, write, flush, close, userData, out IntPtr userdataPtr);

            try {
                NativePtr<Opaque.SdlIOStream> handle = SDL.OpenIO(in iface, userdataPtr).ThrowIfInvalid();
                // The callbacks were keyed by a Guid because they had to exist before this call. Now
                // that the stream does, they move onto its pointer - so every copy of the value finds
                // them, and Dispose still can after the handle is retired.
                IOStreamInterface.Rehome(id, CallbackIdFor(handle.Ptr));
                return new IOStream(handle, HandleKind.Owned);
            } catch {
                IOStreamInterface.Detach(id);
                throw;
            }
        }
    }
}

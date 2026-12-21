// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL {
    public readonly partial struct SharedObject {
        /// <inheritdoc cref="CSDL.Internal.Docs.SharedObject.LoadObject"/>
        public SharedObject(string sofile) : this(Load(sofile), HandleKind.Owned) { }

        private static NativePtr<Opaque.SdlSharedObject> Load(string sofile) {
            NativePtr<Opaque.SdlSharedObject> handle = SDL.LoadObject(sofile);
            if (handle.IsNull) {
                throw new SDLException($"SDL.LoadObject failed: {Error.GetError()}");
            }
            return handle;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.SharedObject.LoadFunction"/>
        public IntPtr LoadFunction(string name) {
            IntPtr address = SDL.LoadFunction(Handle, name);
            if (address == IntPtr.Zero) {
                Error.Throw(nameof(SDL.LoadFunction));
            }
            return address;
        }

    }
}

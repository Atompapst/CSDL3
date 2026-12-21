// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using CSDL.Extensions;

namespace CSDL.Video {
    public readonly partial struct MetalView {
        private static void EnsureVideo() {
            Init.InitSubSystem(InitFlags.Video);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Metal.Metal_CreateView"/>
        /// <remarks>
        ///     The view is not owned by <paramref name="window"/>: SDL_DestroyWindow leaves it alone, so
        ///     it has to be disposed on its own.
        /// </remarks>
        public MetalView(Window window) : this(Create(window), HandleKind.Owned) { }

        private static NativePtr<CSDL.Opaque.SdlMetalView> Create(Window window) {
            EnsureVideo();
            window.ThrowIfInvalid(nameof(window));
            return SDL.Metal_CreateView(window.Handle).ThrowIfInvalid();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Metal.Metal_GetLayer"/>
        public IntPtr Layer => SDL.Metal_GetLayer(Handle);

    }
}

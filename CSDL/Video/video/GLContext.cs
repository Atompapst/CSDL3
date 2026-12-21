// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

namespace CSDL.Video {
    public readonly partial struct GLContext {

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.GL_MakeCurrent"/>
        public bool MakeCurrent(Window window) {
            if (!SDL.GL_MakeCurrent(window.Handle, Handle)) {
                Error.LogError(nameof(MakeCurrent));
                return false;
            }

            return true;
        }
    }
}

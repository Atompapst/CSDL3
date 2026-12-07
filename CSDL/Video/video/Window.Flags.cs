// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using CSDL.Extensions;
namespace CSDL.Video {
    public readonly partial struct Window {

        /// <summary>
        /// window usable with OpenGL context.
        /// </summary>
        public bool OpenGL => Flags.HasFlag(WindowFlags.Opengl);

        /// <summary>
        /// window usable for Vulkan surface
        /// </summary>
        public bool Vulkan => Flags.HasFlag(WindowFlags.Vulkan);

        /// <summary>
        /// window usable for Metal view
        /// </summary>
        public bool Metal => Flags.HasFlag(WindowFlags.Metal);

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.SetWindowFullscreen"/>
        public bool Fullscreen {
            get => Flags.HasFlag(WindowFlags.Fullscreen);
            set => SetWindowFullscreen(value);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.SetWindowAlwaysOnTop"/>
        public bool AlwaysOnTop {
            get => Flags.HasFlag(WindowFlags.AlwaysOnTop);
            set => SetWindowAlwaysOnTop(value);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.SetWindowBordered"/>
        public bool Bordered {
            get => !Flags.HasFlag(WindowFlags.Borderless);
            set => SetWindowBordered(value);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.SetWindowFocusable"/>
        public bool Focusable {
            get => !Flags.HasFlag(WindowFlags.NotFocusable);
            set => SetWindowFocusable(value);
        }


        /// <inheritdoc cref="CSDL.Internal.Docs.Video.SetWindowResizable"/>
        public bool Resizable {
            get => Flags.HasFlag(WindowFlags.Resizable);
            set => SetWindowResizable(value);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.SetWindowModal"/>
        public bool Modal {
            get => Flags.HasFlag(WindowFlags.Modal);
            set => SetWindowModal(value);
        }

        /// <summary>
        /// window is in fill-document mode (Emscripten only), since SDL 3.4.0
        /// </summary>
        public bool FillDocument {
            get => Flags.HasFlag(WindowFlags.FillDocument);
            set => SetWindowFillDocument(value);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.SetWindowKeyboardGrab"/>
        public bool KeyboardGrab {
            get => GetWindowKeyboardGrab();
            set => SetWindowKeyboardGrab(value);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.SetWindowMousePassthrough"/>
        public bool MousePassthrough {
            get => Flags.HasFlag(WindowFlags.MousePassthrough);
            set => SDL.SetWindowMousePassthrough(Handle, value).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.SetWindowMouseGrab"/>
        public bool MouseGrab {
            get => GetWindowMouseGrab();
            set => SetWindowMouseGrab(value);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.SetWindowAlwaysOnTop"/>
        private bool SetWindowAlwaysOnTop(bool onTop) {
            return SDL.SetWindowAlwaysOnTop(Handle, onTop).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.SetWindowBordered"/>
        private bool SetWindowBordered(bool bordered) {
            return SDL.SetWindowBordered(Handle, bordered).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.SetWindowFocusable"/>
        private bool SetWindowFocusable(bool focusable) {
            return SDL.SetWindowFocusable(Handle, focusable).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.SetWindowResizable"/>
        private bool SetWindowResizable(bool resizable) {
            return SDL.SetWindowResizable(Handle, resizable).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.SetWindowModal"/>
        private bool SetWindowModal(bool modal) {
            return SDL.SetWindowModal(Handle, modal).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.SetWindowFullscreen"/>
        private bool SetWindowFullscreen(bool fullscreen) {
            bool changed = SDL.SetWindowFullscreen(Handle, fullscreen).LogIfFalse();
            if (changed) {
                InvalidateWindowSurfaces();
            }
            return changed;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.SetWindowFillDocument"/>
        private bool SetWindowFillDocument(bool fill) {
            return SDL.SetWindowFillDocument(Handle, fill).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.GetWindowKeyboardGrab"/>
        private bool GetWindowKeyboardGrab() {
            return SDL.GetWindowKeyboardGrab(Handle);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.SetWindowKeyboardGrab"/>
        private bool SetWindowKeyboardGrab(bool grabbed) {
            return SDL.SetWindowKeyboardGrab(Handle, grabbed).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.GetWindowMouseGrab"/>
        private bool GetWindowMouseGrab() {
            return SDL.GetWindowMouseGrab(Handle);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.SetWindowMouseGrab"/>
        private bool SetWindowMouseGrab(bool grabbed) {
            return SDL.SetWindowMouseGrab(Handle, grabbed).LogIfFalse();
        }

    }
}

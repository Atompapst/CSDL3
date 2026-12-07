// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using CSDL.Extensions;
namespace CSDL.Video {
    public readonly partial struct Window {
        /// <inheritdoc cref="CSDL.Internal.Docs.Video.ShowWindow"/>
        public bool Show() {
            return SDL.ShowWindow(Handle).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.HideWindow"/>
        public bool Hide() {
            return SDL.HideWindow(Handle).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.MaximizeWindow"/>
        public bool Maximize() {
            return SDL.MaximizeWindow(Handle).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.MinimizeWindow"/>
        public bool Minimize() {
            return SDL.MinimizeWindow(Handle).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.RestoreWindow"/>
        public bool Restore() {
            return SDL.RestoreWindow(Handle).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.RaiseWindow"/>
        public bool Raise() {
            return SDL.RaiseWindow(Handle).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.SetWindowParent"/>
        public bool SetWindowParent(Window parent) {
            return SDL.SetWindowParent(Handle, parent.Handle.Ptr).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.GetWindowSurface"/>
        /// <remarks>
        ///     The surface belongs to the window, so it is borrowed rather than owned and dies with the
        ///     window without being tracked. SDL does replace it behind our back on a resize, though, and
        ///     that is not a destruction the owner link can see - so a pointer SDL has not handed us
        ///     before means the old surface is gone, and every handle to it is retired here.
        /// </remarks>
        /// <returns>The window's surface, or <see langword="default"/> if this driver has none.</returns>
        public Surface GetWindowSurface() {
            NativePtr<SurfaceData> s = SDL.GetWindowSurface(Handle);
            if (s.IsNull) {
                return default;
            }

            if (!HandleTable.IsInterned(s.Ptr)) {
                InvalidateWindowSurfaces();
            }

            return new Surface(s, HandleKind.Borrowed, AsOwner);
        }

        /// <summary>Retires every handle to a surface this window lent out.</summary>
        private void InvalidateWindowSurfaces() {
            HandleTable.InvalidateOwnedBy<SurfaceData>(AsOwner);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.UpdateWindowSurface"/>
        public bool UpdateWindowSurface() {
            return SDL.UpdateWindowSurface(Handle).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.UpdateWindowSurfaceRects"/>
        public bool UpdateWindowSurfaceRects(Rect[] rects) {
            if (rects == null || rects.Length == 0) return true;
            NativePtr<Rect> raw = rects.ToUnmanaged();
            try {
                return SDL.UpdateWindowSurfaceRects(Handle, raw, rects.Length).LogIfFalse();
            }
            finally {
                raw.Free();
            }
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.DestroyWindowSurface"/>
        public bool DestroyWindowSurface() {
            bool destroyed = SDL.DestroyWindowSurface(Handle).LogIfFalse();
            if (destroyed) {
                InvalidateWindowSurfaces();
            }
            return destroyed;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.ShowWindowSystemMenu"/>
        public bool ShowWindowSystemMenu(int x, int y) {
            return SDL.ShowWindowSystemMenu(Handle, x, y).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.SyncWindow"/>
        public bool SyncWindow() {
            return SDL.SyncWindow(Handle).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.WindowHasSurface"/>
        public bool HasSurface => SDL.WindowHasSurface(Handle);

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.SetWindowSurfaceVSync"/>
        /// <inheritdoc cref="CSDL.Internal.Docs.Video.GetWindowSurfaceVSync"/>
        public int SurfaceVSync {
            get {
                SDL.GetWindowSurfaceVSync(Handle, out int vsync).LogIfFalse();
                return vsync;
            }
            set => SDL.SetWindowSurfaceVSync(Handle, value).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.SetWindowHitTest"/>
        /// <remarks>
        ///     The delegate that has to stay alive for as long as SDL may call it is kept in
        ///     <see cref="CallbackRegistry"/> under a key derived from the window pointer, not in a field
        ///     here. A field would be per copy of the handle, and every copy of a window has to agree on
        ///     which callback is installed - there is only one window underneath them.
        /// </remarks>
        public bool SetHitTest(HitTest? callback, IntPtr callbackData = default) {
            nint window = Handle.Ptr;

            if (callback == null) {
                if (!SDL.SetWindowHitTest(Handle, null!, callbackData).LogIfFalse()) {
                    return false;
                }

                ClearHitTest(window);
                return true;
            }

            SDL_HitTestNative native = HitTestWrapper.Create(callback);
            ClearHitTest(window);
            CallbackRegistry.Register(HitTestId(window), callback, native);
            if (!SDL.SetWindowHitTest(Handle, native, callbackData).LogIfFalse()) {
                ClearHitTest(window);
                return false;
            }

            return true;
        }

        private static string HitTestId(nint window) {
            return $"hittest:{window}";
        }

        /// <summary>Drops the hit-test delegate installed on this window, if there is one.</summary>
        private static void ClearHitTest(nint window) {
            CallbackRegistry.Unregister<HitTest, SDL_HitTestNative>(HitTestId(window));
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.SetWindowShape"/>
        public bool SetShape(Surface shape) {
            return SDL.SetWindowShape(Handle, shape.Handle).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.FlashWindow"/>
        public bool Flash(FlashOperation operation) {
            return SDL.FlashWindow(Handle, operation).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetRenderer"/>
        internal NativePtr<CSDL.Opaque.SdlRenderer> GetRenderer() {
            return SDL.GetRenderer(Handle).LogIfInvalid();
        }
    }
}

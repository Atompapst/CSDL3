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
        /// <param name="parent">The new parent, or <see langword="default"/> to make this a toplevel window again.</param>
        /// <remarks>
        ///     SDL destroys a child together with its parent, so on success this window moves under
        ///     <paramref name="parent"/> and goes stale with it - and back to no owner when the parent
        ///     is cleared.
        /// </remarks>
        public bool SetWindowParent(Window parent) {
            NativePtr<CSDL.Opaque.SdlWindow> parentHandle = parent.IsDefault
                ? NativePtr<CSDL.Opaque.SdlWindow>.Zero
                : parent.Handle;
            if (!SDL.SetWindowParent(Handle, parentHandle.Ptr).LogIfFalse()) return false;

            HandleTable.Reparent(_id, parent.IsDefault ? OwnerId.None : parent.AsOwner);
            return true;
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

        /// <summary>
        ///     Lets go of everything CSDL attached to a window SDL is about to destroy: its hit-test
        ///     delegate, its iOS animation callback and the GPU devices that claimed it.
        /// </summary>
        private static void Detach(nint window) {
            ClearHitTest(window);
            CallbackRegistry.Unregister<iOSAnimationCallback, SDL_iOSAnimationCallbackNative>(Apple.AnimationCallbackIdFor(window));
            CSDL.GPU.GPUWindowClaims.ReleaseAll(window);
        }

        /// <summary>
        ///     <see cref="Detach"/>es every window SDL is about to destroy along with
        ///     <paramref name="window"/> - its children and popups, at any depth.
        /// </summary>
        /// <remarks>
        ///     Asks SDL rather than the handle table, so windows CSDL never wrapped are covered too.
        ///     Must run before <c>SDL_DestroyWindow</c>, while the parent links can still be read.
        /// </remarks>
        private static void DetachDescendants(nint window) {
            IntPtr list = SDL.GetWindows(out int count);
            if (list == IntPtr.Zero) return;

            NativePtr<NativePtr<CSDL.Opaque.SdlWindow>> windows = list;
            for (int i = 0; i < count; i++) {
                NativePtr<CSDL.Opaque.SdlWindow> candidate = windows[i];
                for (NativePtr<CSDL.Opaque.SdlWindow> up = SDL.GetWindowParent(candidate); !up.IsNull; up = SDL.GetWindowParent(up)) {
                    if (up.Ptr != window) continue;
                    Detach(candidate.Ptr);
                    break;
                }
            }

            Memory.Free(list);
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

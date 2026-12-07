// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using CSDL.Extensions;

namespace CSDL.Video {
    public readonly partial struct Window {
        private static void EnsureVideo() {
            Init.InitSubSystem(InitFlags.Video);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.CreateWindow"/>
        public Window(string title, int width, int height, WindowFlags flags = 0)
            : this(Create(title, width, height, flags), HandleKind.Owned) { }

        private static NativePtr<CSDL.Opaque.SdlWindow> Create(string title, int width, int height, WindowFlags flags) {
            EnsureVideo();
            return SDL.CreateWindow(title, width, height, flags).ThrowIfInvalid();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.CreateWindow"/>
        public Window(string title, Resolution resolution, WindowFlags flags = 0)
            : this(title, ResolutionHelper.GetResolutionInfo(resolution).Width, ResolutionHelper.GetResolutionInfo(resolution).Height, flags) { }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.CreateWindowWithProperties"/>
        /// <remarks>
        ///     A window created with a <see cref="WindowCreateProperties.Parent"/> is a child that SDL
        ///     destroys together with that parent (SDL_DestroyWindow destroys every child first), so
        ///     the parent is read back after creation and becomes this window's owner.
        /// </remarks>
        public Window(WindowCreateProperties properties) {
            NativePtr<CSDL.Opaque.SdlWindow> window = CreateWithProperties(properties);
            HandleTable.TryFindOwner(SDL.GetWindowParent(window), out OwnerId parent);
            _id = HandleTable.Acquire(window, HandleKind.Owned, parent);
        }

        private static NativePtr<CSDL.Opaque.SdlWindow> CreateWithProperties(WindowCreateProperties properties) {
            EnsureVideo();
            return SDL.CreateWindowWithProperties(properties.Handle).ThrowIfInvalid();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.CreatePopupWindow"/>
        /// <remarks>
        ///     SDL destroys a popup together with the window it was opened against, so this window names
        ///     <paramref name="parent"/> as its owner and goes stale with it.
        /// </remarks>
        public Window(Window parent, int offsetX, int offsetY, int width, int height, WindowFlags flags = 0)
            : this(SDL.CreatePopupWindow(parent.Handle, offsetX, offsetY, width, height, flags).ThrowIfInvalid(), HandleKind.Owned, parent.AsOwner) { }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.GetWindowFromID"/>
        internal Window(uint id)
            : this(SDL.GetWindowFromID(id).ThrowIfInvalid(), HandleKind.Borrowed) { }

        /// <summary>
        /// Resolves a <see cref="WindowID"/> - e.g. one read off an event such as
        /// <c>WindowEvent.WindowID</c> - back into its <see cref="Window"/>, or <see langword="default"/>
        /// if no window with that ID currently exists (it may already have been destroyed).
        /// </summary>
        /// <inheritdoc cref="CSDL.Internal.Docs.Video.GetWindowFromID"/>
        public static Window FromID(WindowID id) {
            EnsureVideo();
            return new Window(SDL.GetWindowFromID(id).LogIfInvalid());
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.GetWindowFlags"/>
        public WindowFlags Flags => SDL.GetWindowFlags(Handle);

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.GetGrabbedWindow"/>
        /// <returns>The window with input grab, or <see langword="default"/> if no window has it.</returns>
        public static Window GrabbedWindow {
            get {
                EnsureVideo();
                return new Window(SDL.GetGrabbedWindow());
            }
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.GetWindows"/>
        public static Window[] Windows => GetWindows();

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.CreateWindowAndRenderer"/>
        public static void CreateWindowAndRenderer(string title, int width, int height, WindowFlags flags, out Window window, out Renderer renderer) {
            EnsureVideo();
            SDL.CreateWindowAndRenderer(title, width, height, flags, out NativePtr<CSDL.Opaque.SdlWindow> windowPtr, out NativePtr<CSDL.Opaque.SdlRenderer> rendererPtr).ThrowIfFalse();
            window = new Window(windowPtr, HandleKind.Owned);
            renderer = new Renderer(rendererPtr, HandleKind.Owned, window.AsOwner, outlivesWindow: true);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.GetWindowICCProfile"/>
        public IntPtr GetWindowICCProfile(out nuint size) {
            // `length` may be a caller-supplied field, whose address is not safe to hand to native
            // code (a GC compaction mid-call could relocate it). Use a local instead and copy out.
            nuint localLength = 0;
            IntPtr result = SDL.GetWindowICCProfile(Handle, NativePtr<nuint>.FromRef(ref localLength)).LogIfInvalid();
            size = localLength;
            return result;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.GetWindows"/>
        private static Window[] GetWindows() {
            EnsureVideo();
            IntPtr ptr = SDL.GetWindows(out int count);
            if (ptr == IntPtr.Zero) {
                Error.LogError(nameof(GetWindows));
                return Array.Empty<Window>();
            }

            NativePtr<NativePtr<CSDL.Opaque.SdlWindow>> windows = ptr;
            Window[] result = new Window[count];
            for (int i = 0; i < count; i++) {
                result[i] = new Window(windows[i]);
            }
            Memory.Free(ptr);
            return result;
        }
    }
}

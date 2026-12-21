// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using CSDL.Extensions;

namespace CSDL.Video {
    public readonly partial struct Renderer {
        /// <inheritdoc cref="CSDL.Internal.Docs.Render.CreateRenderer"/>
        /// <remarks>
        ///     This renderer names <paramref name="window"/> as its owner, so destroying the window makes
        ///     it - and every texture under it - stale at once, which is what SDL does to them natively.
        ///     <para>
        ///         It still has to be disposed separately. SDL tears a window's renderer down without
        ///         freeing it so that the two can be destroyed in either order; see
        ///         <see cref="Dispose"/>.
        ///     </para>
        /// </remarks>
        public Renderer(Window window, string? name = null)
            : this(SDL.CreateRenderer(window.Handle, name).ThrowIfInvalid(), HandleKind.Owned, window.AsOwner,
                   outlivesWindow: true) { }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.CreateSoftwareRenderer"/>
        /// <remarks>
        ///     A software renderer draws into <paramref name="surface"/> and is worthless without it, so
        ///     it is owned by the surface: freeing the surface makes the renderer stale rather than
        ///     leaving it pointed at reclaimed pixels.
        ///     <para>
        ///         Unlike a window's renderer this one has to be disposed <em>before</em> its surface.
        ///         SDL ties the two together in no way at all, and <c>SDL_DestroyRenderer</c> flushes
        ///         pending commands into the surface on its way out. Disposing it afterwards is a no-op
        ///         rather than a flush, which costs the renderer allocation until <c>SDL_Quit</c>.
        ///     </para>
        /// </remarks>
        public Renderer(Surface surface)
            : this(SDL.CreateSoftwareRenderer(surface.Handle).ThrowIfInvalid(), HandleKind.Owned, surface.AsOwner) { }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.CreateRendererWithProperties"/>
        /// <remarks>
        ///     SDL ties the renderer to the window or surface named inside
        ///     <paramref name="properties"/>, so it is read back after creation and becomes the owner,
        ///     exactly as with <see cref="Renderer(Window, string)"/> and <see cref="Renderer(Surface)"/>.
        ///     Without one of those - or with a window or surface CSDL does not know - the renderer has
        ///     no owner and has to be disposed on its own.
        /// </remarks>
        public Renderer(RendererCreateProperties properties) {
            NativePtr<CSDL.Opaque.SdlRenderer> renderer =
                SDL.CreateRendererWithProperties(properties.Handle).ThrowIfInvalid();
            OwnerId owner = OwnerOfTarget(renderer, out bool outlivesOwner);
            _id = HandleTable.Acquire(renderer, HandleKind.Owned, owner, outlivesOwner);
        }

        /// <summary>
        ///     Whatever SDL destroys <paramref name="renderer" /> together with, as SDL itself recorded
        ///     it: the window it presents to, or else the surface a software renderer draws into.
        /// </summary>
        /// <param name="renderer">The renderer to look up.</param>
        /// <param name="outlivesOwner">
        ///     Whether one release is still owed after the owner is gone - true for a window, whose
        ///     destruction only tears the renderer down (<c>SDL_DestroyRendererWithoutFreeing</c>).
        /// </param>
        private static OwnerId OwnerOfTarget(NativePtr<CSDL.Opaque.SdlRenderer> renderer, out bool outlivesOwner) {
            outlivesOwner = false;

            NativePtr<CSDL.Opaque.SdlWindow> window = SDL.GetRenderWindow(renderer);
            if (!window.IsNull) {
                outlivesOwner = true;
                return HandleTable.TryFindOwner(window, out OwnerId windowOwner) ? windowOwner : OwnerId.None;
            }

            NativePtr<SurfaceData> surface = CSDL.SDL.GetPointerProperty(
                SDL.GetRendererProperties(renderer), Props.RendererSurfacePointer, IntPtr.Zero);
            return HandleTable.TryFindOwner(surface, out OwnerId surfaceOwner) ? surfaceOwner : OwnerId.None;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetRenderer"/>
        /// <remarks>
        ///     A view of the window's existing renderer: it resolves and compares as the same handle the
        ///     creator holds, and disposing it does nothing.
        /// </remarks>
        public static Renderer GetRenderer(Window window) {
            return new Renderer(window.GetRenderer(), HandleKind.Borrowed, window.AsOwner);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetRendererFromTexture"/>
        /// <inheritdoc cref="GetRenderer(Window)" path="/remarks"/>
        public static Renderer GetRenderer(Texture texture) {
            return new Renderer(SDL.GetRendererFromTexture(texture.Handle).LogIfInvalid(), HandleKind.Borrowed);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetSoftwareRendererSurface"/>
        /// <remarks>
        ///     Only valid for a software renderer (see <see cref="IsSoftwareRenderer"/>). On success
        ///     the renderer moves under <paramref name="surface"/>, as with
        ///     <see cref="Renderer(Surface)"/>: SDL detaches it from any window, so a window's
        ///     destruction no longer reaches it, but freeing the surface leaves it drawing into
        ///     reclaimed pixels.
        /// </remarks>
        public bool SetSoftwareTarget(Surface surface) {
            surface.ThrowIfInvalid(nameof(surface));
            NativePtr<CSDL.Opaque.SdlRenderer> renderer = Handle;
            OwnerId previousWindow = SoftwareWindowOf(renderer, SDL.GetRenderWindow(renderer));

            if (!SDL.SetSoftwareRendererSurface(renderer, surface.Handle).LogIfFalse()) return false;

            HandleTable.Reparent(_id, surface.AsOwner, survivesOwner: false);

            // Leaving a window destroys the window surface this renderer drew into.
            if (!previousWindow.IsNone) HandleTable.InvalidateOwnedBy<SurfaceData>(previousWindow);
            return true;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetSoftwareRendererWindow"/>
        /// <remarks>
        ///     Only valid for a software renderer (see <see cref="IsSoftwareRenderer"/>). On success
        ///     the renderer moves under <paramref name="window"/>, as with
        ///     <see cref="Renderer(Window, string)"/>: SDL now destroys it - and frees its textures -
        ///     together with the window, and it still has to be disposed afterwards.
        /// </remarks>
        public bool SetSoftwareTarget(Window window) {
            window.ThrowIfInvalid(nameof(window));
            NativePtr<CSDL.Opaque.SdlRenderer> renderer = Handle;
            OwnerId previousWindow = SoftwareWindowOf(renderer, SDL.GetRenderWindow(renderer));

            if (!SDL.SetSoftwareRendererWindow(renderer, window.Handle).LogIfFalse()) return false;

            HandleTable.Reparent(_id, window.AsOwner, survivesOwner: true);

            // Moving to another window destroys the surface of the one left behind. Staying put is
            // a no-op in SDL and keeps it.
            if (!previousWindow.IsNone && previousWindow != window.AsOwner) {
                HandleTable.InvalidateOwnedBy<SurfaceData>(previousWindow);
            }

            return true;
        }
    }
}

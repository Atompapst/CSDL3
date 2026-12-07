// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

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
        ///     The window, if any, is named inside <paramref name="properties"/> and is not read back
        ///     here, so this renderer has no owner and has to be disposed on its own. Prefer
        ///     <see cref="Renderer(Window, string)"/> when the window is known.
        /// </remarks>
        public Renderer(RendererCreateProperties properties)
            : this(SDL.CreateRendererWithProperties(properties.Handle).ThrowIfInvalid(), HandleKind.Owned) { }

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
        /// <remarks>Only valid for a software renderer (see <see cref="IsSoftwareRenderer"/>).</remarks>
        public bool SetSoftwareTarget(Surface surface) {
            surface.ThrowIfInvalid(nameof(surface));
            return SDL.SetSoftwareRendererSurface(Handle, surface.Handle).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetSoftwareRendererWindow"/>
        /// <remarks>Only valid for a software renderer (see <see cref="IsSoftwareRenderer"/>).</remarks>
        public bool SetSoftwareTarget(Window window) {
            window.ThrowIfInvalid(nameof(window));
            return SDL.SetSoftwareRendererWindow(Handle, window.Handle).LogIfFalse();
        }
    }
}

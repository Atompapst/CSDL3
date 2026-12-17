// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using CSDL.Extensions;
using CSDL.Video;

namespace CSDL.TTF {
    /// <summary>
    /// A text engine that lays out <see cref="TextObject"/> instances for drawing on an SDL
    /// <see cref="Renderer"/>.
    /// </summary>
    public readonly partial struct RendererTextEngine {
        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.CreateRendererTextEngine"/>
        public RendererTextEngine(Renderer renderer)
            : this(Create(renderer), renderer.AsOwner) { }

        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.CreateRendererTextEngineWithProperties"/>
        /// <remarks>
        /// The renderer is named inside <paramref name="properties"/> and read back out of it here, so
        /// this engine is owned by it exactly as the constructor taking a <see cref="Renderer"/> is.
        /// </remarks>
        public RendererTextEngine(RendererTextEngineCreateProperties properties)
            : this(SDL.CreateRendererTextEngineWithProperties(properties.Handle).ThrowIfInvalid(),
                   OwnerOf(properties)) { }

        private static NativePtr<Opaque.SdlTextEngine> Create(Renderer renderer) {
            renderer.ThrowIfInvalid(nameof(renderer));
            return SDL.CreateRendererTextEngine(renderer.Handle).ThrowIfInvalid();
        }

        /// <summary>The renderer named in the property set, as something to be owned by.</summary>
        /// <remarks>
        /// The pointer is already interned - the caller had to have a <see cref="Renderer"/> to put it
        /// there - so this borrows a view of that slot rather than registering a second identity.
        /// </remarks>
        private static OwnerId OwnerOf(RendererTextEngineCreateProperties properties) {
            nint renderer = properties.Renderer.Get();
            if (renderer == 0) return OwnerId.None;

            return new Renderer(new NativePtr<CSDL.Opaque.SdlRenderer>(renderer), HandleKind.Borrowed).AsOwner;
        }
    }
}

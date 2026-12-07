// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using CSDL.Extensions;

namespace CSDL.TTF {
    /// <summary>
    /// A text engine that lays out <see cref="TextObject"/> instances for drawing onto SDL
    /// surfaces.
    /// </summary>
    public readonly partial struct SurfaceTextEngine {
        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.CreateSurfaceTextEngine"/>
        public SurfaceTextEngine()
            : this(SDL.CreateSurfaceTextEngine().ThrowIfInvalid()) { }
    }
}

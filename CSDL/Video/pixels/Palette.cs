// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using CSDL.Extensions;
namespace CSDL.Video {
    public readonly partial struct Palette {

        /// <inheritdoc cref="CSDL.Internal.Docs.Pixels.CreatePalette"/>
        public Palette(int ncolors)
            : this(SDL.CreatePalette(ncolors).LogIfInvalid(), true) { }

        /// <inheritdoc cref="CSDL.Internal.Docs.Pixels.SetPaletteColors"/>
        public bool SetColors(Color[] colors, int firstColor = 0) {
            int ncolors = colors?.Length ?? 0;
            unsafe {
                fixed (Color* c = colors) {
                    return SDL.SetPaletteColors(Handle, c, firstColor, ncolors).LogIfFalse();
                }
            }

        }
    }
}

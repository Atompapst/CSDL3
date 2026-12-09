// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using CSDL.Extensions;
namespace CSDL.Video {
    public readonly partial struct Texture {
        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetTextureSize"/>
        public FPoint Size => GetSize();

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetTextureProperties"/>
        public TextureProperties Properties => new TextureProperties(GetProperties());

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetTextureBlendMode"/>
        public BlendMode BlendMode {
            get => GetBlendMode();
            set => SetBlendMode(value);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetTextureScaleMode"/>
        public ScaleMode ScaleMode {
            get => GetScaleMode();
            set => SetScaleMode(value);
        }

        /// <summary>
        /// Gets or Sets the AlphaMod
        /// </summary>
        /// <seealso cref="GetTextureAlphaMod"/>
        /// <seealso cref="SetTextureAlphaMod"/>
        public byte AlphaMod {
            get => GetTextureAlphaMod();
            set => SetTextureAlphaMod(value);
        }
        
        /// <summary>
        /// Gets or Sets the AlphaModFloat
        /// </summary>
        /// <seealso cref="GetTextureAlphaModFloat"/>
        /// <seealso cref="SetTextureAlphaModFloat"/>
        public float AlphaModFloat {
            get => GetTextureAlphaModFloat();
            set => SetTextureAlphaModFloat(value);
        }

        /// <summary>
        /// Gets or Sets the ColorMod
        /// </summary>
        /// <seealso cref="GetTextureColorMod"/>
        /// <seealso cref="SetTextureColorMod"/>
        public Color ColorMod {
            get => GetTextureColorMod();
            set => SetTextureColorMod(value);
        }

        /// <summary>
        /// Gets or Sets the ColorModFloat
        /// </summary>
        /// <seealso cref="GetTextureColorModFloat"/>
        /// <seealso cref="SetTextureColorModFloat"/>
        public FColor ColorModFloat {
            get => GetTextureColorModFloat();
            set => SetTextureColorModFloat(value);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.CreateTexture"/>
        public Texture(Renderer renderer, int width, int height, PixelFormat format, TextureAccess access)
            : this(SDL.CreateTexture(renderer.Handle, format, access, width, height).ThrowIfInvalid(), HandleKind.Owned, renderer.AsOwner) { }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.CreateTextureFromSurface"/>
        public Texture(Renderer renderer, Surface surface)
            : this(SDL.CreateTextureFromSurface(renderer.Handle, surface.Handle).ThrowIfInvalid(), HandleKind.Owned, renderer.AsOwner) { }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.CreateTextureWithProperties"/>
        public Texture(Renderer renderer, TextureCreateProperties properties)
            : this(SDL.CreateTextureWithProperties(renderer.Handle, properties.Handle).ThrowIfInvalid(), HandleKind.Owned, renderer.AsOwner) { }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.LoadTexture"/>
        public static Texture Load(Renderer renderer, string file) {
            Error.ThrowIfNullOrWhiteSpace(file, nameof(file), nameof(SDL.LoadTexture));
            return new Texture(SDL.LoadTexture(renderer.Handle, file).ThrowIfInvalid(), HandleKind.Owned, renderer.AsOwner);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.LoadTexture_IO"/>
        public static Texture Load(Renderer renderer, CSDL.File.IOStream source, bool closeAfter = false) {
            NativePtr<TextureData> result = SDL.LoadTexture_IO(renderer.Handle, source.Handle, closeAfter);
            // SDL closes the stream even when loading fails.
            if (closeAfter) source.Invalidate();
            return new Texture(result.ThrowIfInvalid(nameof(SDL.LoadTexture_IO)), HandleKind.Owned, renderer.AsOwner);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetTextureSize"/>
        private FPoint GetSize() {
            SDL.GetTextureSize(Handle, out float w, out float h).LogIfFalse();
            return new FPoint(w, h);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetTextureProperties"/>
        private uint GetProperties() {
            PropertiesID id = SDL.GetTextureProperties(Handle);
            if (id.Value == 0) {
                Error.LogError(nameof(GetProperties));
            }
            return id.Value;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetTextureBlendMode"/>
        private BlendMode GetBlendMode() {
            SDL.GetTextureBlendMode(Handle, out BlendMode mode).LogIfFalse();
            return mode;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetTextureBlendMode"/>
        private bool SetBlendMode(BlendMode mode) {
            return SDL.SetTextureBlendMode(Handle, mode).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetTextureScaleMode"/>
        private ScaleMode GetScaleMode() {
            SDL.GetTextureScaleMode(Handle, out ScaleMode mode).LogIfFalse();
            return mode;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetTextureScaleMode"/>
        private bool SetScaleMode(ScaleMode mode) {
            return SDL.SetTextureScaleMode(Handle, mode).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetTextureAlphaMod"/>
        private byte GetTextureAlphaMod() {
            SDL.GetTextureAlphaMod(Handle, out byte alphaMod).LogIfFalse();
            return alphaMod;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetTextureAlphaMod"/>
        private bool SetTextureAlphaMod(byte alphaMod) {
            return SDL.SetTextureAlphaMod(Handle, alphaMod).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetTextureAlphaModFloat"/>
        private float GetTextureAlphaModFloat() {
            SDL.GetTextureAlphaModFloat(Handle, out float alphaMod).LogIfFalse();
            return alphaMod;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetTextureAlphaModFloat"/>
        private bool SetTextureAlphaModFloat(float alphaMod) {
            return SDL.SetTextureAlphaModFloat(Handle, alphaMod).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetTextureColorMod"/>
        private Color GetTextureColorMod() {
            SDL.GetTextureColorMod(Handle, out byte r, out byte g, out byte b).LogIfFalse();
            return new Color(r, g, b);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetTextureColorMod"/>
        private bool SetTextureColorMod(Color color) {
            return SDL.SetTextureColorMod(Handle, color.R, color.G, color.B).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetTextureColorModFloat"/>
        private FColor GetTextureColorModFloat() {
            SDL.GetTextureColorModFloat(Handle, out float r, out float g, out float b).LogIfFalse();
            return new FColor(r, g, b);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetTextureColorModFloat"/>
        private bool SetTextureColorModFloat(FColor color) {
            return SDL.SetTextureColorModFloat(Handle, color.R, color.G, color.B).LogIfFalse();
        }

        /// <summary>
        /// The palette used with this texture, for palettized (indexed) pixel formats.
        /// </summary>
        /// <remarks><see langword="default"/> means the texture has no palette; setting it removes one.</remarks>
        public Palette Palette {
            get => GetPalette();
            set => SetPalette(value);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetTexturePalette"/>
        private Palette GetPalette() {
            return new Palette(SDL.GetTexturePalette(Handle), owner: AsOwner);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetTexturePalette"/>
        private bool SetPalette(Palette palette) {
            return SDL.SetTexturePalette(Handle, CSDL.Video.Palette.HandleOrZero(palette)).LogIfFalse();
        }


        /// <inheritdoc cref="CSDL.Internal.Docs.Render.LockTexture"/>
        public bool Lock(Rect? rect, out IntPtr pixels, out int pitch) {
            ref readonly Rect rectRef = ref rect.AsRef(out Rect rectVal);
            return SDL.LockTexture(Handle, in rectRef, out pixels, out pitch).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.LockTextureToSurface"/>
        /// <returns>The locked region as a surface, or <see langword="default"/> if locking failed.</returns>
        /// <remarks>
        ///     SDL owns the surface and frees it in <see cref="Unlock"/> (and when the texture is
        ///     destroyed), so it is a child of this texture: every copy of it goes stale at either
        ///     point. Disposing it yourself is not needed and frees nothing.
        /// </remarks>
        public Surface LockToSurface(Rect? rect) {
            ref readonly Rect rectRef = ref rect.AsRef(out Rect rectVal);
            nint surface = 0;
            if (!SDL.LockTextureToSurface(Handle, in rectRef, NativePtr<nint>.FromRef(ref surface)).LogIfFalse()) {
                return default;
            }
            return new Surface(surface, HandleKind.Borrowed, AsOwner);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.UnlockTexture"/>
        /// <remarks>Also retires the surface <see cref="LockToSurface"/> handed out, which SDL frees here.</remarks>
        public void Unlock() {
            SDL.UnlockTexture(Handle);
            HandleTable.InvalidateOwnedBy<SurfaceData>(AsOwner);
        }


        /// <inheritdoc cref="CSDL.Internal.Docs.Render.UpdateTexture"/>
        public bool Update(Rect? rect, IntPtr pixels, int pitch) {
            ref readonly Rect rectRef = ref rect.AsRef(out Rect rectVal);
            return SDL.UpdateTexture(Handle, in rectRef, pixels, pitch).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.UpdateNVTexture"/>
        public bool UpdateNV(Rect? rect, IntPtr yPlane, int yPitch, IntPtr uvPlane, int uvPitch) {
            Rect rectVal = rect.GetValueOrDefault();
            NativePtr<Rect> rectPtr = rect.HasValue ? NativePtr<Rect>.FromRef(ref rectVal) : NativePtr<Rect>.Zero;
            return SDL.UpdateNVTexture(Handle, rectPtr, yPlane, yPitch, uvPlane, uvPitch).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.UpdateYUVTexture"/>
        public bool UpdateYUV(Rect? rect, IntPtr yPlane, int yPitch, IntPtr uPlane, int uPitch, IntPtr vPlane, int vPitch) {
            Rect rectVal = rect.GetValueOrDefault();
            NativePtr<Rect> rectPtr = rect.HasValue ? NativePtr<Rect>.FromRef(ref rectVal) : NativePtr<Rect>.Zero;
            return SDL.UpdateYUVTexture(Handle, rectPtr, yPlane, yPitch, uPlane, uPitch, vPlane, vPitch).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetRendererFromTexture"/>
        /// <returns>A borrowed view of the owning renderer, or <see langword="default"/> if there is none.</returns>
        public Renderer GetRenderer() {
            return new Renderer(SDL.GetRendererFromTexture(Handle).LogIfInvalid());
        }

    }
}

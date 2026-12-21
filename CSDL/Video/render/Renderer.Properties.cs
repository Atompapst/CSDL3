// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using CSDL.Extensions;

namespace CSDL.Video {
    public readonly partial struct Renderer {
        /// <summary>The renderer property this library stores <see cref="ClearColor"/> under.</summary>
        private const string ClearColorProperty = "csdl.renderer.clear_color";

        private static readonly Color DefaultClearColor = new Color(34, 54, 69);

        /// <summary>
        /// Gets or sets the color used to clear this renderer's target in <see cref="Clear"/>.
        /// </summary>
        /// <remarks>
        /// SDL has no clear colour of its own, so this one is kept in the renderer's own property set
        /// rather than in a field. That is per renderer rather than per handle: setting it through one
        /// copy of the handle is visible through every other, and it is reclaimed when SDL destroys the
        /// renderer.
        /// </remarks>
        /// <seealso cref="Clear"/>
        public Color ClearColor {
            get {
                long packed = new Properties.NumberProperty(GetProperties(), ClearColorProperty).Get(-1);
                if (packed < 0) return DefaultClearColor;
                return new Color((byte)(packed >> 24), (byte)(packed >> 16), (byte)(packed >> 8), (byte)packed);
            }
            set {
                long packed = ((long)value.R << 24) | ((long)value.G << 16) | ((long)value.B << 8) | value.A;
                new Properties.NumberProperty(GetProperties(), ClearColorProperty).Set(packed);
            }
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetRendererName"/>
        public string Name => GetRendererName();

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetRendererProperties"/>
        public RendererProperties Properties => new RendererProperties(GetProperties());

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetDefaultTextureScaleMode"/>
        public ScaleMode ScaleMode {
            get => GetDefaultTextureScaleMode();
            set => SetDefaultTextureScaleMode(value);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetRenderViewport"/>
        public Rect Viewport {
            get => GetViewport();
            set => SetViewport(value);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetRenderViewportFloat"/>
        public FRect ViewportFloat {
            get => GetViewportFloat();
            set => SetViewportFloat(value);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetRenderVSync"/>
        public int Vsync {
            get => GetVsync();
            set => SetVsync(value);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetRenderClipRect"/>
        public Rect ClipRect {
            get => GetClipRect();
            set => SetClipRect(value);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetRenderClipRectFloat"/>
        public FRect ClipRectFloat {
            get => GetClipRectFloat();
            set => SetClipRectFloat(value);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetRenderColorScale"/>
        public float ColorScale {
            get => GetColorScale();
            set => SetColorScale(value);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetRenderDrawBlendMode"/>
        public BlendMode DrawBlendMode {
            get => GetDrawBlendMode();
            set => SetDrawBlendMode(value);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetRenderDrawColor"/>
        public Color DrawColor {
            get => GetDrawColor();
            set => SetDrawColor(value);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetRenderDrawColorFloat"/>
        public FColor DrawColorF {
            get => GetDrawColorFloat();
            set => SetDrawColorFloat(value);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetRenderScale"/>
        public FPoint Scale {
            get => GetScale();
            set => SetScale(value);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetRenderHDRHeadroom"/>
        /// <remarks>Set to <c>0</c> to fall back to the headroom of the window associated with the renderer.</remarks>
        public float HDRHeadroom {
            get => GetHDRHeadroom();
            set => SetHDRHeadroom(value);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.RenderClipEnabled"/>
        public bool ClipEnabled => SDL.RenderClipEnabled(Handle);

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetRenderLogicalPresentation"/>
        public Presentation LogicalPresentation => GetLogicalPresentation();

        /// <summary>
        /// <c>true</c> if this renderer is the GPU-backed renderer (see <see cref="Macros.GPURenderer"/>).
        /// </summary>
        public bool IsGpuRenderer => Name == Macros.GPURenderer;

        /// <summary>
        /// <c>true</c> if this renderer is the software renderer (see <see cref="Macros.SoftwareRenderer"/>).
        /// </summary>
        public bool IsSoftwareRenderer => Name == Macros.SoftwareRenderer;

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.RenderDebugText"/>
        public static uint DebugTextCharacterSize => Macros.DebugTextFontCharacterSize;

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetRendererName"/>
        private string GetRendererName() {
            return SDL.GetRendererName(Handle).ToUtf8StringOrLog() ?? string.Empty;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetRendererProperties"/>
        private uint GetProperties() {
            PropertiesID id = SDL.GetRendererProperties(Handle);
            if (id.Value == 0) {
                Error.LogError(nameof(GetProperties));
            }
            return id.Value;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetDefaultTextureScaleMode"/>
        private ScaleMode GetDefaultTextureScaleMode() {
            SDL.GetDefaultTextureScaleMode(Handle, out ScaleMode mode).LogIfFalse();
            return mode;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetDefaultTextureScaleMode"/>
        private bool SetDefaultTextureScaleMode(ScaleMode mode) {
            return SDL.SetDefaultTextureScaleMode(Handle, mode).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetRenderViewport"/>
        private Rect GetViewport() {
            SDL.GetRenderViewport(Handle, out Rect rect).LogIfFalse();
            return rect;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetRenderViewport"/>
        private bool SetViewport(Rect rect) {
            return SDL.SetRenderViewport(Handle, rect).LogIfFalse();
        }
        
        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetRenderViewport"/>
        public bool SetViewport(Rect? rect) {
            ref readonly Rect rectRef = ref rect.AsRef(out Rect value);
            return SDL.SetRenderViewport(Handle, in rectRef).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetRenderViewportFloat"/>
        private FRect GetViewportFloat() {
            SDL.GetRenderViewportFloat(Handle, out FRect rect).LogIfFalse();
            return rect;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetRenderViewportFloat"/>
        private bool SetViewportFloat(FRect rect) {
            return SDL.SetRenderViewportFloat(Handle, rect).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetRenderViewportFloat"/>
        public bool SetViewportFloat(FRect? rect) {
            ref readonly FRect rectRef = ref rect.AsRef(out FRect value);
            return SDL.SetRenderViewportFloat(Handle, in rectRef).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetRenderVSync"/>
        private int GetVsync() {
            SDL.GetRenderVSync(Handle, out int vsync).LogIfFalse();
            return vsync;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetRenderVSync"/>
        private bool SetVsync(int vsync) {
            return SDL.SetRenderVSync(Handle, vsync).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetRenderClipRect"/>
        private Rect GetClipRect() {
            SDL.GetRenderClipRect(Handle, out Rect rect).LogIfFalse();
            return rect;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetRenderClipRect"/>
        private bool SetClipRect(Rect rect) {
            return SDL.SetRenderClipRect(Handle, rect).LogIfFalse();
        }

        /// <summary>
        /// Sets the clip rectangle, or disables clipping if <paramref name="rect"/> is <see langword="null"/>.
        /// </summary>
        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetRenderClipRect"/>
        public bool SetClipRect(Rect? rect) {
            ref readonly Rect rectRef = ref rect.AsRef(out Rect value);
            return SDL.SetRenderClipRect(Handle, in rectRef).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetRenderClipRectFloat"/>
        private FRect GetClipRectFloat() {
            SDL.GetRenderClipRectFloat(Handle, out FRect rect).LogIfFalse();
            return rect;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetRenderClipRectFloat"/>
        private bool SetClipRectFloat(FRect rect) {
            return SDL.SetRenderClipRectFloat(Handle, rect).LogIfFalse();
        }

        /// <summary>
        /// Sets the float clip rectangle, or disables clipping if <paramref name="rect"/> is <see langword="null"/>.
        /// </summary>
        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetRenderClipRectFloat"/>
        public bool SetClipRectFloat(FRect? rect) {
            ref readonly FRect rectRef = ref rect.AsRef(out FRect value);
            return SDL.SetRenderClipRectFloat(Handle, in rectRef).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetRenderColorScale"/>
        private float GetColorScale() {
            SDL.GetRenderColorScale(Handle, out float scale).LogIfFalse();
            return scale;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetRenderColorScale"/>
        private bool SetColorScale(float scale) {
            return SDL.SetRenderColorScale(Handle, scale).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetRenderDrawBlendMode"/>
        private BlendMode GetDrawBlendMode() {
            SDL.GetRenderDrawBlendMode(Handle, out BlendMode mode).LogIfFalse();
            return mode;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetRenderDrawBlendMode"/>
        private bool SetDrawBlendMode(BlendMode mode) {
            return SDL.SetRenderDrawBlendMode(Handle, mode).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetRenderDrawColor"/>
        private Color GetDrawColor() {
            SDL.GetRenderDrawColor(Handle, out byte r, out byte g, out byte b, out byte a).LogIfFalse();
            return new Color(r, g, b, a);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetRenderDrawColor"/>
        private bool SetDrawColor(Color color) {
            return SDL.SetRenderDrawColor(Handle, color.R, color.G, color.B, color.A).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetRenderDrawColorFloat"/>
        private FColor GetDrawColorFloat() {
            SDL.GetRenderDrawColorFloat(Handle, out float r, out float g, out float b, out float a).LogIfFalse();
            return new FColor(r, g, b, a);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetRenderDrawColorFloat"/>
        private bool SetDrawColorFloat(FColor color) {
            return SDL.SetRenderDrawColorFloat(Handle, color.R, color.G, color.B, color.A).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetRenderLogicalPresentation"/>
        private Presentation GetLogicalPresentation() {
            SDL.GetRenderLogicalPresentation(Handle, out int w, out int h, out RendererLogicalPresentation presentation).LogIfFalse();
            return new Presentation(w, h, presentation);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetRenderLogicalPresentation"/>
        public bool SetLogicalPresentation(int width, int height, RendererLogicalPresentation presentation) {
            return SDL.SetRenderLogicalPresentation(Handle, width, height, presentation).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetRenderHDRHeadroom"/>
        private float GetHDRHeadroom() {
            SDL.GetRenderHDRHeadroom(Handle, out float headroom).LogIfFalse();
            return headroom;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetRenderHDRHeadroom"/>
        private bool SetHDRHeadroom(float headroom) {
            return SDL.SetRenderHDRHeadroom(Handle, headroom).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetRenderScale"/>
        private FPoint GetScale() {
            SDL.GetRenderScale(Handle, out float x, out float y).LogIfFalse();
            return new FPoint(x, y);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetRenderScale"/>
        private bool SetScale(FPoint p) {
            return SDL.SetRenderScale(Handle, p.X, p.Y).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetRenderLogicalPresentationRect"/>
        public FRect GetLogicalPresentationRect() {
            SDL.GetRenderLogicalPresentationRect(Handle, out FRect rect).LogIfFalse();
            return rect;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.SetRenderLogicalPresentationRect"/>
        /// <remarks>
        ///     Only has an effect while the logical presentation mode is
        ///     <see cref="RendererLogicalPresentation.Custom"/>. Pass <see langword="null"/> to stretch to the
        ///     full output size.
        /// </remarks>
        public bool SetLogicalPresentationRect(FRect? rect) {
            FRect rectVal = rect.GetValueOrDefault();
            NativePtr<FRect> rectPtr = rect.HasValue ? NativePtr<FRect>.FromRef(ref rectVal) : NativePtr<FRect>.Zero;
            return SDL.SetRenderLogicalPresentationRect(Handle, rectPtr).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetRenderOutputSize"/>
        public Point GetOutputSize() {
            SDL.GetRenderOutputSize(Handle, out int w, out int h).LogIfFalse();
            return new Point(w, h);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.GetRenderSafeArea"/>
        public Rect GetSafeArea() {
            SDL.GetRenderSafeArea(Handle, out Rect rect).LogIfFalse();
            return rect;
        }

        public class Presentation {
            public int Height;
            public RendererLogicalPresentation RendererLogicalPresentation;
            public int Width;

            internal Presentation(int width, int height, RendererLogicalPresentation presentation) {
                Width = width;
                Height = height;
                RendererLogicalPresentation = presentation;
            }
        }
    }
}

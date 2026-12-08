// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using CSDL.Extensions;
using CSDL.Video;

namespace CSDL.TTF {
    public readonly partial struct TextObject {
        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.GetTextProperties"/>
        public TextProperties Properties => new TextProperties(GetProperties());

        /// <summary>
        /// Gets the <see cref="TTF.TextEngine"/> this text object is laid out with, or
        /// <see langword="default"/> if it has none.
        /// </summary>
        /// <remarks>
        /// Borrowed rather than remembered: the pointer SDL_ttf hands back is already interned, so this
        /// is a view of the very slot the owning wrapper sits in and compares equal to it.
        /// </remarks>
        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.GetTextEngine"/>
        public TextEngine Engine {
            get {
                NativePtr<Opaque.SdlTextEngine> engine = SDL.GetTextEngine(ref Ref);
                if (engine.IsNull) return default;

                return new TextEngine(HandleTable.Acquire(engine, HandleKind.Borrowed));
            }
        }

        /// <summary>
        /// Gets the <see cref="TTF.Font"/> this text object is laid out with, or
        /// <see langword="default"/> if it has none.
        /// </summary>
        /// <inheritdoc cref="Engine" path="/remarks"/>
        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.GetTextFont"/>
        public Font Font {
            get {
                NativePtr<Opaque.SdlFont> font = SDL.GetTextFont(ref Ref);
                return font.IsNull ? default : new Font(font, false);
            }
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.AppendTextString"/>
        public bool AppendString(string text) {
            return SDL.AppendTextString(ref Ref, text, 0).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.InsertTextString"/>
        public bool InsertString(int offset, string text) {
            return SDL.InsertTextString(ref Ref, offset, text, 0).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.DeleteTextString"/>
        public bool DeleteString(int offset, int length) {
            return SDL.DeleteTextString(ref Ref, offset, length).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.SetTextString"/>
        public bool SetString(string? text) {
            return SDL.SetTextString(ref Ref, text, 0).LogIfFalse();
        }

        /// <remarks>
        /// The text is re-homed under <paramref name="engine"/>: the engine that draws a text is the
        /// one whose destruction has to take it down, so the owner link has to follow it rather than
        /// stay on whichever engine the text was created with. The move happens in the handle table, on
        /// the slot, so every copy of this handle follows - the generation does not change and nothing
        /// goes stale.
        /// </remarks>
        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.SetTextEngine"/>
        public bool SetEngine(TextEngine engine) {
            if (!SDL.SetTextEngine(ref Ref, TextEngine.HandleOrZero(engine)).LogIfFalse()) return false;

            HandleTable.Reparent(_id, engine.AsOwner);
            return true;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.SetTextFont"/>
        /// <param name="font">the font to lay out with, or <see langword="default"/> to clear it.</param>
        /// <remarks>
        /// A font is not an owner here. <c>TTF_CloseFont</c> only clears itself off the texts laid out
        /// with it, so closing one leaves this text alive and still to be disposed.
        /// </remarks>
        public bool SetFont(Font font) {
            NativePtr<Opaque.SdlFont> handle = font.IsDefault ? default : font.Handle;
            return SDL.SetTextFont(ref Ref, handle).LogIfFalse();
        }

        /// <summary>
        /// Gets or sets the direction to be used for text shaping.
        /// </summary>
        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.GetTextDirection"/>
        public Direction Direction {
            get => SDL.GetTextDirection(ref Ref);
            set => SDL.SetTextDirection(ref Ref, value).LogIfFalse();
        }

        /// <summary>
        /// Gets or sets the script used for text shaping, as an
        /// <a href="https://unicode.org/iso15924/iso15924-codes.html">ISO 15924 code</a>.
        /// </summary>
        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.GetTextScript"/>
        public uint Script {
            get => SDL.GetTextScript(ref Ref);
            set => SDL.SetTextScript(ref Ref, value).LogIfFalse();
        }

        /// <summary>
        /// Gets or sets the color of the text.
        /// </summary>
        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.GetTextColor"/>
        public Color Color {
            get {
                SDL.GetTextColor(ref Ref, out byte r, out byte g, out byte b, out byte a).LogIfFalse();
                return new Color(r, g, b, a);
            }
            set => SDL.SetTextColor(ref Ref, value.R, value.G, value.B, value.A).LogIfFalse();
        }

        /// <summary>
        /// Gets or sets the color of the text, as normalized floating-point components.
        /// </summary>
        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.GetTextColorFloat"/>
        public FColor FloatColor {
            get {
                SDL.GetTextColorFloat(ref Ref, out float r, out float g, out float b, out float a).LogIfFalse();
                return new FColor(r, g, b, a);
            }
            set => SDL.SetTextColorFloat(ref Ref, value.R, value.G, value.B, value.A).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.GetTextPosition"/>
        public bool GetPosition(out int x, out int y) {
            return SDL.GetTextPosition(ref Ref, out x, out y).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.SetTextPosition"/>
        public bool SetPosition(int x, int y) {
            return SDL.SetTextPosition(ref Ref, x, y).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.GetTextSize"/>
        public bool GetSize(out int width, out int height) {
            return SDL.GetTextSize(ref Ref, out width, out height).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.GetTextWrapWidth"/>
        public bool GetWrapWidth(out int wrapWidth) {
            return SDL.GetTextWrapWidth(ref Ref, out wrapWidth).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.SetTextWrapWidth"/>
        public bool SetWrapWidth(int wrapWidth) {
            return SDL.SetTextWrapWidth(ref Ref, wrapWidth).LogIfFalse();
        }

        /// <summary>
        /// Gets or sets whether whitespace is visible - and takes up space - when wrapping.
        /// </summary>
        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.TextWrapWhitespaceVisible"/>
        public bool WrapWhitespaceVisible {
            get => SDL.TextWrapWhitespaceVisible(ref Ref);
            set => SDL.SetTextWrapWhitespaceVisible(ref Ref, value).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.UpdateText"/>
        public bool Update() {
            return SDL.UpdateText(ref Ref).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.DrawRendererText"/>
        public bool DrawViaRenderer(float x, float y) {
            if (!HasEngine(nameof(SDL.DrawRendererText))) return false;
            return SDL.DrawRendererText(ref Ref, x, y).LogIfFalse();
        }

        /// <summary>
        ///     TTF_DrawRendererText, TTF_GetGLTextDrawData and TTF_GetGPUTextDrawData dereference the
        ///     text's engine without checking it for NULL, so a text without one is turned away here.
        /// </summary>
        internal bool HasEngine(string operation) {
            if (!SDL.GetTextEngine(ref Ref).IsNull) {
                return true;
            }

            Error.SetError("Text has no text engine");
            Error.LogError(operation);
            return false;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.DrawSurfaceText"/>
        public bool DrawToSurface(int x, int y, Surface surface) {
            return SDL.DrawSurfaceText(ref Ref, x, y, surface.Handle).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.GetNextTextSubString"/>
        public bool GetNextSubString(in SubString substring, out SubString next) {
            return SDL.GetNextTextSubString(ref Ref, in substring, out next).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.GetPreviousTextSubString"/>
        public bool GetPreviousSubString(in SubString substring, out SubString previous) {
            return SDL.GetPreviousTextSubString(ref Ref, in substring, out previous).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.GetTextSubString"/>
        public bool GetSubString(int offset, out SubString substring) {
            return SDL.GetTextSubString(ref Ref, offset, out substring).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.GetTextSubStringForLine"/>
        public bool GetSubStringForLine(int line, out SubString substring) {
            return SDL.GetTextSubStringForLine(ref Ref, line, out substring).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.GetTextSubStringForPoint"/>
        public bool GetSubStringForPoint(int x, int y, out SubString substring) {
            return SDL.GetTextSubStringForPoint(ref Ref, x, y, out substring).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.GetTextSubStringsForRange"/>
        public SubString[] GetSubStringsForRange(int offset, int length) {
            IntPtr array = SDL.GetTextSubStringsForRange(ref Ref, offset, length, out int count);
            if (array == IntPtr.Zero) {
                Error.LogError(nameof(GetSubStringsForRange));
                return Array.Empty<SubString>();
            }

            NativePtr<IntPtr> pointers = array;
            SubString[] result = new SubString[count];
            for (int i = 0; i < count; i++) {
                result[i] = new NativePtr<SubString>(pointers[i]).Read();
            }

            Memory.Free(array);
            return result;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.GetTextProperties"/>
        private uint GetProperties() {
            PropertiesID id = SDL.GetTextProperties(ref Ref);
            if (id.Value == 0) {
                Error.LogError(nameof(GetProperties));
            }
            return id.Value;
        }
    }
}

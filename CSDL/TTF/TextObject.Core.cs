// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using CSDL.Extensions;

namespace CSDL.TTF {
    public readonly partial struct TextObject : INativeHandle, IEquatable<TextObject> {
        private readonly HandleId<Text> _id;

        internal TextObject(NativePtr<Text> handle, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, HandleKind.Owned, owner);
        }

        internal HandleId<Text> Id => _id;

        internal NativePtr<Text> Handle => HandleTable.Resolve(_id);

        internal ref Text Ref => ref Handle.AsRef();

        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.CreateText"/>
        /// <param name="engine">the backend to lay the text out with, or <see langword="default"/> for none.</param>
        /// <param name="font">the font to lay the text out with.</param>
        /// <param name="text">the UTF-8 text.</param>
        public TextObject(TextEngine engine, Font font, string text) {
            NativePtr<Text> handle = SDL.CreateText(TextEngine.HandleOrZero(engine), font.Handle, text, 0)
                .ThrowIfInvalid();
            _id = HandleTable.Acquire(handle, HandleKind.Owned, engine.AsOwner);
        }

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.DestroyText" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Text> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.DestroyText(ref handle.AsRef());
            }
        }

        public bool Equals(TextObject other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is TextObject other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(TextObject left, TextObject right) {
            return left.Equals(right);
        }

        public static bool operator !=(TextObject left, TextObject right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(TextObject)}({_id})";
        }
    }
}

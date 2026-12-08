// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.TTF {
    public readonly partial struct GLTextEngine : INativeHandle, IEquatable<GLTextEngine> {
        private readonly HandleId<Opaque.SdlTextEngine> _id;

        internal GLTextEngine(NativePtr<Opaque.SdlTextEngine> handle, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, HandleKind.Owned, owner);
        }

        internal HandleId<Opaque.SdlTextEngine> Id => _id;

        internal OwnerId AsOwner => _id.AsOwner;

        internal NativePtr<Opaque.SdlTextEngine> Handle => HandleTable.Resolve(_id);

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        public static implicit operator TextEngine(GLTextEngine engine) {
            return new TextEngine(engine._id);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.DestroyGLTextEngine" />
        /// <remarks>Every <see cref="TextObject" /> using this engine becomes invalid.</remarks>
        public void Dispose() {
            TextEngine.DestroyTextsOf(_id);
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlTextEngine> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.DestroyGLTextEngine(handle);
            }
        }

        public bool Equals(GLTextEngine other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is GLTextEngine other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(GLTextEngine left, GLTextEngine right) {
            return left.Equals(right);
        }

        public static bool operator !=(GLTextEngine left, GLTextEngine right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(GLTextEngine)}({_id})";
        }
    }
}

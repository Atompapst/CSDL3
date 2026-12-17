// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.Video {
    public readonly partial struct GLContext : INativeHandle, IEquatable<GLContext> {
        private readonly HandleId<CSDL.Opaque.SdlGLContext> _id;

        internal GLContext(NativePtr<CSDL.Opaque.SdlGLContext> handle, bool ownsHandle = false)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal GLContext(NativePtr<CSDL.Opaque.SdlGLContext> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal HandleId<CSDL.Opaque.SdlGLContext> TableId => _id;

        internal NativePtr<CSDL.Opaque.SdlGLContext> Handle => HandleTable.Resolve(_id);

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.GL_DestroyContext" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<CSDL.Opaque.SdlGLContext> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.GL_DestroyContext(handle);
            }
        }

        public bool Equals(GLContext other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is GLContext other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(GLContext left, GLContext right) {
            return left.Equals(right);
        }

        public static bool operator !=(GLContext left, GLContext right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(GLContext)}({_id})";
        }
    }
}

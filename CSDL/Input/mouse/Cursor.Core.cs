// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.Input {
    public readonly partial struct Cursor : INativeHandle, IEquatable<Cursor> {
        private readonly HandleId<Opaque.SdlCursor> _id;

        internal Cursor(NativePtr<Opaque.SdlCursor> handle, bool ownsHandle = false)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal Cursor(NativePtr<Opaque.SdlCursor> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal NativePtr<Opaque.SdlCursor> Handle => HandleTable.Resolve(_id);

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Mouse.DestroyCursor" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlCursor> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.DestroyCursor(handle);
            }
        }

        public bool Equals(Cursor other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is Cursor other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(Cursor left, Cursor right) {
            return left.Equals(right);
        }

        public static bool operator !=(Cursor left, Cursor right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"Cursor({_id})";
        }
    }
}

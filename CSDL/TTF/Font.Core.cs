// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.TTF {
    public readonly partial struct Font : INativeHandle, IEquatable<Font> {
        private readonly HandleId<Opaque.SdlFont> _id;

        internal Font(NativePtr<Opaque.SdlFont> handle, bool ownsHandle = true)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal Font(NativePtr<Opaque.SdlFont> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal HandleId<Opaque.SdlFont> TableId => _id;

        internal NativePtr<Opaque.SdlFont> Handle => HandleTable.Resolve(_id);

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.CloseFont" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlFont> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.CloseFont(handle);
            }
        }

        public bool Equals(Font other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is Font other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(Font left, Font right) {
            return left.Equals(right);
        }

        public static bool operator !=(Font left, Font right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(Font)}({_id})";
        }
    }
}

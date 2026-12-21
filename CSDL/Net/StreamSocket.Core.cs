// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.Net {
    public readonly partial struct StreamSocket : INativeHandle, IEquatable<StreamSocket> {
        private readonly HandleId<Opaque.SdlStreamSocket> _id;

        internal StreamSocket(NativePtr<Opaque.SdlStreamSocket> handle, bool ownsHandle = false)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal StreamSocket(NativePtr<Opaque.SdlStreamSocket> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal HandleId<Opaque.SdlStreamSocket> Id => _id;

        internal NativePtr<Opaque.SdlStreamSocket> Handle => HandleTable.Resolve(_id);

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Net.DestroyStreamSocket" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlStreamSocket> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.DestroyStreamSocket(handle);
            }
        }

        public bool Equals(StreamSocket other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is StreamSocket other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(StreamSocket left, StreamSocket right) {
            return left.Equals(right);
        }

        public static bool operator !=(StreamSocket left, StreamSocket right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(StreamSocket)}({_id})";
        }
    }
}

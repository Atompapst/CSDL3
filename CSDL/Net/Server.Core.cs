// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.Net {
    public readonly partial struct Server : INativeHandle, IEquatable<Server> {
        private readonly HandleId<Opaque.SdlServer> _id;

        internal Server(NativePtr<Opaque.SdlServer> handle, bool ownsHandle = false)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal Server(NativePtr<Opaque.SdlServer> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal HandleId<Opaque.SdlServer> Id => _id;

        internal NativePtr<Opaque.SdlServer> Handle => HandleTable.Resolve(_id);

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Net.DestroyServer" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlServer> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.DestroyServer(handle);
            }
        }

        public bool Equals(Server other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is Server other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(Server left, Server right) {
            return left.Equals(right);
        }

        public static bool operator !=(Server left, Server right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(Server)}({_id})";
        }
    }
}

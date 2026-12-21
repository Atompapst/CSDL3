// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.Net {
    public readonly partial struct DatagramSocket : INativeHandle, IEquatable<DatagramSocket> {
        private readonly HandleId<Opaque.SdlDatagramSocket> _id;

        internal DatagramSocket(NativePtr<Opaque.SdlDatagramSocket> handle, bool ownsHandle = false)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal DatagramSocket(NativePtr<Opaque.SdlDatagramSocket> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal HandleId<Opaque.SdlDatagramSocket> Id => _id;

        internal NativePtr<Opaque.SdlDatagramSocket> Handle => HandleTable.Resolve(_id);

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Net.DestroyDatagramSocket" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlDatagramSocket> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.DestroyDatagramSocket(handle);
            }
        }

        public bool Equals(DatagramSocket other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is DatagramSocket other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(DatagramSocket left, DatagramSocket right) {
            return left.Equals(right);
        }

        public static bool operator !=(DatagramSocket left, DatagramSocket right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(DatagramSocket)}({_id})";
        }
    }
}

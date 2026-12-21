// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using CSDL.Extensions;

namespace CSDL.File {
    public readonly partial struct Storage : INativeHandle, IEquatable<Storage> {
        private readonly HandleId<Opaque.SdlStorage> _id;

        internal Storage(NativePtr<Opaque.SdlStorage> handle, bool ownsHandle = true)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal Storage(NativePtr<Opaque.SdlStorage> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal HandleId<Opaque.SdlStorage> TableId => _id;

        internal static string CallbackIdFor(nint storage) {
            return $"storage:{storage}";
        }

        internal NativePtr<Opaque.SdlStorage> Handle => HandleTable.Resolve(_id);

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Storage.CloseStorage" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlStorage> handle, out bool ownsHandle)) return;
            if (!ownsHandle || handle.IsNull) return;

            try {
                SDL.CloseStorage(handle).LogIfFalse();
            } finally {
                StorageInterface.Detach(CallbackIdFor(handle.Ptr));
            }
        }

        public bool Equals(Storage other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is Storage other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(Storage left, Storage right) {
            return left.Equals(right);
        }

        public static bool operator !=(Storage left, Storage right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(Storage)}({_id})";
        }
    }
}

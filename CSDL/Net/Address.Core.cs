// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.Net {
    public readonly partial struct Address : INativeHandle, IEquatable<Address>, IComparable<Address> {
        private readonly HandleId<Opaque.SdlAddress> _id;

        internal Address(NativePtr<Opaque.SdlAddress> handle) {
            _id = HandleTable.AcquireShared(handle);
        }

        internal HandleId<Opaque.SdlAddress> TableId => _id;

        internal NativePtr<Opaque.SdlAddress> Handle => HandleTable.Resolve(_id);

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Net.UnrefAddress" />
        /// <remarks>
        ///     Releases one reference. SDL_net frees the address once every reference is gone.
        ///     <para>
        ///         Every <see cref="Address"/> for the same native address shares one handle-table
        ///         entry that counts the references taken, not the copies of this value. Call this
        ///         exactly once per reference you obtained: disposing the same value twice, or two
        ///         copies of it, gives back a reference another holder still relies on, and that
        ///         holder's address can then be freed under it.
        ///     </para>
        /// </remarks>
        public void Dispose() {
            if (!HandleTable.ReleaseShared(_id, out NativePtr<Opaque.SdlAddress> handle)) return;
            if (!handle.IsNull) {
                SDL.UnrefAddress(handle);
            }
        }

        public bool Equals(Address other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is Address other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(Address left, Address right) {
            return left.Equals(right);
        }

        public static bool operator !=(Address left, Address right) {
            return !left.Equals(right);
        }
    }
}

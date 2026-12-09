// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.Video {
    public readonly partial struct Texture : INativeHandle, IEquatable<Texture>, IHandleOwner {
        private readonly HandleId<TextureData> _id;

        internal Texture(NativePtr<TextureData> texture, bool ownsHandle = false)
            : this(texture, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal Texture(NativePtr<TextureData> texture, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(texture, kind, owner);
        }

        internal HandleId<TextureData> Id => _id;

        internal OwnerId AsOwner => _id.AsOwner;

        OwnerId IHandleOwner.AsOwner => _id.AsOwner;

        internal NativePtr<TextureData> Handle => HandleTable.Resolve(_id);

        internal ref TextureData Ref => ref Handle.AsRef();

        internal static NativePtr<TextureData> HandleOrZero(Texture texture) {
            return texture.IsDefault ? NativePtr<TextureData>.Zero : texture.Handle;
        }

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.DestroyTexture" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<TextureData> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.DestroyTexture(handle);
            }
        }

        public bool Equals(Texture other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is Texture other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(Texture left, Texture right) {
            return left.Equals(right);
        }

        public static bool operator !=(Texture left, Texture right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(Texture)}({_id})";
        }
    }
}

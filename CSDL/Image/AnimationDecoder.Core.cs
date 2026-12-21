// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using CSDL.Extensions;

namespace CSDL.Image {
    public readonly partial struct AnimationDecoder : INativeHandle, IEquatable<AnimationDecoder> {
        private readonly HandleId<Opaque.SdlAnimationDecoder> _id;

        internal AnimationDecoder(NativePtr<Opaque.SdlAnimationDecoder> handle, bool ownsHandle = true)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal AnimationDecoder(NativePtr<Opaque.SdlAnimationDecoder> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal HandleId<Opaque.SdlAnimationDecoder> TableId => _id;

        internal NativePtr<Opaque.SdlAnimationDecoder> Handle => HandleTable.Resolve(_id);

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Image.CloseAnimationDecoder" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlAnimationDecoder> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.CloseAnimationDecoder(handle).LogIfFalse();
            }
        }

        public bool Equals(AnimationDecoder other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is AnimationDecoder other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(AnimationDecoder left, AnimationDecoder right) {
            return left.Equals(right);
        }

        public static bool operator !=(AnimationDecoder left, AnimationDecoder right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(AnimationDecoder)}({_id})";
        }
    }
}

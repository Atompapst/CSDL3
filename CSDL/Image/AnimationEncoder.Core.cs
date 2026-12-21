// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using CSDL.Extensions;

namespace CSDL.Image {
    public readonly partial struct AnimationEncoder : INativeHandle, IEquatable<AnimationEncoder> {
        private readonly HandleId<Opaque.SdlAnimationEncoder> _id;

        internal AnimationEncoder(NativePtr<Opaque.SdlAnimationEncoder> handle, bool ownsHandle = true)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal AnimationEncoder(NativePtr<Opaque.SdlAnimationEncoder> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal HandleId<Opaque.SdlAnimationEncoder> TableId => _id;

        internal NativePtr<Opaque.SdlAnimationEncoder> Handle => HandleTable.Resolve(_id);

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Image.CloseAnimationEncoder" />
        /// <remarks>Finalises the output.</remarks>
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlAnimationEncoder> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.CloseAnimationEncoder(handle).LogIfFalse();
            }
        }

        public bool Equals(AnimationEncoder other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is AnimationEncoder other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(AnimationEncoder left, AnimationEncoder right) {
            return left.Equals(right);
        }

        public static bool operator !=(AnimationEncoder left, AnimationEncoder right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(AnimationEncoder)}({_id})";
        }
    }
}

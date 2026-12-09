// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.Image {
    public readonly partial struct Animation : INativeHandle, IHandleOwner, IEquatable<Animation> {
        private readonly HandleId<AnimationData> _id;

        internal Animation(NativePtr<AnimationData> handle, bool ownsHandle = true)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal Animation(NativePtr<AnimationData> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal HandleId<AnimationData> Id => _id;

        internal OwnerId AsOwner => _id.AsOwner;

        OwnerId IHandleOwner.AsOwner => _id.AsOwner;

        internal NativePtr<AnimationData> Handle => HandleTable.Resolve(_id);

        internal ref AnimationData Ref => ref Handle.AsRef();

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Image.FreeAnimation" />
        /// <remarks>Also frees all frames of this animation.</remarks>
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<AnimationData> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.FreeAnimation(handle.Ptr);
            }
        }

        public bool Equals(Animation other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is Animation other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(Animation left, Animation right) {
            return left.Equals(right);
        }

        public static bool operator !=(Animation left, Animation right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(Animation)}({_id})";
        }
    }
}

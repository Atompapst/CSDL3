// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.Input {
    public readonly partial struct HapticDevice : INativeHandle, IEquatable<HapticDevice> {
        private readonly HandleId<Opaque.SdlHaptic> _id;

        internal HapticDevice(NativePtr<Opaque.SdlHaptic> handle, bool ownsHandle = false)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal HapticDevice(NativePtr<Opaque.SdlHaptic> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal NativePtr<Opaque.SdlHaptic> Handle => HandleTable.Resolve(_id);

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Haptic.CloseHaptic" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlHaptic> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.CloseHaptic(handle);
            }
        }

        public bool Equals(HapticDevice other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is HapticDevice other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(HapticDevice left, HapticDevice right) {
            return left.Equals(right);
        }

        public static bool operator !=(HapticDevice left, HapticDevice right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"HapticDevice({_id})";
        }
    }
}

// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using CSDL.Extensions;

namespace CSDL.Input {
    public readonly partial struct HidDevice : INativeHandle, IEquatable<HidDevice> {
        private readonly HandleId<Opaque.SdlHidDevice> _id;

        internal HidDevice(NativePtr<Opaque.SdlHidDevice> handle, bool ownsHandle = false)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal HidDevice(NativePtr<Opaque.SdlHidDevice> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal NativePtr<Opaque.SdlHidDevice> Handle => HandleTable.Resolve(_id);

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Hidapi.hid_close" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlHidDevice> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.hid_close(handle).LogIfInvalid(-1);
            }
        }

        public bool Equals(HidDevice other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is HidDevice other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(HidDevice left, HidDevice right) {
            return left.Equals(right);
        }

        public static bool operator !=(HidDevice left, HidDevice right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"HidDevice({_id})";
        }
    }
}

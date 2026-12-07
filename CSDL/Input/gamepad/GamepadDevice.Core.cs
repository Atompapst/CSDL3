// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.Input {
    public readonly partial struct GamepadDevice : INativeHandle, IEquatable<GamepadDevice> {
        private readonly HandleId<Opaque.SdlGamepad> _id;

        internal GamepadDevice(NativePtr<Opaque.SdlGamepad> handle, bool ownsHandle = false)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal GamepadDevice(NativePtr<Opaque.SdlGamepad> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal NativePtr<Opaque.SdlGamepad> Handle => HandleTable.Resolve(_id);

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Gamepad.CloseGamepad" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlGamepad> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.CloseGamepad(handle);
            }
        }

        public bool Equals(GamepadDevice other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is GamepadDevice other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(GamepadDevice left, GamepadDevice right) {
            return left.Equals(right);
        }

        public static bool operator !=(GamepadDevice left, GamepadDevice right) {
            return !left.Equals(right);
        }
    }
}

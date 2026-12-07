// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.Input {
    public readonly partial struct JoystickDevice : INativeHandle, IEquatable<JoystickDevice> {
        private readonly HandleId<Opaque.SdlJoystick> _id;

        internal JoystickDevice(NativePtr<Opaque.SdlJoystick> handle, bool ownsHandle = false)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal JoystickDevice(NativePtr<Opaque.SdlJoystick> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal NativePtr<Opaque.SdlJoystick> Handle => HandleTable.Resolve(_id);

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Joystick.CloseJoystick" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlJoystick> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.CloseJoystick(handle);
            }
        }

        public bool Equals(JoystickDevice other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is JoystickDevice other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(JoystickDevice left, JoystickDevice right) {
            return left.Equals(right);
        }

        public static bool operator !=(JoystickDevice left, JoystickDevice right) {
            return !left.Equals(right);
        }
    }
}

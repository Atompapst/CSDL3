// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.Input {
    public readonly partial struct JoystickDevice : INativeHandle, IEquatable<JoystickDevice> {
        private readonly HandleId<Opaque.SdlJoystick> _id;

        internal JoystickDevice(NativePtr<Opaque.SdlJoystick> handle, bool ownsHandle = false)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        /// <remarks>
        ///     SDL refcounts this resource per open and hands back the same pointer for every open
        ///     of the same device. <see cref="HandleKind.Owned" /> therefore registers one counted
        ///     reference (see <see cref="HandleTable.AcquireCounted{T}" />) - <paramref name="owner" />
        ///     does not apply to it. <see cref="HandleKind.Borrowed" /> is always a view, so disposing
        ///     it can never close a reference an open holds.
        /// </remarks>
        internal JoystickDevice(NativePtr<Opaque.SdlJoystick> handle, HandleKind kind, OwnerId owner = default) {
            _id = kind == HandleKind.Owned
                ? HandleTable.AcquireCounted(handle)
                : HandleTable.AcquireView(handle, owner);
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
            // One reference, one close: SDL frees the device once every open is closed again.
            if (!HandleTable.ReleaseShared(_id, out NativePtr<Opaque.SdlJoystick> handle)) return;
            if (!handle.IsNull) {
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

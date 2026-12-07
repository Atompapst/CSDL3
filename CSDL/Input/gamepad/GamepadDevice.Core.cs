// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.Input {
    public readonly partial struct GamepadDevice : INativeHandle, IEquatable<GamepadDevice> {
        private readonly HandleId<Opaque.SdlGamepad> _id;

        internal GamepadDevice(NativePtr<Opaque.SdlGamepad> handle, bool ownsHandle = false)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        /// <remarks>
        ///     SDL refcounts this resource per open and hands back the same pointer for every open
        ///     of the same device. <see cref="HandleKind.Owned" /> therefore registers one counted
        ///     reference (see <see cref="HandleTable.AcquireCounted{T}" />) - <paramref name="owner" />
        ///     does not apply to it. <see cref="HandleKind.Borrowed" /> is always a view, so disposing
        ///     it can never close a reference an open holds.
        /// </remarks>
        internal GamepadDevice(NativePtr<Opaque.SdlGamepad> handle, HandleKind kind, OwnerId owner = default) {
            _id = kind == HandleKind.Owned
                ? HandleTable.AcquireCounted(handle)
                : HandleTable.AcquireView(handle, owner);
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
            // One reference, one close: SDL frees the device once every open is closed again.
            if (!HandleTable.ReleaseShared(_id, out NativePtr<Opaque.SdlGamepad> handle)) return;
            if (!handle.IsNull) {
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

// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL {
    public readonly partial struct Tray : INativeHandle, IHandleOwner, IEquatable<Tray> {
        private readonly HandleId<Opaque.SdlTray> _id;

        internal Tray(NativePtr<Opaque.SdlTray> handle, bool ownsHandle = false)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal Tray(NativePtr<Opaque.SdlTray> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal HandleId<Opaque.SdlTray> TableId => _id;

        internal OwnerId AsOwner => _id.AsOwner;

        OwnerId IHandleOwner.AsOwner => _id.AsOwner;

        internal NativePtr<Opaque.SdlTray> Handle => HandleTable.Resolve(_id);

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Tray.DestroyTray" />
        /// <remarks>Also removes the menu and every entry.</remarks>
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlTray> handle, out bool ownsHandle)) return;
            if (!ownsHandle || handle.IsNull) return;

            try {
                // SDL frees the whole menu tree with the tray; the entries' callbacks would stay pinned.
                TrayMenu.ReleaseEntryCallbacks(SDL.GetTrayMenu(handle));
            } finally {
                try {
                    SDL.DestroyTray(handle);
                } finally {
                    ReleaseClickCallbacks(handle.Ptr);
                }
            }
        }

        public bool Equals(Tray other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is Tray other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(Tray left, Tray right) {
            return left.Equals(right);
        }

        public static bool operator !=(Tray left, Tray right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(Tray)}({_id})";
        }
    }
}

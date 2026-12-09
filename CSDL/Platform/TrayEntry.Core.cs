// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL {
    public readonly partial struct TrayEntry : INativeHandle, IEquatable<TrayEntry> {
        private readonly HandleId<Opaque.SdlTrayEntry> _id;

        internal TrayEntry(NativePtr<Opaque.SdlTrayEntry> handle, bool ownsHandle = false)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal TrayEntry(NativePtr<Opaque.SdlTrayEntry> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal HandleId<Opaque.SdlTrayEntry> TableId => _id;

        /// <summary>Owner of this entry's submenu and of the entries in it.</summary>
        internal OwnerId AsOwner => _id.AsOwner;

        internal NativePtr<Opaque.SdlTrayEntry> Handle => HandleTable.Resolve(_id);

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Tray.RemoveTrayEntry" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlTrayEntry> handle, out bool ownsHandle)) return;
            if (!ownsHandle || handle.IsNull) return;

            try {
                // SDL frees the submenu with the entry; its entries' callbacks would stay pinned.
                TrayMenu.ReleaseEntryCallbacks(SDL.GetTraySubmenu(handle));
            } finally {
                CallbackRegistry.Unregister<TrayCallback, SDL_TrayCallbackNative>(CallbackIdFor(handle.Ptr));
                SDL.RemoveTrayEntry(handle);
            }
        }

        public bool Equals(TrayEntry other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is TrayEntry other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(TrayEntry left, TrayEntry right) {
            return left.Equals(right);
        }

        public static bool operator !=(TrayEntry left, TrayEntry right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(TrayEntry)}({_id})";
        }
    }
}

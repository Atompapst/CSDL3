// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.Video {
    public readonly partial struct Window : INativeHandle, IHandleOwner, IEquatable<Window> {
        private readonly HandleId<CSDL.Opaque.SdlWindow> _id;

        internal Window(NativePtr<CSDL.Opaque.SdlWindow> window, bool ownsHandle = false)
            : this(window, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal Window(NativePtr<CSDL.Opaque.SdlWindow> window, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(window, kind, owner);
        }

        internal OwnerId AsOwner => _id.AsOwner;

        OwnerId IHandleOwner.AsOwner => _id.AsOwner;

        internal NativePtr<CSDL.Opaque.SdlWindow> Handle => HandleTable.Resolve(_id);

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Video.DestroyWindow" />
        /// <remarks>Its renderers, textures, surfaces and popups become invalid.</remarks>
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<CSDL.Opaque.SdlWindow> handle, out bool ownsHandle)) return;
            if (!ownsHandle || handle.IsNull) return;

            ClearDescendantHitTests(handle.Ptr);
            ClearHitTest(handle.Ptr);
            SDL.DestroyWindow(handle);
        }

        public bool Equals(Window other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is Window other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(Window left, Window right) {
            return left.Equals(right);
        }

        public static bool operator !=(Window left, Window right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(Window)}({_id})";
        }
    }
}

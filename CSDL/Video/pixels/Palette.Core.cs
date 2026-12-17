// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.Video {
    public readonly partial struct Palette : INativeHandle, IEquatable<Palette> {
        private readonly HandleId<PaletteData> _id;

        internal Palette(NativePtr<PaletteData> ptr, bool ownsHandle = false, OwnerId owner = default) {
            _id = HandleTable.Acquire(ptr, ownsHandle, owner);
        }

        internal HandleId<PaletteData> Id => _id;

        internal NativePtr<PaletteData> Handle => HandleTable.Resolve(_id);

        internal ref PaletteData Ref => ref Handle.AsRef();

        internal static NativePtr<PaletteData> HandleOrZero(Palette palette) {
            return palette.IsDefault ? NativePtr<PaletteData>.Zero : palette.Handle;
        }

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Pixels.DestroyPalette" />
        /// <remarks>Does nothing for a palette owned by a surface or texture.</remarks>
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<PaletteData> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.DestroyPalette(handle);
            }
        }

        public bool Equals(Palette other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is Palette other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(Palette left, Palette right) {
            return left.Equals(right);
        }

        public static bool operator !=(Palette left, Palette right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(Palette)}({_id})";
        }
    }
}

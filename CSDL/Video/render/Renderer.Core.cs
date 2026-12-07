// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.Video {
    public readonly partial struct Renderer : INativeHandle, IHandleOwner, IEquatable<Renderer> {
        private readonly HandleId<CSDL.Opaque.SdlRenderer> _id;

        internal Renderer(NativePtr<CSDL.Opaque.SdlRenderer> renderer, bool ownsHandle = false)
            : this(renderer, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal Renderer(NativePtr<CSDL.Opaque.SdlRenderer> renderer, HandleKind kind, OwnerId owner = default,
            bool outlivesWindow = false) {
            _id = HandleTable.Acquire(renderer, kind, owner, outlivesWindow);
        }

        internal HandleId<CSDL.Opaque.SdlRenderer> Id => _id;

        internal OwnerId AsOwner => _id.AsOwner;

        OwnerId IHandleOwner.AsOwner => _id.AsOwner;

        internal NativePtr<CSDL.Opaque.SdlRenderer> Handle => HandleTable.Resolve(_id);

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.DestroyRenderer" />
        /// <remarks><b>Has to be disposed even after its <see cref="Window" /> was destroyed</b>, otherwise it leaks until <c>SDL_Quit</c>.</remarks>
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<CSDL.Opaque.SdlRenderer> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.DestroyRenderer(handle);
            }
        }

        public bool Equals(Renderer other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is Renderer other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(Renderer left, Renderer right) {
            return left.Equals(right);
        }

        public static bool operator !=(Renderer left, Renderer right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(Renderer)}({_id})";
        }
    }
}

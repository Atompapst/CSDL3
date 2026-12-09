// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.Video {
    public readonly partial struct GPURenderState : INativeHandle, IEquatable<GPURenderState> {
        private readonly HandleId<CSDL.Opaque.SdlGPURenderState> _id;

        internal GPURenderState(NativePtr<CSDL.Opaque.SdlGPURenderState> handle, bool ownsHandle = false)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal GPURenderState(NativePtr<CSDL.Opaque.SdlGPURenderState> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal HandleId<CSDL.Opaque.SdlGPURenderState> TableId => _id;

        internal NativePtr<CSDL.Opaque.SdlGPURenderState> Handle => HandleTable.Resolve(_id);

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.DestroyGPURenderState" />
        /// <remarks>Dispose before the <see cref="Renderer" />. Afterwards this does nothing and the state leaks.</remarks>
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<CSDL.Opaque.SdlGPURenderState> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.DestroyGPURenderState(handle);
            }
        }

        public bool Equals(GPURenderState other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is GPURenderState other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(GPURenderState left, GPURenderState right) {
            return left.Equals(right);
        }

        public static bool operator !=(GPURenderState left, GPURenderState right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(GPURenderState)}({_id})";
        }
    }
}

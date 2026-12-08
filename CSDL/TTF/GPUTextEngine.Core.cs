// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.TTF {
    public readonly partial struct GPUTextEngine : INativeHandle, IEquatable<GPUTextEngine> {
        private readonly HandleId<Opaque.SdlTextEngine> _id;

        internal GPUTextEngine(NativePtr<Opaque.SdlTextEngine> handle, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, HandleKind.Owned, owner);
        }

        internal HandleId<Opaque.SdlTextEngine> Id => _id;

        internal OwnerId AsOwner => _id.AsOwner;

        internal NativePtr<Opaque.SdlTextEngine> Handle => HandleTable.Resolve(_id);

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        public static implicit operator TextEngine(GPUTextEngine engine) {
            return new TextEngine(engine._id);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.DestroyGPUTextEngine" />
        /// <remarks>Every <see cref="TextObject" /> using this engine becomes invalid.</remarks>
        public void Dispose() {
            TextEngine.DestroyTextsOf(_id);
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlTextEngine> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.DestroyGPUTextEngine(handle);
            }
        }

        public bool Equals(GPUTextEngine other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is GPUTextEngine other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(GPUTextEngine left, GPUTextEngine right) {
            return left.Equals(right);
        }

        public static bool operator !=(GPUTextEngine left, GPUTextEngine right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(GPUTextEngine)}({_id})";
        }
    }
}

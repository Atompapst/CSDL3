// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL {
    public readonly partial struct Process : INativeHandle, IHandleOwner, IEquatable<Process> {
        private readonly HandleId<Opaque.SdlProcess> _id;

        internal Process(NativePtr<Opaque.SdlProcess> handle, bool ownsHandle = false)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal Process(NativePtr<Opaque.SdlProcess> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal HandleId<Opaque.SdlProcess> TableId => _id;

        internal OwnerId AsOwner => _id.AsOwner;

        OwnerId IHandleOwner.AsOwner => _id.AsOwner;

        internal NativePtr<Opaque.SdlProcess> Handle => HandleTable.Resolve(_id);

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Process.DestroyProcess" />
        /// <remarks>Does not stop the process. Its piped streams become invalid.</remarks>
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlProcess> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.DestroyProcess(handle);
            }
        }

        public bool Equals(Process other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is Process other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(Process left, Process right) {
            return left.Equals(right);
        }

        public static bool operator !=(Process left, Process right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(Process)}({_id})";
        }
    }
}

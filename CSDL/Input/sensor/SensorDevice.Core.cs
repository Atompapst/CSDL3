// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.Input {
    public readonly partial struct SensorDevice : INativeHandle, IEquatable<SensorDevice> {
        private readonly HandleId<Opaque.SdlSensor> _id;

        internal SensorDevice(NativePtr<Opaque.SdlSensor> handle, bool ownsHandle = false)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal SensorDevice(NativePtr<Opaque.SdlSensor> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal NativePtr<Opaque.SdlSensor> Handle => HandleTable.Resolve(_id);

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Sensor.CloseSensor" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlSensor> handle, out bool ownsHandle)) return;
            if (ownsHandle && !handle.IsNull) {
                SDL.CloseSensor(handle);
            }
        }

        public bool Equals(SensorDevice other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is SensorDevice other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(SensorDevice left, SensorDevice right) {
            return left.Equals(right);
        }

        public static bool operator !=(SensorDevice left, SensorDevice right) {
            return !left.Equals(right);
        }
    }
}

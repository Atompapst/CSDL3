// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using CSDL.Extensions;
namespace CSDL.Input {
    public readonly partial struct SensorDevice {
        private static void EnsureSubsystem() {
            Init.InitSubSystem(InitFlags.Sensor);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Sensor.GetSensorID"/>
        public uint Id => SDL.GetSensorID(Handle);

        public string Name => GetName();

        /// <inheritdoc cref="CSDL.Internal.Docs.Sensor.GetSensorType"/>
        public SensorType Type => SDL.GetSensorType(Handle);

        /// <inheritdoc cref="CSDL.Internal.Docs.Sensor.GetSensorNonPortableType"/>
        public int NonPortableType => SDL.GetSensorNonPortableType(Handle);

        /// <inheritdoc cref="CSDL.Internal.Docs.Sensor.GetSensorProperties"/>
        public uint Properties => SDL.GetSensorProperties(Handle);

        /// <inheritdoc cref="CSDL.Internal.Docs.Sensor.OpenSensor"/>
        public SensorDevice(SensorID instanceID) : this(Open(instanceID), HandleKind.Owned) { }

        private static NativePtr<Opaque.SdlSensor> Open(SensorID instanceID) {
            EnsureSubsystem();
            return SDL.OpenSensor(instanceID).ThrowIfInvalid();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Sensor.GetSensorFromID"/>
        /// <remarks>
        /// The sensor is still owned by whoever opened it, so disposing the returned wrapper does
        /// not close it.
        /// </remarks>
        public static SensorDevice FromID(SensorID instanceID) {
            EnsureSubsystem();
            return new SensorDevice(SDL.GetSensorFromID(instanceID), HandleKind.Borrowed);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Sensor.GetSensorData"/>
        public bool GetData(float[] buffer) {
            if (buffer == null || buffer.Length == 0) return false;
            return SDL.GetSensorData(Handle, buffer, buffer.Length).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Sensor.GetSensorName"/>
        private string GetName() {
            return SDL.GetSensorName(Handle).ToUtf8StringOrLog() ?? "Unknown Sensor";
        }


        public override string ToString() {
            return $"{Name} (ID: {Id}, Type: {Type})";
        }
    }
}

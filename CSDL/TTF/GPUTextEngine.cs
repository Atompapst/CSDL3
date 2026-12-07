// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using CSDL.Extensions;
using CSDL.GPU;

namespace CSDL.TTF {
    /// <summary>
    /// A text engine that lays out <see cref="TextObject"/> instances for drawing with the SDL GPU
    /// API.
    /// </summary>
    public readonly partial struct GPUTextEngine {
        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.CreateGPUTextEngine"/>
        public GPUTextEngine(GPUDevice device)
            : this(Create(device), device.AsOwner) { }

        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.CreateGPUTextEngineWithProperties"/>
        /// <remarks>
        /// The device is named inside <paramref name="properties"/> and read back out of it here, so
        /// this engine is owned by it exactly as the constructor taking a <see cref="GPUDevice"/> is.
        /// </remarks>
        public GPUTextEngine(GPUTextEngineCreateProperties properties)
            : this(SDL.CreateGPUTextEngineWithProperties(properties.Handle).ThrowIfInvalid(),
                   OwnerOf(properties)) { }

        private static NativePtr<Opaque.SdlTextEngine> Create(GPUDevice device) {
            device.ThrowIfInvalid(nameof(device));
            return SDL.CreateGPUTextEngine(device.Handle).ThrowIfInvalid();
        }

        /// <summary>The device named in the property set, as something to be owned by.</summary>
        /// <remarks>
        /// The pointer is already interned - the caller had to have a <see cref="GPUDevice"/> to put it
        /// there - so this borrows a view of that slot rather than registering a second identity.
        /// </remarks>
        private static OwnerId OwnerOf(GPUTextEngineCreateProperties properties) {
            nint device = properties.Device.Get();
            if (device == 0) return OwnerId.None;

            return new GPUDevice(new NativePtr<Opaque.SdlGPUDevice>(device), HandleKind.Borrowed).AsOwner;
        }

        /// <summary>
        /// Gets or sets the winding order of the vertices returned by <c>TTF_GetGPUTextDrawData</c>.
        /// </summary>
        /// <inheritdoc cref="CSDL.Internal.Docs.TTF.GetGPUTextEngineWinding"/>
        public GPUTextEngineWinding Winding {
            get => SDL.GetGPUTextEngineWinding(Handle);
            set => SDL.SetGPUTextEngineWinding(Handle, value);
        }
    }
}

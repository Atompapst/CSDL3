// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using CSDL.Extensions;

namespace CSDL.GPU {
    public readonly partial struct GPUTransferBuffer {
        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.CreateGPUTransferBuffer"/>
        public GPUTransferBuffer(GPUDevice gpuDevice, GPUTransferBufferCreateInfo createInfo)
            : this(SDL.CreateGPUTransferBuffer(gpuDevice.Handle, in createInfo).ThrowIfInvalid(),
                   createInfo.Size, HandleKind.Owned, gpuDevice.AsOwner) { }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.MapGPUTransferBuffer"/>
        /// <remarks>
        ///     There is no "already mapped" check any more, and there cannot be a useful one: the flag
        ///     that used to carry it was a field, so on a value type it would have been per copy of the
        ///     handle rather than per buffer - reporting "already mapped" through one copy and "not
        ///     mapped" through another for the same buffer. SDL does not need it either: unmapping is a
        ///     no-op on the backends that map persistently (Vulkan) and harmless on the rest. Prefer
        ///     <see cref="MapScope"/>, which makes the pairing structural instead of checked.
        /// </remarks>
        public IntPtr Map(bool cycle = false) {
            NativePtr<Opaque.SdlGPUTransferBuffer> handle = Resolve(out NativePtr<Opaque.SdlGPUDevice> device);
            return SDL.MapGPUTransferBuffer(device, handle, cycle).ThrowIfInvalid();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.UnmapGPUTransferBuffer"/>
        public void Unmap() {
            NativePtr<Opaque.SdlGPUTransferBuffer> handle = Resolve(out NativePtr<Opaque.SdlGPUDevice> device);
            SDL.UnmapGPUTransferBuffer(device, handle);
        }

        /// <summary>
        ///     Maps this transfer buffer and returns a scope that unmaps it on <c>Dispose</c>.
        ///     Usage: <c>using var mapping = buffer.MapScope();</c>, then write through
        ///     <see cref="GPUTransferBufferMapping.Pointer"/>.
        /// </summary>
        /// <param name="cycle">See <see cref="CSDL.Internal.Docs.GPU.MapGPUTransferBuffer"/>.</param>
        public GPUTransferBufferMapping MapScope(bool cycle = false) {
            return new GPUTransferBufferMapping(this, Map(cycle));
        }

        /// <summary>
        /// Maps this transfer buffer and returns its contents as a writable <see cref="Span{T}"/>,
        /// without copying. The span is only valid until <see cref="Unmap"/> is called.
        /// </summary>
        /// <typeparam name="T">An unmanaged element type.</typeparam>
        /// <param name="cycle">See <see cref="CSDL.Internal.Docs.GPU.MapGPUTransferBuffer"/>.</param>
        public unsafe Span<T> MapAsSpan<T>(bool cycle = false) where T : unmanaged {
            IntPtr ptr = Map(cycle);
            return new Span<T>((void*)ptr, (int)(SizeInBytes / (uint)sizeof(T)));
        }

        /// <summary>
        /// Copies <paramref name="data"/> into this transfer buffer, handling the map/unmap
        /// bookkeeping. This is the Span-based equivalent of calling <see cref="Map"/>,
        /// writing through the returned pointer, and calling <see cref="Unmap"/>.
        /// </summary>
        /// <typeparam name="T">An unmanaged element type.</typeparam>
        /// <param name="data">The source data to copy in.</param>
        /// <param name="offsetBytes">The byte offset into the transfer buffer to start writing at.</param>
        /// <param name="cycle">See <see cref="CSDL.Internal.Docs.GPU.MapGPUTransferBuffer"/>.</param>
        public unsafe void SetData<T>(ReadOnlySpan<T> data, uint offsetBytes = 0, bool cycle = false) where T : unmanaged {
            long dataBytes = (long)data.Length * sizeof(T);
            if (offsetBytes + dataBytes > SizeInBytes) {
                throw new ArgumentOutOfRangeException(nameof(data), "Data does not fit in the transfer buffer at the given offset.");
            }

            using GPUTransferBufferMapping mapping = MapScope(cycle);
            Span<T> destination = new Span<T>((void*)(mapping.Pointer + offsetBytes), data.Length);
            data.CopyTo(destination);
        }

        /// <summary>
        /// Copies out of this transfer buffer into <paramref name="destination"/>, handling the
        /// map/unmap bookkeeping. Typically used after a GPU-to-transfer-buffer download.
        /// </summary>
        /// <typeparam name="T">An unmanaged element type.</typeparam>
        /// <param name="destination">The managed buffer to copy the data into.</param>
        /// <param name="offsetBytes">The byte offset into the transfer buffer to start reading from.</param>
        public unsafe void GetData<T>(Span<T> destination, uint offsetBytes = 0) where T : unmanaged {
            long dataBytes = (long)destination.Length * sizeof(T);
            if (offsetBytes + dataBytes > SizeInBytes) {
                throw new ArgumentOutOfRangeException(nameof(destination), "Requested range exceeds the transfer buffer's size.");
            }

            using GPUTransferBufferMapping mapping = MapScope();
            Span<T> source = new Span<T>((void*)(mapping.Pointer + offsetBytes), destination.Length);
            source.CopyTo(destination);
        }
    }

    /// <summary>
    ///     A mapped <see cref="GPUTransferBuffer"/>: unmaps on <c>Dispose</c>.
    /// </summary>
    /// <remarks>
    ///     Takes over from the <c>_isMapped</c> field the buffer used to carry. A field cannot express
    ///     "this buffer is mapped" once the buffer is a value - every copy would have its own answer -
    ///     but a scope can, because the scope is the mapping rather than a claim about one.
    /// </remarks>
    public readonly struct GPUTransferBufferMapping : IDisposable {
        private readonly GPUTransferBuffer _buffer;

        internal GPUTransferBufferMapping(GPUTransferBuffer buffer, IntPtr pointer) {
            _buffer = buffer;
            Pointer = pointer;
        }

        /// <summary>The mapped memory. Only valid until this scope is disposed.</summary>
        public IntPtr Pointer { get; }

        /// <summary>Whether this scope actually holds a mapping.</summary>
        public bool IsValid => Pointer != IntPtr.Zero && _buffer.IsValid;

        /// <inheritdoc cref="CSDL.Internal.Docs.GPU.UnmapGPUTransferBuffer"/>
        /// <remarks>
        ///     A no-op for a default scope, and for one whose buffer or device has since been
        ///     destroyed - there is nothing left to unmap against, and asking is cheaper than finding
        ///     out the hard way.
        /// </remarks>
        public void Dispose() {
            if (!_buffer.IsValid) return;
            _buffer.Unmap();
        }
    }
}

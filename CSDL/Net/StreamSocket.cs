// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using CSDL.Extensions;

namespace CSDL.Net {
    /// <summary>
    /// A reliable, ordered, bidirectional byte stream connected to a single remote peer -
    /// either an outgoing connection created with <see cref="StreamSocket(Address,ushort,PropertiesID)"/>,
    /// or an incoming one accepted via <see cref="Server.TryAcceptClient"/>.
    /// </summary>
    public readonly partial struct StreamSocket {
        /// <summary>
        /// Begins connecting to <paramref name="address"/> as a client. Connecting is
        /// asynchronous; check <see cref="ConnectionStatus"/>, or call
        /// <see cref="WaitUntilConnected"/> to block until it completes.
        /// </summary>
        /// <inheritdoc cref="CSDL.Internal.Docs.Net.CreateClient"/>
        public StreamSocket(Address address, ushort port, PropertiesID props = default)
            : this(Connect(address, port, props), HandleKind.Owned) { }

        private static NativePtr<Opaque.SdlStreamSocket> Connect(Address address, ushort port, PropertiesID props) {
            Net.EnsureInitialized();
            address.ThrowIfInvalid(nameof(address));
            return SDL.CreateClient(address.Handle, port, props).ThrowIfInvalid();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Net.GetConnectionStatus"/>
        public Status ConnectionStatus => SDL.GetConnectionStatus(Handle);

        /// <inheritdoc cref="CSDL.Internal.Docs.Net.GetStreamSocketAddress"/>
        /// <remarks>
        ///     SDL_net refs the address on the way out, so this is a reference of the caller's own -
        ///     dispose it, or let it ride: the address survives until its last reference goes.
        /// </remarks>
        public Address RemoteAddress => new Address(SDL.GetStreamSocketAddress(Handle).LogIfInvalid());

        /// <inheritdoc cref="CSDL.Internal.Docs.Net.GetStreamSocketPendingWrites"/>
        public int PendingWrites => SDL.GetStreamSocketPendingWrites(Handle).LogIfInvalid(-1);

        /// <inheritdoc cref="CSDL.Internal.Docs.Net.WaitUntilConnected"/>
        public bool WaitUntilConnected(int timeoutMs = -1) {
            Status status = SDL.WaitUntilConnected(Handle, timeoutMs);
            if (status == Status.Failure) {
                Error.LogError(nameof(WaitUntilConnected));
            }
            return status == Status.Success;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Net.WaitUntilStreamSocketDrained"/>
        public int WaitUntilDrained(int timeoutMs = -1) {
            return SDL.WaitUntilStreamSocketDrained(Handle, timeoutMs).LogIfInvalid(-1);
        }

        /// <summary>
        /// Reads bytes that have arrived from the remote peer into <paramref name="buffer"/>,
        /// without blocking.
        /// </summary>
        /// <inheritdoc cref="CSDL.Internal.Docs.Net.ReadFromStreamSocket"/>
        public int Read(NativePtr<byte> buffer, int length) {
            if (buffer.IsNull) return 0;
            return SDL.ReadFromStreamSocket(Handle, buffer, length).LogIfInvalid(-1);
        }

        /// <summary>
        /// Queues <paramref name="data"/> for sending to the remote peer, without blocking.
        /// </summary>
        /// <inheritdoc cref="CSDL.Internal.Docs.Net.WriteToStreamSocket"/>
        public unsafe bool Write(ReadOnlySpan<byte> data) {
            if (data.IsEmpty) return true;
            fixed (byte* ptr = data) {
                return SDL.WriteToStreamSocket(Handle, (IntPtr)ptr, data.Length).LogIfFalse();
            }
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Net.SimulateStreamPacketLoss"/>
        public void SimulatePacketLoss(int percentLoss) {
            SDL.SimulateStreamPacketLoss(Handle, percentLoss);
        }

    }
}

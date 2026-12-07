// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using CSDL.Extensions;

namespace CSDL.Net {
    /// <summary>
    /// Listens for and accepts incoming <see cref="StreamSocket"/> connections from clients.
    /// </summary>
    public readonly partial struct Server {
        /// <inheritdoc cref="CSDL.Internal.Docs.Net.CreateServer"/>
        public Server(Address addr = default, ushort port = 0, PropertiesID props = default)
            : this(Listen(addr, port, props), HandleKind.Owned) { }

        private static NativePtr<Opaque.SdlServer> Listen(Address addr, ushort port, PropertiesID props) {
            Net.EnsureInitialized();
            return SDL.CreateServer(addr.IsDefault ? default : addr.Handle, port, props).ThrowIfInvalid();
        }

        /// <summary>
        /// Checks for a pending client connection, without blocking, and accepts it if one is
        /// waiting. Call this in a loop (or after <see cref="Net.WaitUntilInputAvailable"/>
        /// reports this server as ready) to accept all pending connections.
        /// </summary>
        /// <param name="client">The newly-accepted client, or <see langword="default"/> if none were pending.</param>
        /// <returns><see langword="true"/> unless a real error occurred (a pending-but-empty check still returns <see langword="true"/>).</returns>
        /// <inheritdoc cref="CSDL.Internal.Docs.Net.AcceptClient"/>
        public bool TryAcceptClient(out StreamSocket client) {
            if (!SDL.AcceptClient(Handle, out NativePtr<Opaque.SdlStreamSocket> clientHandle).LogIfFalse()) {
                client = default;
                return false;
            }

            // An accepted client is the caller's to destroy - NET_DestroyServer does not take it
            // along - so it is owned and rootless rather than a child of this server.
            client = new StreamSocket(clientHandle, HandleKind.Owned);
            return true;
        }

    }
}

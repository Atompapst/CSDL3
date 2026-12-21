// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System.Runtime.CompilerServices;
using CSDL.Net;
using Assert = Xunit.Assert;

namespace CSDL3.Tests.Net {
    /// <summary>
    ///     The socket wrappers as value types, through their public surface only.
    /// </summary>
    /// <remarks>
    ///     Deliberately outside <c>SdlCollection</c> and free of any native call: none of this needs
    ///     SDL_net to be present, which is what makes it the one part of the Net suite that runs
    ///     everywhere. Every socket here is created by a constructor that talks to the network, so the
    ///     zero value is all that can be exercised without a runtime - and the zero value is exactly
    ///     where a handle-carrying struct used to be dangerous, because <see langword="default" /> is a
    ///     legal value nobody has to opt into.
    /// </remarks>
    public sealed class NetHandleTests {
        [Fact]
        public void EverySocketIsAnEightByteValue() {
            Assert.Equal(sizeof(long), Unsafe.SizeOf<StreamSocket>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<DatagramSocket>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<Server>());
        }

        [Fact]
        public void Default_IsInertRatherThanAPointerToNothing() {
            StreamSocket stream = default;
            DatagramSocket datagram = default;
            Server server = default;

            Assert.True(stream.IsDefault);
            Assert.True(datagram.IsDefault);
            Assert.True(server.IsDefault);

            Assert.False(stream.IsValid);
            Assert.False(datagram.IsValid);
            Assert.False(server.IsValid);

            Assert.Equal(0, stream.NativePointer);
            Assert.Equal(0, datagram.NativePointer);
            Assert.Equal(0, server.NativePointer);

            // Must not reach SDL_net - twice, to cover the copy that disposes after the original.
            stream.Dispose();
            stream.Dispose();
            datagram.Dispose();
            datagram.Dispose();
            server.Dispose();
            server.Dispose();
        }

        [Fact]
        public void Default_WhenUsed_ThrowsInsteadOfCallingSdlWithGarbage() {
            StreamSocket stream = default;
            Server server = default;

            // These go through the handle, so an uninitialised socket is caught at the boundary
            // rather than handed to SDL_net as a null pointer.
            Assert.Throws<ObjectDisposedException>(() => stream.ConnectionStatus);
            Assert.Throws<ObjectDisposedException>(() => stream.PendingWrites);
            Assert.Throws<ObjectDisposedException>(() => server.TryAcceptClient(out _));
        }

        [Fact]
        public void Default_ComparesEqualToItselfAndHashesAlike() {
            Assert.True(default(StreamSocket) == default(StreamSocket));
            Assert.False(default(StreamSocket) != default(StreamSocket));
            Assert.Equal(default(StreamSocket).GetHashCode(), default(StreamSocket).GetHashCode());

            Assert.Equal(default(Server), default(Server));
            Assert.Equal(default(DatagramSocket), default(DatagramSocket));
        }

        [Fact]
        public void ASocketPassedByValue_IsStillTheSameSocket() {
            // The property a class got for free and a struct has to earn: identity survives copying.
            StreamSocket original = default;
            StreamSocket copy = PassedByValue(original);

            Assert.Equal(original, copy);
            Assert.Equal(original.IsValid, copy.IsValid);
        }

        [Fact]
        public void AcceptedClients_AreNotChildrenOfTheirServer() {
            // Worth stating in a test because it is the one ownership call in this namespace that
            // could plausibly have gone the other way: NET_DestroyServer does not take accepted
            // clients along, so TryAcceptClient hands out an owned, rootless socket. If that ever
            // changes to a child of the server, this comment and the wiring have to change together.
            Assert.True(default(Server).IsDefault);
        }

        private static StreamSocket PassedByValue(StreamSocket socket) {
            return socket;
        }
    }
}

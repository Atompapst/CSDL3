// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System.Runtime.CompilerServices;
using CSDL;
using CSDL.File;
using CSDL3.Tests.TestSupport;
using Assert = Xunit.Assert;

namespace CSDL3.Tests.Basics {
    /// <summary>
    ///     The platform handles as value types.
    /// </summary>
    /// <remarks>
    ///     A tray needs a desktop session and a system tray to appear in, so most of what can be
    ///     asserted here without one is the zero value plus the process handle, which does work
    ///     headless. The process is the interesting one anyway: it is the first owner in this
    ///     subsystem, and its piped streams now go stale with it instead of dangling.
    /// </remarks>
    [Collection(SdlCollection.Name)]
    public sealed class PlatformHandleTests {
        [Fact]
        public void EveryPlatformHandleIsAnEightByteValue() {
            Assert.Equal(sizeof(long), Unsafe.SizeOf<Process>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<SharedObject>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<Tray>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<TrayEntry>());
        }

        [Fact]
        public void TheDefaultPlatformHandlesAreInert() {
            Assert.True(default(Process).IsDefault);
            Assert.True(default(SharedObject).IsDefault);
            Assert.True(default(Tray).IsDefault);
            Assert.True(default(TrayEntry).IsDefault);

            // Notably these must not spin up the video subsystem, which the tray's old static
            // constructor did on any member access at all.
            Assert.False(default(Tray).IsValid);
            Assert.False(default(TrayEntry).IsValid);

            default(Process).Dispose();
            default(SharedObject).Dispose();
            default(Tray).Dispose();
            default(TrayEntry).Dispose();

            Assert.Throws<ObjectDisposedException>(() => default(TrayEntry).Enabled);
            Assert.Throws<ObjectDisposedException>(() => default(Process).Properties);
        }

        [Fact]
        public void LoadingAMissingLibrary_ThrowsRatherThanHandingBackAHalfBuiltHandle() {
            // SharedObject.Load used to assign the handle onto an already-constructed object, which
            // left "constructed but empty" as a reachable state. Loading is the construction now.
            Assert.Throws<SDLException>(() => new SharedObject("csdl-no-such-library-exists"));
        }

        [Fact]
        public void APipedProcess_OwnsItsStreams() {
            using Process process = new Process([HostExecutable(), "--version"], pipeStdio: true);

            IOStream output = process.Output;
            Assert.False(output.IsDefault);
            Assert.True(output.IsValid);

            process.Dispose();

            // The stream belonged to the process. Before the owner link it would have kept resolving
            // onto a stream SDL had already closed with SDL_DestroyProcess.
            Assert.False(output.IsValid);
            output.Dispose(); // borrowed: must not reach SDL_CloseIO
        }

        [Fact]
        public void AProcessHandle_RetiresForEveryCopy() {
            Process process = new Process([HostExecutable(), "--version"], pipeStdio: true);
            Process copy = process;

            Assert.Equal(process, copy);
            Assert.True(copy.IsValid);

            process.Dispose();

            Assert.False(process.IsValid);
            Assert.False(copy.IsValid);
            copy.Dispose(); // must not destroy SDL's bookkeeping a second time
        }

        [Fact]
        public void AProcessThatWasDisposed_IsNotTheSameAsOneThatNeverExisted() {
            Process process = new Process([HostExecutable(), "--version"]);
            process.Dispose();

            Assert.False(process.IsValid);
            Assert.False(process.IsDefault);
            Assert.True(default(Process).IsDefault);
            Assert.NotEqual(default, process);
        }

        /// <summary>An executable every machine running these tests has: the dotnet host itself.</summary>
        private static string HostExecutable() {
            return Environment.ProcessPath ?? "dotnet";
        }
    }
}

// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

#nullable enable

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using CSDL;
using CSDL.Extensions;
using CSDL.File;
using CSDL3.Tests.TestSupport;
using Assert = Xunit.Assert;

namespace CSDL3.Tests.Basics {
    /// <summary>
    ///     Regressions from the Core/Init review. Several of these take SDL down and bring it back
    ///     up; each one leaves <see cref="SdlFixture.RequiredSubsystems" /> initialized again.
    /// </summary>
    [Collection(SdlCollection.Name)]
    public sealed class CoreInitReviewRegressionTests {
        private const string AudioDriverHint = "SDL_AUDIO_DRIVER";
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

        private static void Reinitialize() {
            Task init = Task.Run(() => {
                if (!Init.AreAllInitialized(SdlFixture.RequiredSubsystems)) {
                    Init.Initialize(SdlFixture.RequiredSubsystems);
                }
            });
            Assert.True(init.Wait(Timeout), "re-initializing SDL hung");
        }

        [Fact]
        public void FirstInit_ThatFails_DoesNotWedgeTheNextInit() {
            Init.Quit();
            try {
                // Override: an SDL_AUDIO_DRIVER environment variable would win over a normal hint.
                Assert.True(global::CSDL.SDL.SetHintWithPriority(AudioDriverHint, "csdl-no-such-driver", HintPriority.Override));
                Assert.ThrowsAny<Exception>(() => Init.Initialize(InitFlags.Audio));
                Assert.False(Init.IsInitialized);
            }
            finally {
                global::CSDL.SDL.ResetHint(AudioDriverHint);
                Reinitialize();
            }

            Assert.True(Init.AreAllInitialized(SdlFixture.RequiredSubsystems));
        }

        [Fact]
        public void HandleFromBeforeQuit_DoesNotResolveToWhatReusesItsSlotAfterReinit() {
            // Fresh slots start at generation 1, which is where Reset used to start every slot over.
            List<IOStream> created = new List<IOStream>();
            List<IOStream> fresh = new List<IOStream>();
            for (int i = 0; i < 100_000 && fresh.Count < 8; i++) {
                IOStream stream = IOStream.FromDynamicMem();
                created.Add(stream);
                if ((stream.TableId.Value >> 32) == 1) fresh.Add(stream);
            }
            Assert.NotEmpty(fresh);

            int highestSlot = 0;
            foreach (IOStream stream in fresh) {
                highestSlot = Math.Max(highestSlot, (int)(stream.TableId.Value & HandleTable.SlotMask));
            }
            foreach (IOStream stream in created) {
                stream.Dispose();
            }

            List<IOStream> after = new List<IOStream>();
            Init.Quit();
            try {
                Reinitialize();
                for (int i = 0; i <= highestSlot; i++) {
                    after.Add(IOStream.FromDynamicMem());
                }

                foreach (IOStream stale in fresh) {
                    Assert.False(stale.IsValid, "an id from before SDL_Quit resolves again");
                    Assert.Throws<ObjectDisposedException>(() => stale.Handle);
                }
            }
            finally {
                foreach (IOStream stream in after) {
                    stream.Dispose();
                }
                Reinitialize();
            }
        }

        private sealed class QuitAtOnce : Game {
            protected override AppResult OnInit(string[] args) {
                return AppResult.Success;
            }

            protected override AppResult OnIterate() {
                return AppResult.Success;
            }
        }

        [Fact]
        public void MainCallbacks_RunTheWrapperQuitAroundSdlsOwnQuit() {
            byte[] data = new byte[16];
            GCHandle pin = GCHandle.Alloc(data, GCHandleType.Pinned);
            int onQuitCalls = 0;
            Action onQuit = () => onQuitCalls++;
            Init.OnQuit += onQuit;
            try {
                // SDL_Quit does not close streams, so this one outlives SDL - but not its handle.
                IOStream fromBefore = IOStream.FromConstMem(pin.AddrOfPinnedObject(), (UIntPtr)data.Length);

                new QuitAtOnce().Run(Array.Empty<string>());

                Assert.False(Init.IsInitialized);
                Assert.Equal(1, onQuitCalls);
                Assert.False(fromBefore.IsValid, "SDL_QuitMainCallbacks quit SDL past Init.Quit's handle reset");
            }
            finally {
                Init.OnQuit -= onQuit;
                Reinitialize();
                pin.Free();
            }

            Assert.True(Init.AreAllInitialized(SdlFixture.RequiredSubsystems));
        }

        [Fact]
        public void ThrowHelpers_ThrowEvenWhenSdlLeftNoErrorMessage() {
            global::CSDL.SDL.ClearError();
            Assert.Throws<SDLException>(() => ((CBool)false).ThrowIfFalse("operation"));

            global::CSDL.SDL.ClearError();
            Assert.Throws<SDLException>(() => default(NativePtr<byte>).ThrowIfInvalid("operation"));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(3)]
        public void NativeArgv_IsNullTerminatedLikeACArgv(int count) {
            string[] args = new string[count];
            for (int i = 0; i < count; i++) args[i] = "arg" + i;

            using NativeStringArray.Native argv = NativeStringArray.AllocateNullTerminated(args);

            Assert.Equal(count, argv.Count);
            Assert.Equal(IntPtr.Zero, Marshal.ReadIntPtr(argv.Ptr.Ptr, count * IntPtr.Size));
            Assert.Equal(args, NativeStringArray.ToArray(argv.Ptr.Ptr));
        }
    }
}

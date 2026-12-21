// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using CSDL;
using CSDL.GPU;
using CSDL.Input;
using CSDL.Properties;
using CSDL.Threads;
using CSDL.Video;
using CSDL3.Tests.TestSupport;
using Assert = Xunit.Assert;
using SdlDateTime = CSDL.DateTime;

namespace CSDL3.Tests {
    /// <summary>
    ///     Regressions for bugs found by reviewing the wrapper against the SDL sources. Each test
    ///     names the SDL behaviour it depends on.
    /// </summary>
    [Collection(SdlCollection.Name)]
    public sealed class ReviewRegressionTests : VideoSubsystemScope {
        [Fact]
        public void SetScancodeName_NameOutlivesTheCall() {
            // SDL_keymap.c SDL_SetScancodeName stores the pointer instead of copying the string.
            string name = "CSDL-Regression-" + Guid.NewGuid().ToString("N");
            Scancode scancode = Scancode.International9;
            string original = Keyboards.GetScancodeName(scancode);

            try {
                Assert.True(Keyboards.SetScancodeName(scancode, name));

                // Churn the native heap so a freed marshaller buffer would be overwritten.
                for (int i = 0; i < 1000; i++) {
                    nint junk = System.Runtime.InteropServices.Marshal.StringToCoTaskMemUTF8(new string('x', 64));
                    System.Runtime.InteropServices.Marshal.FreeCoTaskMem(junk);
                }

                GC.Collect();
                Assert.Equal(name, Keyboards.GetScancodeName(scancode));
                Assert.Equal(scancode, Keyboards.GetScancodeByName(name));
            } finally {
                Keyboards.SetScancodeName(scancode, original);
            }
        }

        [Fact]
        public void StringProperty_MissingKey_ReturnsTheManagedDefault() {
            // SDL_GetStringProperty returns default_value's own pointer for a missing key.
            uint props = CSDL.SDL.CreateProperties();
            try {
                StringProperty property = new StringProperty(props, "csdl.regression.missing");
                string fallback = "fallback-" + Guid.NewGuid().ToString("N");

                Assert.Equal(fallback, property.Get(fallback));
                Assert.Null(property.Get());

                Assert.True(property.Set("stored"));
                Assert.Equal("stored", property.Get(fallback));
            } finally {
                CSDL.SDL.DestroyProperties(props);
            }
        }

        [Fact]
        public void DateTime_TimeOfDay_CountsSubSecondsOnce() {
            SdlDateTime time = new SdlDateTime(2026, 1, 2, 3, 4, 5, nanosecond: 500_000_000);

            Assert.Equal(new TimeSpan(0, 3, 4, 5, 500), time.TimeOfDay);
        }

        [Fact]
        public void DateTime_TimeOfDay_KeepsSubMillisecondPrecision() {
            SdlDateTime time = new SdlDateTime(2026, 1, 2, 0, 0, 0, nanosecond: 1_234_567);

            Assert.Equal(TimeSpan.FromTicks(12_345), time.TimeOfDay);
        }

        [Fact]
        public void Log_PriorityPrefix_IsInitialised() {
            Assert.NotNull(Log.PriorityPrefix);
            Assert.NotNull(Log.PriorityPrefix[LogPriority.Info]);
        }

        [Fact]
        public void TLSID_LazyIdIsWrittenToTheCallersStorage() {
            TLSID id = default;

            Assert.True(id.Set(42));

            // SDL assigned the id with a CAS on the variable itself; a second Get on the same
            // variable must find the same slot.
            Assert.NotEqual(default, id);
            Assert.Equal((nint)42, id.Get());
        }

        [Fact]
        public void TLSID_ConcurrentFirstUse_AgreesOnOneId() {
            for (int round = 0; round < 50; round++) {
                TLSID shared = default;
                using Barrier barrier = new Barrier(4);
                nint[] seen = new nint[4];

                System.Threading.Thread[] threads = new System.Threading.Thread[4];
                for (int t = 0; t < threads.Length; t++) {
                    int index = t;
                    threads[t] = new System.Threading.Thread(() => {
                        barrier.SignalAndWait();
                        shared.Set(index + 1);
                        seen[index] = shared.Get();
                    });
                    threads[t].Start();
                }

                foreach (System.Threading.Thread thread in threads) {
                    thread.Join();
                }

                // With one shared id every thread reads back its own value. With the old copy,
                // a losing thread's id was overwritten and its Get read another slot.
                for (int t = 0; t < seen.Length; t++) {
                    Assert.Equal((nint)(t + 1), seen[t]);
                }
            }
        }

        [Fact]
        public void RenderDebugTextFormat_DoesNotInterpretPrintfSpecifiers() {
            // SDL_RenderDebugTextFormat is variadic: "%s" would read a nonexistent argument.
            using Surface surface = new Surface(64, 16, PixelFormat.Argb8888);
            using Renderer renderer = new Renderer(surface);

            Assert.True(renderer.RenderDebugTextFormat(0, 0, "100%s %n %p"));
            Assert.True(renderer.RenderDebugTextFormat(0, 0, "{0}%", 50));
        }

        [Fact]
        public void GPUCommandBuffer_DisposeWithOpenPass_EndsThePass() {
            if (!TryCreateDevice(out GPUDevice device)) return;
            using (device) {
                GPUCommandBuffer buffer = new GPUCommandBuffer(device);
                nint passPointer;
                {
                    GPUCopyPass pass = buffer.BeginCopyPass();
                    passPointer = pass.NativePointer;
                    Assert.NotEqual(0, passPointer);
                    Assert.True(HandleTable.IsInterned(passPointer));
                }

                // The pass is a child of the buffer. It used to be released after the buffer's
                // slot was gone, which the table refuses - so SDL_EndGPUCopyPass never ran and the
                // pass stayed interned.
                buffer.Dispose();

                Assert.False(HandleTable.IsInterned(passPointer));

                // The device is still usable afterwards.
                GPUCommandBuffer next = new GPUCommandBuffer(device);
                using (GPUCopyPass pass = next.BeginCopyPass()) { }
                Assert.True(next.Submit());
            }
        }

        private static bool TryCreateDevice(out GPUDevice device) {
            try {
                device = new GPUDevice(GPUShaderFormat.Spirv | GPUShaderFormat.Dxil | GPUShaderFormat.Msl);
                return true;
            } catch (SDLException) {
                device = default;
                return false; // no GPU backend here
            }
        }
    }
}

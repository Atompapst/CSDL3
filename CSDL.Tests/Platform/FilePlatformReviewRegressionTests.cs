// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

#nullable enable

using System.Diagnostics;
using System.Runtime.InteropServices;
using CSDL;
using CSDL.File;
using CSDL3.Tests.TestSupport;
using Assert = Xunit.Assert;
using SdlDateTime = CSDL.DateTime;

namespace CSDL3.Tests.Platform {
    /// <summary>Regression tests for the file/platform review round (async close, tray ownership, callback lifetimes).</summary>
    [Collection(SdlCollection.Name)]
    public sealed class FilePlatformReviewRegressionTests {
        private const string Tooltip = "CSDL3 Tray Review Test";
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

        private readonly SdlFixture _sdl;

        public FilePlatformReviewRegressionTests(SdlFixture sdl) {
            _sdl = sdl;
        }

        private static Tray CreateValidTray() {
            Tray tray = new Tray(default, Tooltip);
            Assert.True(tray.IsValid, CSDL.Error.GetError());
            return tray;
        }

        private static bool TryDelete(string path) {
            try {
                System.IO.File.Delete(path);
                return !System.IO.File.Exists(path);
            } catch (IOException) {
                return false;
            } catch (UnauthorizedAccessException) {
                return false;
            }
        }

        [Fact]
        public unsafe void AsyncIO_Dispose_WithATaskOutstanding_StillClosesTheFile() {
            string path = _sdl.ScratchPath("async-dispose-pending.txt");
            System.IO.File.WriteAllText(path, "data");

            void* buffer = NativeMemory.Alloc(4);
            try {
                using AsyncIOQueue queue = new AsyncIOQueue();
                AsyncIO io = new AsyncIO(path, "r");
                Assert.True(io.Read((nint)buffer, 0, 4, queue, IntPtr.Zero));

                // SDL parks the close until the read above is collected, keeping a pointer to the
                // queue Dispose handed it - which therefore has to outlive this call.
                io.Dispose();
                Assert.False(io.IsValid);

                Assert.True(queue.WaitResult(out AsyncIOOutcome read, 5000));
                Assert.Equal(AsyncIOTaskType.Read, read.Type);

                // Collecting the read queued the close; once it ran and was collected the file is free.
                Stopwatch clock = Stopwatch.StartNew();
                bool deleted = false;
                while (!deleted && clock.Elapsed < Timeout) {
                    AsyncIOReaper.Drain();
                    deleted = TryDelete(path);
                    if (!deleted) Thread.Sleep(10);
                }
                Assert.True(deleted, "the file is still open after Dispose");
            } finally {
                NativeMemory.Free(buffer);
            }
        }

        [Fact]
        public void TrayEntry_Dispose_InvalidatesTheSubmenuBelowIt_AndReleasesItsCallbacks() {
            using Tray tray = CreateValidTray();
            TrayMenu menu = tray.CreateMenu();
            TrayEntry parent = menu.Insert(-1, "More", TrayEntryFlags.Submenu);
            TrayMenu submenu = parent.CreateSubmenu();
            TrayEntry child = submenu.Add("Child");
            child.SetCallback((_, _) => { }, new object());
            string childId = TrayEntry.CallbackIdFor(child.NativePointer);
            Assert.True(CallbackRegistry.IsRegistered<TrayCallback, SDL_TrayCallbackNative>(childId));

            // SDL_RemoveTrayEntry frees the submenu and every entry in it.
            parent.Dispose();

            Assert.False(child.IsValid);
            Assert.False(submenu.IsValid);
            Assert.Throws<ObjectDisposedException>(() => submenu.Add("Late"));
            Assert.False(CallbackRegistry.IsRegistered<TrayCallback, SDL_TrayCallbackNative>(childId));
            Assert.True(menu.IsValid);
        }

        [Fact]
        public void Tray_Dispose_ReleasesTheCallbacksOfEntriesAtAnyDepth() {
            Tray tray = CreateValidTray();
            TrayMenu menu = tray.CreateMenu();
            TrayEntry top = menu.Add("Top");
            top.SetCallback((_, _) => { }, new object());
            TrayMenu submenu = menu.AddSubmenu("More");
            TrayEntry nested = submenu.Add("Nested");
            nested.SetCallback((_, _) => { }, new object());
            string topId = TrayEntry.CallbackIdFor(top.NativePointer);
            string nestedId = TrayEntry.CallbackIdFor(nested.NativePointer);

            tray.Dispose();

            Assert.False(CallbackRegistry.IsRegistered<TrayCallback, SDL_TrayCallbackNative>(topId));
            Assert.False(CallbackRegistry.IsRegistered<TrayCallback, SDL_TrayCallbackNative>(nestedId));
            Assert.False(nested.IsValid);
            Assert.False(menu.IsValid);
        }

        [Fact]
        public void TrayCreateProperties_ClickCallbacks_EachReceiveTheirOwnUserdata() {
            using TrayCreateProperties properties = new TrayCreateProperties();
            object left = new object();
            object right = new object();
            object? received = null;
            TrayClickCallback capture = (data, _) => {
                received = data;
                return true;
            };

            properties.SetLeftClickCallback(capture, left);
            properties.SetRightClickCallback(capture, right);

            // Call the left callback the way SDL would: with the tray's one shared userdata pointer.
            SDL_TrayClickCallbackNative native = Marshal.GetDelegateForFunctionPointer<SDL_TrayClickCallbackNative>(
                properties.LeftClickCallback.Get());
            Assert.True(native(properties.Userdata.Get(), nint.Zero));

            Assert.Same(left, received);
        }

        [Fact]
        public void PointerProperty_SetWithCleanupToZero_DoesNotLeaveARegistrationBehind() {
            using TrayCreateProperties properties = new TrayCreateProperties();
            CallbackRegistry.UnregisterByPrefix<CleanupPropertyCallback, SDL_CleanupPropertyCallbackNative>("PropertyCleanup:");

            Assert.True(properties.Userdata.SetWithCleanup(nint.Zero, (_, _) => { }, new object()));

            // SDL up to 3.4 (the bundled runtime) calls the cleanup at once for a zero value; newer
            // SDL only clears the property and never calls it. Either way nothing may stay registered.
            Assert.Equal(0, CallbackRegistry.UnregisterByPrefix<CleanupPropertyCallback, SDL_CleanupPropertyCallbackNative>("PropertyCleanup:"));
        }

        [Fact]
        public void DateTime_Add_KeepsTheUtcOffset() {
            SdlDateTime local = new SdlDateTime(2026, 3, 1, 23, 30, 0, 0, 3600);

            SdlDateTime later = local.AddHours(1);

            Assert.Equal(3600, later.UtcOffset);
            Assert.Equal(2, later.Day);
            Assert.Equal(0, later.Hour);
            Assert.Equal(30, later.Minute);
            Assert.Equal(TimeSpan.FromHours(1), later.Subtract(local));
        }

        [Fact]
        public void CustomIOStream_ClosedBySdl_ReleasesItsCallbacks() {
            bool closed = false;
            IOStream stream = IOStream.FromCustom(
                _ => 0,
                (_, _, _) => 0,
                (object? _, nint _, nuint _, out IOStatus status) => {
                    status = IOStatus.Eof;
                    return 0;
                },
                (object? _, nint _, nuint _, out IOStatus status) => {
                    status = IOStatus.Error;
                    return 0;
                },
                (object? _, out IOStatus status) => {
                    status = IOStatus.Ready;
                    return true;
                },
                _ => closed = true,
                new object());
            string id = IOStream.CallbackIdFor(stream.NativePointer);
            Assert.True(CallbackRegistry.IsRegistered<IOStreamInterface.CloseDelegate, IOStreamInterface.CloseDelegateNative>(id + ":close"));

            // What an SDL function given closeio = true does: Dispose never runs for this stream.
            CSDL.File.SDL.CloseIO(stream.Handle);
            stream.Invalidate();

            Assert.True(closed);
            Assert.False(CallbackRegistry.IsRegistered<IOStreamInterface.SizeDelegate, IOStreamInterface.SizeDelegateNative>(id + ":size"));
            Assert.False(CallbackRegistry.IsRegistered<IOStreamInterface.CloseDelegate, IOStreamInterface.CloseDelegateNative>(id + ":close"));
        }

        [Fact]
        public void CustomIOStream_Dispose_StillReleasesItsCallbacks() {
            IOStream stream = IOStream.FromCustom(
                _ => 0,
                (_, _, _) => 0,
                (object? _, nint _, nuint _, out IOStatus status) => {
                    status = IOStatus.Eof;
                    return 0;
                },
                (object? _, nint _, nuint _, out IOStatus status) => {
                    status = IOStatus.Error;
                    return 0;
                },
                (object? _, out IOStatus status) => {
                    status = IOStatus.Ready;
                    return true;
                },
                _ => true);
            string id = IOStream.CallbackIdFor(stream.NativePointer);

            stream.Dispose();

            Assert.False(CallbackRegistry.IsRegistered<IOStreamInterface.CloseDelegate, IOStreamInterface.CloseDelegateNative>(id + ":close"));
        }

        [Fact]
        public void Assert_SetHandler_SwapsHandlerAndUserdataTogether_AndUseDefaultHandlerClearsIt() {
            object first = new object();
            object second = new object();
            object? received = null;
            AssertionHandler firstHandler = (in AssertData _, object? data) => {
                received = data;
                return AssertState.Ignore;
            };
            AssertionHandler secondHandler = (in AssertData _, object? data) => {
                received = data;
                return AssertState.Ignore;
            };

            try {
                CSDL.Assert.SetHandler(firstHandler, first);
                CSDL.Assert.Report("review-first", nameof(Assert_SetHandler_SwapsHandlerAndUserdataTogether_AndUseDefaultHandlerClearsIt), "review.cs", 1);
                Assert.Same(first, received);

                CSDL.Assert.SetHandler(secondHandler, second);
                CSDL.Assert.Report("review-second", nameof(Assert_SetHandler_SwapsHandlerAndUserdataTogether_AndUseDefaultHandlerClearsIt), "review.cs", 2);
                Assert.Same(second, received);
                Assert.Same(secondHandler, CSDL.Assert.GetHandler(out object? current));
                Assert.Same(second, current);
            } finally {
                CSDL.Assert.UseDefaultHandler();
            }

            Assert.Null(CSDL.Assert.GetHandler(out object? afterReset));
            Assert.Null(afterReset);
        }

        [Fact]
        public void Hints_DisposeAll_AlsoReleasesCallbacksOfDirectlyCreatedHints() {
            const string name = "CSDL3_TEST_REVIEW_DIRECT_HINT";
            Hints.Hint hint = new Hints.Hint(name);
            int calls = 0;
            hint.AddCallback((_, _, _, _) => calls++);
            int afterAdd = calls;

            // Init.Quit runs this; SDL_QuitHints then drops the native callback behind our back.
            Hints.DisposeAll();
            hint.Set("changed");

            Assert.Equal(afterAdd, calls);
        }
    }
}

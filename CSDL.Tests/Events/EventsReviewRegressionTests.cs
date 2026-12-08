// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

#nullable enable

using System.Reflection;
using System.Runtime.InteropServices;
using CSDL3.Tests.TestSupport;
using Sdl = CSDL;

namespace CSDL3.Tests.Events {
    /// <summary>Regression tests for the events review round (lifetimes of buffers, strings, callbacks).</summary>
    [Collection(SdlCollection.Name)]
    public sealed class EventsReviewRegressionTests {
        private const BindingFlags StaticPrivate = BindingFlags.Static | BindingFlags.NonPublic;

        [Fact]
        public void QuitHandler_ReleasesTheLogBufferAndForgetsIt() {
            FieldInfo bufferField = typeof(Sdl.Events).GetField("_logBuffer", StaticPrivate)!;
            Sdl.Events.SetEventLogging(true);
            try {
                Assert.False(((Sdl.NativePtr<byte>)bufferField.GetValue(null)!).IsNull);

                // Run only the handlers Events hung on Init.OnQuit; the real Init.Quit would end
                // SDL for the whole suite.
                FieldInfo onQuit = typeof(Sdl.Init).GetField("OnQuit", StaticPrivate)!;
                Delegate[] handlers = ((Action)onQuit.GetValue(null)!).GetInvocationList();
                foreach (Delegate handler in handlers.Where(h => IsFrom(h.Method.DeclaringType, typeof(Sdl.Events)))) {
                    handler.DynamicInvoke();
                }

                bool forgotten = ((Sdl.NativePtr<byte>)bufferField.GetValue(null)!).IsNull;
                if (!forgotten) {
                    // Freed but still referenced: drop the dangling pointer so the cleanup below
                    // does not free it a second time.
                    bufferField.SetValue(null, Sdl.NativePtr<byte>.Zero);
                }
                Assert.True(forgotten, "OnQuit freed the event log buffer but kept the pointer.");
            }
            finally {
                Sdl.Events.SetEventLogging(false);
            }
        }

        [Fact]
        public void LastTextInput_OwnsItsTextBeyondTheSdlString() {
            IntPtr source = Marshal.StringToCoTaskMemUTF8("hallo");
            try {
                Sdl.TextInputEvent text = new Sdl.TextInputEvent { Type = Sdl.EventType.TextInput };
                text = WithPointer(text, "_text", source);
                Sdl.Events.DispatchEvent(new Sdl.Event { Text = text });

                Scribble(source, 5); // what SDL's temporary memory looks like after the next poll

                Assert.Equal("hallo", Sdl.Events.Keyboard.LastTextInput?.Text);
            }
            finally {
                Marshal.FreeCoTaskMem(source);
            }
        }

        [Fact]
        public void LastTextEditing_OwnsItsTextBeyondTheSdlString() {
            IntPtr source = Marshal.StringToCoTaskMemUTF8("edit");
            try {
                Sdl.TextEditingEvent edit = new Sdl.TextEditingEvent { Type = Sdl.EventType.TextEditing, Start = 1, Length = 2 };
                edit = WithPointer(edit, "_text", source);
                Sdl.Events.DispatchEvent(new Sdl.Event { Edit = edit });

                Scribble(source, 4);

                Assert.Equal("edit", Sdl.Events.Keyboard.LastTextEditing?.Text);
                Assert.Equal(1, Sdl.Events.Keyboard.LastTextEditing?.Start);
            }
            finally {
                Marshal.FreeCoTaskMem(source);
            }
        }

        [Fact]
        public void LastTextEditingCandidates_OwnsItsCandidatesBeyondTheSdlArray() {
            IntPtr first = Marshal.StringToCoTaskMemUTF8("eins");
            IntPtr second = Marshal.StringToCoTaskMemUTF8("zwei");
            IntPtr array = Marshal.AllocCoTaskMem(2 * IntPtr.Size);
            try {
                Marshal.WriteIntPtr(array, 0, first);
                Marshal.WriteIntPtr(array, IntPtr.Size, second);
                Sdl.TextEditingCandidatesEvent candidates = new Sdl.TextEditingCandidatesEvent {
                    Type = Sdl.EventType.TextEditingCandidates, NumCandidates = 2, SelectedCandidate = 1
                };
                candidates = WithPointer(candidates, "_candidates", array);
                Sdl.Events.DispatchEvent(new Sdl.Event { EditCandidates = candidates });

                Scribble(first, 4);
                Scribble(second, 4);
                Marshal.WriteIntPtr(array, 0, IntPtr.Zero);
                Marshal.WriteIntPtr(array, IntPtr.Size, IntPtr.Zero);

                Assert.Equal(new[] { "eins", "zwei" }, Sdl.Events.Keyboard.LastTextEditingCandidates?.Candidates);
            }
            finally {
                Marshal.FreeCoTaskMem(array);
                Marshal.FreeCoTaskMem(first);
                Marshal.FreeCoTaskMem(second);
            }
        }

        [Fact]
        public async Task SetEventFilter_KeepsThePreviousFilterAliveUntilSdlSwappedItOut() {
            uint blockType = Sdl.Events.Register(1);
            Assert.NotEqual(0u, blockType);

            using ManualResetEventSlim entered = new ManualResetEventSlim();
            using ManualResetEventSlim release = new ManualResetEventSlim();
            object firstUserdata = new object();

            bool First(object? _, ref Sdl.Event e) {
                if (e.Type == blockType) {
                    entered.Set();
                    release.Wait(TimeSpan.FromSeconds(10));
                }
                return true;
            }

            bool Second(object? _, ref Sdl.Event e) => true;

            // One delegate instance each: every conversion of a local function makes a new one.
            Sdl.EventFilter first = First;
            Sdl.EventFilter second = Second;

            Sdl.Events.SetEventFilter(first, firstUserdata);
            try {
                // SDL runs the filter under SDL_event_lock; hold it there from another thread.
                Task pusher = Task.Run(() => {
                    Sdl.Event block = new Sdl.Event { Type = blockType };
                    Sdl.Events.PushEvent(ref block);
                });
                Assert.True(entered.Wait(TimeSpan.FromSeconds(10)), "the first filter never ran");

                // SDL_SetEventFilter has to wait for that lock, so the first filter is still in use.
                Task replace = Task.Run(() => Sdl.Events.SetEventFilter(second));
                await Task.Delay(200);
                bool stillRegistered = Sdl.CallbackRegistry.TryFindByManagedCallback<Sdl.EventFilter, Sdl.SDL_EventFilterNative>(
                    first, firstUserdata, out _, out _, out _);

                release.Set();
                await Task.WhenAll(pusher, replace).WaitAsync(TimeSpan.FromSeconds(10));
                Assert.True(stillRegistered, "the running filter's registration was released before SDL swapped it out");

                Assert.True(Sdl.Events.GetFilter(out Sdl.EventFilter? current, out _));
                Assert.Same(second, current);
                Assert.False(Sdl.CallbackRegistry.TryFindByManagedCallback<Sdl.EventFilter, Sdl.SDL_EventFilterNative>(
                    first, firstUserdata, out _, out _, out _));
            }
            finally {
                release.Set();
                Sdl.SDL.SetEventFilter(null!, IntPtr.Zero);
                Sdl.Events.Flush((Sdl.EventType)blockType);
            }
        }

        [Fact]
        public void LifecycleEventFromTheWatch_IsVisibleAfterTheNextPollAll() {
            Sdl.Events.PollAll();

            PushThroughWatchOnly(Sdl.EventType.LowMemory);
            Sdl.Events.PollAll();
            Assert.True(Sdl.Events.Common.LowMemory(), "a lifecycle flag set between frames was wiped by BeginCycle");
            Assert.True(Sdl.Events.Common.LastWas(Sdl.EventType.LowMemory));

            Sdl.Events.PollAll();
            Assert.False(Sdl.Events.Common.LowMemory());
        }

        [Fact]
        public void SubsystemInitThroughTheWrapper_PutsBackTheLifecycleWatchSdlDropped() {
            Assert.True(Sdl.Init.WasInit(Sdl.InitFlags.Sensor) == 0, "precondition: sensor subsystem is down");

            // Quitting the events subsystem makes SDL drop every watch (SDL_QuitEventWatchList).
            // Events cannot be quit here (static ctors keep Audio, which holds Events, up for the
            // whole run), so drop the lifecycle watch the same way SDL would.
            Sdl.SDL_EventFilterNative lifecycleWatch = (Sdl.SDL_EventFilterNative)typeof(Sdl.Events)
                .GetField("_nativeApplicationEventWatch", StaticPrivate)!.GetValue(null)!;
            Sdl.SDL.RemoveEventWatch(lifecycleWatch, IntPtr.Zero);

            Assert.True(Sdl.Init.InitSubSystem(Sdl.InitFlags.Sensor));
            try {
                Sdl.Events.PollAll();
                PushThroughWatchOnly(Sdl.EventType.DidEnterBackground);
                Sdl.Events.PollAll();
                Assert.True(Sdl.Events.Common.DidEnterBackground(), "the lifecycle watch did not come back after re-init");
            }
            finally {
                Sdl.Init.QuitSubSystem(Sdl.InitFlags.Sensor);
            }

            // Re-installing is idempotent: one more init must not make the watch fire twice.
            int calls = 0;
            void Count(Sdl.CommonEvent e) {
                if (e.Type == (uint)Sdl.EventType.DidEnterBackground) calls++;
            }
            Assert.True(Sdl.Init.InitSubSystem(Sdl.InitFlags.Sensor));
            Sdl.Events.Common.Any += Count;
            try {
                PushThroughWatchOnly(Sdl.EventType.DidEnterBackground);
                Assert.Equal(1, calls);
            }
            finally {
                Sdl.Events.Common.Any -= Count;
                Sdl.Init.QuitSubSystem(Sdl.InitFlags.Sensor);
            }
        }

        [Fact]
        public void EventsTeardown_ReleasesTheFilterAndWatchesSdlDropped() {
            static bool Watch(object? _, ref Sdl.Event e) => true;
            static bool Filter(object? _, ref Sdl.Event e) => true;
            Sdl.EventFilter watch = Watch;
            Sdl.EventFilter filter = Filter;
            Sdl.Events.AddWatch(watch);
            Sdl.Events.SetEventFilter(filter);
            try {
                // What Events runs once SDL_QuitEventWatchList has dropped them (white box: the
                // events subsystem cannot really be quit inside the suite, see above).
                Sdl.SDL.SetEventFilter(null!, IntPtr.Zero);
                Sdl.SDL.RemoveEventWatch(FindNative(watch), IntPtr.Zero);
                typeof(Sdl.Events).GetMethod("ReleaseDroppedCallbacks", StaticPrivate)!.Invoke(null, null);

                Assert.False(Sdl.CallbackRegistry.TryFindByManagedCallback<Sdl.EventFilter, Sdl.SDL_EventFilterNative>(
                    watch, null, out _, out _, out _));
                Assert.False(Sdl.CallbackRegistry.TryFindByManagedCallback<Sdl.EventFilter, Sdl.SDL_EventFilterNative>(
                    filter, null, out _, out _, out _));
                Assert.False(Sdl.Events.GetFilter(out _, out _));
            }
            finally {
                Sdl.Events.RemoveWatch(watch);
                Sdl.SDL.SetEventFilter(null!, IntPtr.Zero);
            }

            static Sdl.SDL_EventFilterNative FindNative(Sdl.EventFilter managed) {
                Assert.True(Sdl.CallbackRegistry.TryFindByManagedCallback<Sdl.EventFilter, Sdl.SDL_EventFilterNative>(
                    managed, null, out _, out Sdl.SDL_EventFilterNative? native, out _));
                return native;
            }
        }

        [Fact]
        public void UpdateCompleteEvents_AreNotCountedAsDeviceEvents() {
            Sdl.Events.PollAll();
            int joystickBefore = Sdl.Events.Joystick.DeviceCount;
            int gamepadBefore = Sdl.Events.Gamepad.DeviceCount;
            Sdl.JoyDeviceEvent? joystickLast = Sdl.Events.Joystick.LastDeviceEvent;

            Sdl.Events.DispatchEvent(new Sdl.Event { Jdevice = new Sdl.JoyDeviceEvent { Type = Sdl.EventType.JoystickUpdateComplete, Which = 7 } });
            Sdl.Events.DispatchEvent(new Sdl.Event { Gdevice = new Sdl.GamepadDeviceEvent { Type = Sdl.EventType.GamepadUpdateComplete, Which = 7 } });

            Assert.Equal(joystickBefore, Sdl.Events.Joystick.DeviceCount);
            Assert.Equal(gamepadBefore, Sdl.Events.Gamepad.DeviceCount);
            Assert.Equal(joystickLast?.Which, Sdl.Events.Joystick.LastDeviceEvent?.Which);
        }

        /// <summary>
        /// SDL never queues lifecycle events, it only hands them to the watches. SDL_PushEvent calls
        /// the watches too, but also queues; flushing the queued copy leaves only the watch path.
        /// </summary>
        private static void PushThroughWatchOnly(Sdl.EventType type) {
            Sdl.Event e = new Sdl.Event { Common = new Sdl.CommonEvent { Type = (uint)type } };
            Sdl.Events.PushEvent(ref e);
            Sdl.Events.Flush(type);
        }

        private static T WithPointer<T>(T value, string field, IntPtr pointer) where T : struct {
            object boxed = value;
            typeof(T).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(boxed, (nint)pointer);
            return (T)boxed;
        }

        private static void Scribble(IntPtr text, int length) {
            for (int i = 0; i < length; i++) {
                Marshal.WriteByte(text, i, (byte)'#');
            }
        }

        private static bool IsFrom(Type? type, Type owner) {
            for (; type != null; type = type.DeclaringType) {
                if (type == owner) return true;
            }
            return false;
        }
    }
}

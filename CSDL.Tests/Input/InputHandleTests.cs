// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System.Runtime.CompilerServices;
using CSDL.Input;
using CSDL3.Tests.TestSupport;
using Assert = Xunit.Assert;

namespace CSDL3.Tests.Input {
    /// <summary>
    ///     The input devices as value types.
    /// </summary>
    /// <remarks>
    ///     Almost none of this can open a real device - a test machine has no gamepad, no haptic motor
    ///     and no sensor - so what is exercised here is the zero value and the borrowed-lookup paths,
    ///     which is where the value types actually changed behaviour. The lookups
    ///     (<c>FromID</c>, <c>FromPlayerIndex</c>, <c>Cursor.Current</c>) used to return
    ///     <c>Foo?</c> and now answer with the zero handle, and they must stay callable - and
    ///     harmless - when nothing is plugged in.
    /// </remarks>
    [Collection(SdlCollection.Name)]
    public sealed class InputHandleTests : InputSubsystemScope {
        [Fact]
        public void EveryDeviceIsAnEightByteValue() {
            Assert.Equal(sizeof(long), Unsafe.SizeOf<Cursor>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<GamepadDevice>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<JoystickDevice>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<HapticDevice>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<SensorDevice>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<HidDevice>());
        }

        [Fact]
        public void LookingUpADeviceThatIsNotThere_AnswersWithTheZeroHandle() {
            // These returned Foo? before. The zero handle says the same thing, and says it in the one
            // vocabulary the rest of the API now uses.
            JoystickDevice joystick = JoystickDevice.FromID(new JoystickID(0));
            GamepadDevice gamepad = GamepadDevice.FromID(new JoystickID(0));
            SensorDevice sensor = SensorDevice.FromID(new SensorID(0));
            HapticDevice haptic = HapticDevice.FromID(new HapticID(0));

            Assert.True(joystick.IsDefault);
            Assert.True(gamepad.IsDefault);
            Assert.True(sensor.IsDefault);
            Assert.True(haptic.IsDefault);

            Assert.False(joystick.IsValid);
            Assert.False(gamepad.IsValid);
            Assert.False(sensor.IsValid);
            Assert.False(haptic.IsValid);
        }

        [Fact]
        public void AZeroDeviceDisposesWithoutReachingSdl() {
            // The borrowed lookups hand these out routinely, and a caller writing `using` around one
            // must not close somebody else's device - let alone a device that does not exist.
            JoystickDevice.FromID(new JoystickID(0)).Dispose();
            GamepadDevice.FromPlayerIndex(-1).Dispose();
            SensorDevice.FromID(new SensorID(0)).Dispose();

            default(Cursor).Dispose();
            default(HidDevice).Dispose();
            default(HapticDevice).Dispose();
        }

        [Fact]
        public void AZeroDevice_ThrowsWhenUsedInsteadOfCallingSdlWithGarbage() {
            Assert.Throws<ObjectDisposedException>(() => default(JoystickDevice).Name);
            Assert.Throws<ObjectDisposedException>(() => default(GamepadDevice).Id);
            Assert.Throws<ObjectDisposedException>(() => default(SensorDevice).Type);
            Assert.Throws<ObjectDisposedException>(() => default(HapticDevice).Features);
            Assert.Throws<ObjectDisposedException>(() => default(HidDevice).SetNonBlocking(true));
        }

        [Fact]
        public void TheCurrentCursorIsABorrowedViewThatDisposingCannotDestroy() {
            Cursor current = Cursor.Current;
            if (current.IsDefault) return; // headless: SDL has no cursor to hand out

            Cursor copy = current;
            Assert.Equal(current, copy);
            Assert.Equal(current.NativePointer, copy.NativePointer);

            // SDL owns it. A `using` around the view must leave it standing.
            copy.Dispose();
            Assert.True(Cursor.Current.IsValid);
        }

        [Fact]
        public void AnOwnedCursor_DiesOnceAndStaysDeadForEveryCopy() {
            Cursor cursor = new Cursor(SystemCursor.Crosshair);
            Cursor copy = cursor;

            Assert.True(cursor.IsValid);
            Assert.False(cursor.IsDefault);

            cursor.Dispose();

            Assert.False(cursor.IsValid);
            Assert.False(copy.IsValid);
            copy.Dispose(); // must not free it a second time

            // Destroyed is not the same as never-given: that distinction is what keeps
            // Mouse.SetCursor honest about "redraw the current cursor" versus "use this one".
            Assert.False(cursor.IsDefault);
        }

        [Fact]
        public void SetCursor_TellsTheZeroHandleApartFromADestroyedOne() {
            Cursor cursor = new Cursor(SystemCursor.Wait);
            cursor.Dispose();

            // default means "just redraw"; a destroyed cursor is a mistake and has to say so.
            Assert.Throws<ObjectDisposedException>(() => Mouse.SetCursor(cursor));
            Mouse.SetCursor(default);
        }

        [Fact]
        public void ADeviceLookupComparesEqualToTheDeviceItShadows() {
            // Nothing is plugged in on a test machine, so both sides are the zero handle - which is
            // still the property worth pinning: two lookups of one device are one identity.
            JoystickDevice first = JoystickDevice.FromID(new JoystickID(0));
            JoystickDevice second = JoystickDevice.FromID(new JoystickID(0));

            Assert.Equal(first, second);
            Assert.Equal(first.GetHashCode(), second.GetHashCode());
            Assert.True(first == second);
        }
    }
}

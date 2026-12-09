// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using CSDL.Input;
using CSDL3.Tests.TestSupport;

namespace CSDL3.Tests.Input {
    /// <summary>
    ///     SDL refcounts joysticks and gamepads per open (SDL_joystick.c SDL_OpenJoystick,
    ///     SDL_gamepad.c SDL_OpenGamepad): opening an open device returns the same pointer with
    ///     its count raised, and only as many closes free it. The wrappers have to keep the two
    ///     counts in step. Whether SDL really closed a device is asked through
    ///     <c>SDL_GetJoystickFromID</c>, which only finds open joysticks.
    /// </summary>
    [Collection(SdlCollection.Name)]
    public sealed class DeviceRefCountTests : InputSubsystemScope {
        [Fact]
        public void OpeningAJoystickTwice_KeepsBothHandlesAndClosesOnce() {
            using VirtualJoystick virtualJoystick = VirtualJoystick.Attach(JoystickType.Gamepad, axes: 1);

            JoystickDevice first = new JoystickDevice(virtualJoystick.Id);
            JoystickDevice second = new JoystickDevice(virtualJoystick.Id);

            // Opening again used to retire the first handle as a "recycled address".
            Assert.True(first.IsValid);
            Assert.True(second.IsValid);
            Assert.Equal(first, second);

            first.Dispose();

            // SDL still holds the second open, and so does the wrapper.
            Assert.True(second.IsValid);
            Assert.Equal(1, second.NumAxes);
            Assert.False(JoystickDevice.FromID(virtualJoystick.Id).IsDefault);

            second.Dispose();

            // Both references given back - the old code left SDL's count at 1 until SDL_Quit.
            Assert.False(second.IsValid);
            Assert.True(JoystickDevice.FromID(virtualJoystick.Id).IsDefault);
        }

        [Fact]
        public void DisposingABorrowedJoystick_NeverClosesTheOpenOne() {
            using VirtualJoystick virtualJoystick = VirtualJoystick.Attach(JoystickType.Gamepad, axes: 1);
            using JoystickDevice opened = new JoystickDevice(virtualJoystick.Id);

            JoystickDevice borrowed = JoystickDevice.FromID(virtualJoystick.Id);
            Assert.Equal(opened, borrowed);

            borrowed.Dispose();
            borrowed.Dispose();

            Assert.True(opened.IsValid);
            Assert.Equal(1, opened.NumAxes);
            Assert.False(JoystickDevice.FromID(virtualJoystick.Id).IsDefault);
        }

        [Fact]
        public void ABorrowedJoystickFirst_IsPromotedByALaterOpen() {
            using VirtualJoystick virtualJoystick = VirtualJoystick.Attach(JoystickType.Gamepad, axes: 1);
            GamepadDevice gamepad = new GamepadDevice(virtualJoystick.Id);

            // SDL_OpenGamepad holds a joystick reference of its own; this one is only a view.
            JoystickDevice viaGamepad = gamepad.GetJoystick();
            JoystickDevice opened = new JoystickDevice(virtualJoystick.Id);

            Assert.True(viaGamepad.IsValid);
            Assert.Equal(viaGamepad, opened);

            // The view stays usable while the open keeps the joystick alive, even past the gamepad.
            gamepad.Dispose();
            Assert.True(opened.IsValid);
            Assert.True(viaGamepad.IsValid);
            Assert.False(JoystickDevice.FromID(virtualJoystick.Id).IsDefault);

            opened.Dispose();
            Assert.False(viaGamepad.IsValid);
            Assert.True(JoystickDevice.FromID(virtualJoystick.Id).IsDefault);
        }

        [Fact]
        public void ClosingAnExtraJoystickOpen_LeavesTheGamepadsReferenceAlone() {
            using VirtualJoystick virtualJoystick = VirtualJoystick.Attach(JoystickType.Gamepad, axes: 1);
            using GamepadDevice gamepad = new GamepadDevice(virtualJoystick.Id);

            new JoystickDevice(virtualJoystick.Id).Dispose();

            // The gamepad's own joystick reference must survive our open/close pair.
            Assert.False(JoystickDevice.FromID(virtualJoystick.Id).IsDefault);
            Assert.True(gamepad.GetJoystick().IsValid);
        }

        [Fact]
        public void OpeningAGamepadTwice_KeepsBothHandlesAndClosesOnce() {
            using VirtualJoystick virtualJoystick = VirtualJoystick.Attach(JoystickType.Gamepad, axes: 1);

            GamepadDevice first = new GamepadDevice(virtualJoystick.Id);
            GamepadDevice second = new GamepadDevice(virtualJoystick.Id);

            Assert.True(first.IsValid);
            Assert.True(second.IsValid);

            first.Dispose();
            Assert.True(second.IsValid);
            Assert.False(GamepadDevice.FromID(virtualJoystick.Id).IsDefault);

            second.Dispose();
            Assert.False(second.IsValid);
            Assert.True(GamepadDevice.FromID(virtualJoystick.Id).IsDefault);
        }
    }
}

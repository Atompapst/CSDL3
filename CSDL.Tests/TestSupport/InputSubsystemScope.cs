// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using CSDL;

namespace CSDL3.Tests.TestSupport {
    /// <summary>
    /// The input lookups switch their subsystem on by themselves and leave it on. A test class that
    /// derives from this switches off again whatever input subsystem its test turned on, so a later
    /// test still finds SDL as the fixture left it.
    /// </summary>
    public abstract class InputSubsystemScope : IDisposable {
        private const InitFlags InputSubsystems =
            InitFlags.Gamepad | InitFlags.Joystick | InitFlags.Haptic | InitFlags.Sensor;

        private readonly InitFlags _before = Init.WasInit(InputSubsystems);

        public void Dispose() {
            InitFlags added = Init.WasInit(InputSubsystems) & ~_before;
            if (added != 0) Init.QuitSubSystem(added);
        }
    }
}

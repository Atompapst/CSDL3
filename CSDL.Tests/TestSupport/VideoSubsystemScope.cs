// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using CSDL;

namespace CSDL3.Tests.TestSupport {
    /// <summary>
    /// <see cref="SdlFixture"/> starts SDL with events only, but a GPU device - and with it a GPU
    /// renderer - needs the video subsystem. A test class that derives from this brings video up for
    /// its tests and takes it down again afterwards if it was the one that started it, so the result
    /// of a GPU test no longer depends on which test happened to run before it.
    /// </summary>
    public abstract class VideoSubsystemScope : IDisposable {
        private readonly bool _started;

        protected VideoSubsystemScope() {
            _started = Init.WasInit(InitFlags.Video) == 0 && Init.InitSubSystem(InitFlags.Video);
        }

        public void Dispose() {
            if (_started) Init.QuitSubSystem(InitFlags.Video);
        }
    }
}

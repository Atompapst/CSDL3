// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using CSDL;
using CSDL.Video;
using Xunit;

namespace CSDL3.Tests.TestSupport {
    internal static class TrayTestSupport {
        // Headless CI (Xvfb, no D-Bus session / StatusNotifierWatcher) cannot create a tray:
        // SDL_CreateTray returns NULL. Skip instead of failing; desktop sessions still run these.
        public static Tray Create(Surface icon = default) {
            try {
                Tray tray = new Tray(icon, "CSDL3 Tray Test");
                Skip.IfNot(tray.IsValid, "SDL tray unavailable: " + CSDL.Error.GetError());
                return tray;
            } catch (SDLException e) {
                throw new SkipException("SDL tray unavailable: " + e.Message);
            }
        }
    }
}

// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System.Reflection;
using System.Runtime.InteropServices;

namespace CSDL3.Tests.TestSupport {
    /// <summary>
    /// Whether the SDL3 runtime the tests loaded exports a given function. The bindings follow SDL
    /// main, the locally bundled runtime can be older: a test of a newer entry point checks first and
    /// returns early instead of failing with an <see cref="EntryPointNotFoundException"/>, so it still
    /// runs wherever the runtime is new enough (CI builds SDL from source).
    /// </summary>
    internal static class NativeExports {
        private static readonly Assembly Bindings = typeof(CSDL.Init).Assembly;

        public static bool Sdl(string name) {
            return NativeLibrary.TryLoad("SDL3", Bindings, null, out nint library)
                   && NativeLibrary.TryGetExport(library, name, out _);
        }
    }
}

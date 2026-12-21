// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System.Collections.Generic;

namespace CSDL {
    /// <summary>A point-in-time view of the native handle table.</summary>
    /// <param name="Live">Handles currently alive (owned and borrowed).</param>
    /// <param name="SlotsUsed">Slots ever handed out; a steadily growing value means ids are not being reused.</param>
    /// <param name="LiveByType">Live handles per wrapper type name.</param>
    public readonly record struct HandleStats(int Live, int SlotsUsed, IReadOnlyDictionary<string, int> LiveByType);

    /// <summary>One live handle. <paramref name="Orphan" /> means its owner is already gone.</summary>
    public readonly record struct HandleInfo(int Slot, uint Generation, string Type, bool Owned, string Owner, nint Pointer, bool Orphan);

    public static class HandleDiagnostics {
        /// <summary>Every live handle, in slot order.</summary>
        public static IReadOnlyList<HandleInfo> Entries() => HandleTable.Entries();

        public static HandleStats Capture() {
            Dictionary<string, int> byType = HandleTable.LiveByType(out int live);
            return new HandleStats(live, HandleTable.SlotsUsed, byType);
        }
    }
}
// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System.Collections.Generic;

namespace CSDL {
    internal static partial class HandleTable {
        /// <summary>
        ///     Logs every resource that was never disposed and returns how many there were.
        /// </summary>
        internal static int ReportLeaks() {
            int total = CountLeaks(out Dictionary<string, int> leaks);

            foreach (KeyValuePair<string, int> leak in leaks) {
                Log.Error(
                    $"[CSDL LEAK DETECTOR]: {leak.Value} '{leak.Key}' handle(s) were never disposed. " +
                    $"Their native resources are being leaked rather than freed from an unknown thread at an " +
                    $"unknown point in SDL's teardown. Wrap them in a 'using' block. FIX YOUR CODE.");
            }

            return total;
        }

        /// <summary>The same count as <see cref="ReportLeaks" />, without saying anything about it.</summary>
        internal static int CountLeaks() {
            return CountLeaks(out _);
        }

        private static int CountLeaks(out Dictionary<string, int> leaks) {
            leaks = new Dictionary<string, int>();
            int total = 0;

            lock (Gate) {
                for (int slot = 0; slot < _slotsUsed; slot++) {
                    ref Slot entry = ref SegmentOf(slot)[slot & SegmentMask];
                    if (entry.Pointer == 0 || entry.Kind != HandleKind.Owned) continue;
                    if (!IsOwnerChainAliveLocked(entry.Owner) && !entry.SurvivesOwner) continue;
                    string name = TypeNames[entry.TypeTag];
                    leaks[name] = leaks.TryGetValue(name, out int seen) ? seen + 1 : 1;
                    total++;
                }
            }

            return total;
        }

        /// <summary>Live handles per type name; owned and borrowed alike.</summary>
        internal static Dictionary<string, int> LiveByType(out int total) {
            Dictionary<string, int> live = new Dictionary<string, int>();
            total = 0;

            lock (Gate) {
                for (int slot = 0; slot < _slotsUsed; slot++) {
                    ref Slot entry = ref SegmentOf(slot)[slot & SegmentMask];
                    if (entry.Pointer == 0) continue;
                    string name = TypeNames[entry.TypeTag];
                    live[name] = live.TryGetValue(name, out int seen) ? seen + 1 : 1;
                    total++;
                }
            }

            return live;
        }

        /// <summary>One row per live handle, for debug UIs.</summary>
        internal static List<HandleInfo> Entries() {
            List<HandleInfo> list = new List<HandleInfo>();

            lock (Gate) {
                for (int slot = 0; slot < _slotsUsed; slot++) {
                    ref Slot entry = ref SegmentOf(slot)[slot & SegmentMask];
                    if (entry.Pointer == 0) continue;
                    string owner = "-";
                    if (entry.Owner != 0) {
                        int os = (int)((uint)entry.Owner & SlotMask);
                        owner = os < _slotsUsed && SegmentOf(os)[os & SegmentMask] is { Pointer: not 0 } o
                            && o.Generation == (uint)(entry.Owner >> 32)
                            ? $"{TypeNames[o.TypeTag]} #{os}" : $"(gone) #{os}";
                    }
                    bool orphan = entry.Owner != 0 && !IsOwnerChainAliveLocked(entry.Owner);
                    list.Add(new HandleInfo(slot, entry.Generation, TypeNames[entry.TypeTag], entry.Kind == HandleKind.Owned,
                        owner, entry.Pointer, orphan));
                }
            }

            return list;
        }

        /// <summary>The number of slots ever handed out, for tests that assert the table is not growing.</summary>
        internal static int SlotsUsed {
            get {
                lock (Gate) {
                    return _slotsUsed;
                }
            }
        }

        internal static string Describe(long id) {
            int slot = (int)((uint)id & SlotMask);
            uint generation = (uint)(id >> 32);
            bool view = ((uint)id & ViewFlag) != 0;
            return view ? $"#{slot}.{generation}&" : $"#{slot}.{generation}";
        }
    }
}

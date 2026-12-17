// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System.Runtime.InteropServices;
using CSDL;
using CSDL3.Tests.TestSupport;
using Assert = Xunit.Assert;

namespace CSDL3.Tests.Basics {
    /// <summary>
    ///     <see cref="HandleTable" /> on its own, without SDL.
    /// </summary>
    /// <remarks>
    ///     Everywhere else the table is only reached through a wrapper, which means a rule it gets
    ///     wrong shows up as a crash in whatever subsystem happened to touch it. The table never
    ///     dereferences what it stores, so the pointers here are plain allocations - unique, real
    ///     addresses that cannot alias anything SDL handed out while a test is holding one.
    ///     <para>
    ///         Nothing here calls <see cref="HandleTable.Reset" />: the table is process-global and the
    ///         SDL-backed suites share it, so slot counts are asserted as deltas and never as absolutes.
    ///     </para>
    /// </remarks>
    [Collection(SdlCollection.Name)]
    public sealed class HandleTableTests : IDisposable {
        /// <summary>Two distinct unmanaged types, so the per-type tag is actually exercised.</summary>
        private struct ProbeA {
            public int Value;
        }

        private struct ProbeB {
            public int Value;
        }

        private readonly List<nint> _allocations = new List<nint>();

        /// <summary>A real, unique address the table can intern. Never read, never written.</summary>
        private NativePtr<ProbeA> Fake() {
            nint pointer = Marshal.AllocHGlobal(1);
            _allocations.Add(pointer);
            return new NativePtr<ProbeA>(pointer);
        }

        private NativePtr<ProbeB> FakeB() {
            nint pointer = Marshal.AllocHGlobal(1);
            _allocations.Add(pointer);
            return new NativePtr<ProbeB>(pointer);
        }

        public void Dispose() {
            foreach (nint pointer in _allocations) {
                Marshal.FreeHGlobal(pointer);
            }
        }

        // ------------------------------------------------------------------ the id itself

        [Fact]
        public void AnAcquiredHandle_ResolvesBackToThePointerItWasGiven() {
            NativePtr<ProbeA> pointer = Fake();

            HandleId<ProbeA> id = HandleTable.Acquire(pointer, HandleKind.Owned);

            Assert.False(id.IsDefault);
            Assert.False(id.IsView);
            Assert.Equal(pointer.Ptr, HandleTable.Resolve(id).Ptr);
            Assert.True(HandleTable.IsLive(id));

            HandleTable.Release(id, out _, out _);
        }

        [Fact]
        public void LiveGenerationsStartAtOne_SoTheZeroedIdCanNeverAddressSlotZero() {
            HandleId<ProbeA> id = HandleTable.Acquire(Fake(), HandleKind.Owned);

            Assert.True(id.Generation >= 1);

            HandleId<ProbeA> zero = default;
            Assert.True(zero.IsDefault);
            Assert.Equal(0, zero.Slot);
            Assert.Equal(0u, zero.Generation);
            Assert.False(HandleTable.IsLive(zero));
            Assert.Equal(0, HandleTable.PointerOrZero(zero));
            Assert.Throws<ObjectDisposedException>(() => HandleTable.Resolve(zero));

            HandleTable.Release(id, out _, out _);
        }

        [Fact]
        public void ANullPointer_YieldsTheDefaultHandleRatherThanASlot() {
            Assert.True(HandleTable.Acquire(NativePtr<ProbeA>.Zero, HandleKind.Owned).IsDefault);
            Assert.True(HandleTable.AcquireShared(NativePtr<ProbeA>.Zero).IsDefault);
        }

        [Fact]
        public void TheSlotAndGenerationInTheId_MatchWhatDescribePrints() {
            HandleId<ProbeA> id = HandleTable.Acquire(Fake(), HandleKind.Owned);

            Assert.Equal($"#{id.Slot}.{id.Generation}", id.ToString());
            Assert.Equal($"#{id.Slot}.{id.Generation}", HandleTable.Describe(id.Value));

            HandleTable.Release(id, out _, out _);
        }

        // ------------------------------------------------------------------ views

        [Fact]
        public void ABorrowedAcquisitionOfAnInternedPointer_IsAViewOfTheSameSlot() {
            NativePtr<ProbeA> pointer = Fake();
            HandleId<ProbeA> owned = HandleTable.Acquire(pointer, HandleKind.Owned);

            HandleId<ProbeA> view = HandleTable.Acquire(pointer, HandleKind.Borrowed);

            Assert.True(view.IsView);
            Assert.Equal(owned.Slot, view.Slot);
            Assert.Equal(owned.Generation, view.Generation);
            Assert.Equal($"#{view.Slot}.{view.Generation}&", view.ToString());

            HandleTable.Release(owned, out _, out _);
        }

        [Fact]
        public void AViewAndTheHandleItCameFrom_AreOneIdentity() {
            NativePtr<ProbeA> pointer = Fake();
            HandleId<ProbeA> owned = HandleTable.Acquire(pointer, HandleKind.Owned);
            HandleId<ProbeA> view = HandleTable.Acquire(pointer, HandleKind.Borrowed);

            // Only the view bit differs, and the view bit says who releases, not what is addressed.
            Assert.NotEqual(owned.Value, view.Value);
            Assert.True(owned == view);
            Assert.Equal(owned.GetHashCode(), view.GetHashCode());

            HandleTable.Release(owned, out _, out _);
        }

        [Fact]
        public void AViewReleasesNothing_AndLeavesTheResourceForItsRealOwner() {
            NativePtr<ProbeA> pointer = Fake();
            HandleId<ProbeA> owned = HandleTable.Acquire(pointer, HandleKind.Owned);
            HandleId<ProbeA> view = HandleTable.Acquire(pointer, HandleKind.Borrowed);

            Assert.False(HandleTable.Release(view, out NativePtr<ProbeA> nothing, out bool ownedByView));
            Assert.True(nothing.IsNull);
            Assert.False(ownedByView);
            Assert.True(HandleTable.IsLive(owned));

            Assert.True(HandleTable.Release(owned, out NativePtr<ProbeA> handed, out bool ownsHandle));
            Assert.Equal(pointer.Ptr, handed.Ptr);
            Assert.True(ownsHandle);

            // The view was never a second reference, so it dies with the slot.
            Assert.False(HandleTable.IsLive(view));
        }

        [Fact]
        public void AnOwnedAcquisitionOfAnInternedPointer_RetiresTheOldSlot() {
            // malloc reuses addresses. If SDL hands back a pointer we already know as owned, the
            // resource behind the old id was freed - the id has to stop resolving.
            NativePtr<ProbeA> pointer = Fake();
            HandleId<ProbeA> first = HandleTable.Acquire(pointer, HandleKind.Owned);

            HandleId<ProbeA> second = HandleTable.Acquire(pointer, HandleKind.Owned);

            Assert.False(second.IsView);
            Assert.NotEqual(first.Value, second.Value);
            Assert.False(HandleTable.IsLive(first));
            Assert.True(HandleTable.IsLive(second));

            // The old handle no longer hands anything back, so nothing is freed twice.
            Assert.False(HandleTable.Release(first, out _, out _));
            Assert.True(HandleTable.Release(second, out _, out _));
        }

        [Fact]
        public void ABorrowedAcquisitionWhoseOwnerIsGone_StartsAFreshSlotInsteadOfAView() {
            HandleId<ProbeB> owner = HandleTable.Acquire(FakeB(), HandleKind.Owned);
            NativePtr<ProbeA> pointer = Fake();
            HandleId<ProbeA> stale = HandleTable.Acquire(pointer, HandleKind.Borrowed, owner.AsOwner);

            HandleTable.Release(owner, out _, out _);
            Assert.False(HandleTable.IsLive(stale));

            HandleId<ProbeA> fresh = HandleTable.Acquire(pointer, HandleKind.Borrowed);

            Assert.False(fresh.IsView);
            Assert.True(HandleTable.IsLive(fresh));
            Assert.False(HandleTable.IsLive(stale));

            HandleTable.Release(fresh, out _, out _);
        }

        // ------------------------------------------------------------------ reference counts

        [Fact]
        public void AcquireShared_ReusesTheSlot_AndOnlyTheLastReleaseHandsThePointerBack() {
            NativePtr<ProbeA> pointer = Fake();

            HandleId<ProbeA> first = HandleTable.AcquireShared(pointer);
            HandleId<ProbeA> second = HandleTable.AcquireShared(pointer);

            // Same slot, same generation, and neither is a view - n acquisitions, n releases.
            Assert.Equal(first.Value, second.Value);
            Assert.False(second.IsView);

            Assert.False(HandleTable.Release(first, out _, out _));
            Assert.True(HandleTable.IsLive(second));

            Assert.True(HandleTable.Release(second, out NativePtr<ProbeA> handed, out _));
            Assert.Equal(pointer.Ptr, handed.Ptr);
            Assert.False(HandleTable.IsLive(first));
        }

        [Fact]
        public void AddRef_OnAStaleHandle_TakesNothing() {
            HandleId<ProbeA> id = HandleTable.Acquire(Fake(), HandleKind.Owned);
            HandleTable.Release(id, out _, out _);

            Assert.False(HandleTable.AddRef(id));
            Assert.False(HandleTable.AddRef(default(HandleId<ProbeA>)));
        }

        [Fact]
        public void Invalidate_RetiresTheSlot_HoweverManyReferencesAreOutstanding() {
            NativePtr<ProbeA> pointer = Fake();
            HandleId<ProbeA> id = HandleTable.AcquireShared(pointer);
            HandleTable.AcquireShared(pointer);
            HandleTable.AcquireShared(pointer);

            // SDL reclaimed the resource behind our back; the count is no longer anybody's business.
            Assert.True(HandleTable.Invalidate(id));

            Assert.False(HandleTable.IsLive(id));
            Assert.False(HandleTable.Release(id, out _, out _));
            Assert.False(HandleTable.Invalidate(id));
        }

        // ------------------------------------------------------------------ owner chains

        [Fact]
        public void AChildStopsResolving_TheMomentItsOwnerIsReleased() {
            HandleId<ProbeB> parent = HandleTable.Acquire(FakeB(), HandleKind.Owned);
            HandleId<ProbeA> child = HandleTable.Acquire(Fake(), HandleKind.Owned, parent.AsOwner);

            Assert.True(HandleTable.IsLive(child));

            HandleTable.Release(parent, out _, out _);

            // Nothing was propagated - the parent's generation moved on and the child's owner link
            // no longer matches.
            Assert.False(HandleTable.IsLive(child));
            Assert.Throws<ObjectDisposedException>(() => HandleTable.Resolve(child));

            // ... and disposing the child afterwards is a no-op, not a double free.
            Assert.False(HandleTable.Release(child, out _, out _));
        }

        [Fact]
        public void AViewIsAsGoodAnOwnerAsTheHandleItCameFrom() {
            NativePtr<ProbeB> pointer = FakeB();
            HandleId<ProbeB> parent = HandleTable.Acquire(pointer, HandleKind.Owned);
            HandleId<ProbeB> view = HandleTable.Acquire(pointer, HandleKind.Borrowed);

            Assert.Equal(parent.AsOwner, view.AsOwner);

            HandleId<ProbeA> child = HandleTable.Acquire(Fake(), HandleKind.Owned, view.AsOwner);
            Assert.True(HandleTable.IsLive(child));

            HandleTable.Release(parent, out _, out _);
            Assert.False(HandleTable.IsLive(child));
        }

        [Fact]
        public void ResolveReportsTheOwnersPointer_WhichIsWhatAGpuResourceIsFreedAgainst() {
            NativePtr<ProbeB> device = FakeB();
            HandleId<ProbeB> parent = HandleTable.Acquire(device, HandleKind.Owned);
            HandleId<ProbeA> child = HandleTable.Acquire(Fake(), HandleKind.Owned, parent.AsOwner);

            HandleTable.Resolve(child, out nint owner);
            Assert.Equal(device.Ptr, owner);

            // Release hands the owner out too, so SDL_ReleaseGPUX(device, resource) still has a device
            // after the wrapper stopped carrying one.
            Assert.True(HandleTable.Release(child, out _, out _, out nint ownerOnRelease));
            Assert.Equal(device.Ptr, ownerOnRelease);

            HandleTable.Release(parent, out _, out _);
        }

        [Fact]
        public void AChainNineDeep_StillResolves() {
            HandleId<ProbeA>[] chain = BuildChain(9);

            Assert.True(HandleTable.IsLive(chain[8]));

            ReleaseChain(chain);
        }

        [Fact]
        public void AChainTenDeep_IsReportedAsStaleAlthoughEveryLinkIsAlive() {
            // MaxOwnerDepth is 8 ancestors, and going past it is not diagnosed anywhere: the resolve
            // simply fails, so a perfectly live handle throws ObjectDisposedException. Nothing in the
            // library builds a chain this deep today (Window > Renderer > Texture is three), and this
            // test is here so that adding a level that does gets caught.
            HandleId<ProbeA>[] chain = BuildChain(10);

            Assert.True(HandleTable.IsLive(chain[8]));
            Assert.False(HandleTable.IsLive(chain[9]));

            ReleaseChain(chain);
        }

        [Fact]
        public void ReleasingTheRoot_TakesAWholeChainWithIt() {
            HandleId<ProbeA>[] chain = BuildChain(6);

            HandleTable.Release(chain[0], out _, out _);

            for (int level = 1; level < chain.Length; level++) {
                Assert.False(HandleTable.IsLive(chain[level]));
            }
        }

        [Fact]
        public void ASlotMarkedAsSurvivingItsOwner_IsStillReleasableOnceTheOwnerIsGone() {
            // What a renderer needs: SDL_DestroyWindow stops it working but leaves the allocation, so
            // the handle has to be dead to every reader and alive to exactly one Dispose.
            NativePtr<ProbeA> pointer = Fake();
            HandleId<ProbeB> owner = HandleTable.Acquire(FakeB(), HandleKind.Owned);
            HandleId<ProbeA> child = HandleTable.Acquire(pointer, HandleKind.Owned, owner.AsOwner,
                survivesOwner: true);

            HandleTable.Release(owner, out _, out _);

            // Dead for use ...
            Assert.False(HandleTable.IsLive(child));
            Assert.Throws<ObjectDisposedException>(() => HandleTable.Resolve(child));
            Assert.Equal(0, HandleTable.PointerOrZero(child));

            // ... and no new references may be taken against it either.
            Assert.False(HandleTable.AddRef(child));

            // ... but still ours to hand back, once.
            Assert.True(HandleTable.Release(child, out NativePtr<ProbeA> handed, out bool owned));
            Assert.Equal(pointer.Ptr, handed.Ptr);
            Assert.True(owned);

            Assert.False(HandleTable.Release(child, out _, out _));

            // And that release is a real retire, so the slot and its address come back.
            Assert.False(HandleTable.IsInterned(pointer.Ptr));
        }

        [Fact]
        public void ASlotThatSurvivesItsOwner_StaysCountedAsALeakUntilItIsReleased() {
            int before = HandleTable.CountLeaks();

            HandleId<ProbeB> owner = HandleTable.Acquire(FakeB(), HandleKind.Owned);
            HandleId<ProbeA> survives = HandleTable.Acquire(Fake(), HandleKind.Owned, owner.AsOwner,
                survivesOwner: true);
            HandleId<ProbeA> ordinary = HandleTable.Acquire(Fake(), HandleKind.Owned, owner.AsOwner);

            Assert.Equal(before + 3, HandleTable.CountLeaks());

            HandleTable.Release(owner, out _, out _);

            // The ordinary child went with its owner and is nobody's leak; the other one is still owed
            // a release and has to say so, or the one case that can leak is the one nothing reports.
            Assert.Equal(before + 1, HandleTable.CountLeaks());

            HandleTable.Release(survives, out _, out _);
            Assert.Equal(before, HandleTable.CountLeaks());
            Assert.False(HandleTable.IsLive(ordinary));
        }

        // ------------------------------------------------------------------ bulk queries

        [Fact]
        public void InvalidateOwnedBy_RetiresTheMatchingTypeOnly_AndOnlyDirectChildren() {
            HandleId<ProbeB> owner = HandleTable.Acquire(FakeB(), HandleKind.Owned);
            HandleId<ProbeA> childA = HandleTable.Acquire(Fake(), HandleKind.Owned, owner.AsOwner);
            HandleId<ProbeA> childB = HandleTable.Acquire(Fake(), HandleKind.Owned, owner.AsOwner);
            HandleId<ProbeB> otherType = HandleTable.Acquire(FakeB(), HandleKind.Owned, owner.AsOwner);
            HandleId<ProbeA> grandchild = HandleTable.Acquire(Fake(), HandleKind.Owned, childA.AsOwner);

            int retired = HandleTable.InvalidateOwnedBy<ProbeA>(owner.AsOwner);

            Assert.Equal(2, retired);
            Assert.False(HandleTable.IsLive(childA));
            Assert.False(HandleTable.IsLive(childB));
            Assert.True(HandleTable.IsLive(otherType));

            // The grandchild was never enumerated - it went stale because its own owner did.
            Assert.False(HandleTable.IsLive(grandchild));

            Assert.Equal(0, HandleTable.InvalidateOwnedBy<ProbeA>(OwnerId.None));

            HandleTable.Release(owner, out _, out _);
        }

        [Fact]
        public void FindOwned_ReportsTheLiveChildrenOfAnOwner_WithTheirType() {
            HandleId<ProbeB> owner = HandleTable.Acquire(FakeB(), HandleKind.Owned);
            HandleId<ProbeA> first = HandleTable.Acquire(Fake(), HandleKind.Owned, owner.AsOwner);
            HandleId<ProbeA> second = HandleTable.Acquire(Fake(), HandleKind.Owned, owner.AsOwner);

            Span<HandleTable.OwnedEntry> found = stackalloc HandleTable.OwnedEntry[8];
            int count = HandleTable.FindOwned(owner.AsOwner, found);

            Assert.Equal(2, count);
            for (int i = 0; i < count; i++) {
                Assert.Equal(HandleTable.TagOf<ProbeA>(), found[i].Tag);
            }

            long[] ids = [found[0].Id, found[1].Id];
            Assert.Contains(first.Value, ids);
            Assert.Contains(second.Value, ids);

            // The destination bounds the answer rather than the other way round.
            Span<HandleTable.OwnedEntry> one = stackalloc HandleTable.OwnedEntry[1];
            Assert.Equal(1, HandleTable.FindOwned(owner.AsOwner, one));

            HandleTable.Release(owner, out _, out _);

            // Nothing hangs off an owner that is gone.
            Assert.Equal(0, HandleTable.FindOwned(owner.AsOwner, found));
            Assert.Equal(0, HandleTable.FindOwned(OwnerId.None, found));
        }

        [Fact]
        public void IsInterned_AnswersForTheLifetimeOfTheSlotAndNoLonger() {
            NativePtr<ProbeA> pointer = Fake();

            // Deliberately no assertion that a fresh allocation is not interned yet. A slot that went
            // stale through its owner chain is never retired, so its address stays in the intern map
            // for good - and a later malloc can hand that very address back. Acquire copes (the dead
            // owner chain makes it retire the squatter and take a fresh slot), which is exactly what
            // the next line goes through.
            HandleId<ProbeA> id = HandleTable.Acquire(pointer, HandleKind.Owned);
            Assert.True(HandleTable.IsInterned(pointer.Ptr));

            HandleTable.Release(id, out _, out _);
            Assert.False(HandleTable.IsInterned(pointer.Ptr));
            Assert.False(HandleTable.IsInterned(0));
        }

        [Fact]
        public void ASlotThatDiedWithItsOwner_IsReclaimedRatherThanLost() {
            // Nobody retires a child that went stale through its owner: Release refuses a dead owner
            // chain, so the slot would sit there holding a pointer no reader may follow and squatting
            // its address in the intern map, for the life of the process.
            //
            // Retiring it the moment the owner dies would make teardown walk the table, so the table
            // takes it back later instead - when it would otherwise have to grow. Until then the slot
            // is merely stale, which it would have been either way.
            NativePtr<ProbeA> childPointer = Fake();

            HandleId<ProbeB> owner = HandleTable.Acquire(FakeB(), HandleKind.Owned);
            HandleId<ProbeA> child = HandleTable.Acquire(childPointer, HandleKind.Owned, owner.AsOwner);

            int leaksBefore = HandleTable.CountLeaks();
            HandleTable.Release(owner, out _, out _);

            Assert.False(HandleTable.IsLive(child));
            Assert.Equal(leaksBefore - 2, HandleTable.CountLeaks());
            Assert.False(HandleTable.Release(child, out _, out _));

            // Churn enough to make the table want a slot it has not got, which is where the sweep runs.
            ChurnUntilTheTableReachesForNewSlots();

            Assert.False(HandleTable.IsInterned(childPointer.Ptr));
            Assert.False(HandleTable.IsLive(child));
        }

        [Fact]
        public void RepeatedlyBuildingAndDroppingATree_DoesNotGrowTheTable() {
            // The shape that used to grow without bound: an owner with children, the owner disposed and
            // the children left to die with it. A game reloading a level does this every time.
            ChurnUntilTheTableReachesForNewSlots();
            int before = HandleTable.SlotsUsed;

            for (int round = 0; round < 200; round++) {
                HandleId<ProbeB> owner = HandleTable.Acquire(FakeB(), HandleKind.Owned);
                for (int child = 0; child < 8; child++) {
                    HandleTable.Acquire(Fake(), HandleKind.Owned, owner.AsOwner);
                }

                HandleTable.Release(owner, out _, out _);
            }

            // 1800 handles went through the table. Without the sweep the high-water mark would have
            // gone up by 1600 of them.
            Assert.InRange(HandleTable.SlotsUsed - before, 0, 64);
        }

        [Fact]
        public void TheSweepLeavesAliveChildrenAndUnreleasedSurvivorsAlone() {
            HandleId<ProbeB> livingOwner = HandleTable.Acquire(FakeB(), HandleKind.Owned);
            NativePtr<ProbeA> livingPointer = Fake();
            HandleId<ProbeA> living = HandleTable.Acquire(livingPointer, HandleKind.Owned, livingOwner.AsOwner);

            HandleId<ProbeB> deadOwner = HandleTable.Acquire(FakeB(), HandleKind.Owned);
            NativePtr<ProbeA> survivorPointer = Fake();
            HandleId<ProbeA> survivor = HandleTable.Acquire(survivorPointer, HandleKind.Owned,
                deadOwner.AsOwner, survivesOwner: true);

            HandleTable.Release(deadOwner, out _, out _);
            ChurnUntilTheTableReachesForNewSlots();

            // A child whose owner is still there is nobody's orphan.
            Assert.True(HandleTable.IsLive(living));
            Assert.True(HandleTable.IsInterned(livingPointer.Ptr));

            // And one that still owes SDL a call must not be swept, or a real leak would stop being
            // reported and its Dispose would stop reaching SDL.
            Assert.True(HandleTable.IsInterned(survivorPointer.Ptr));
            Assert.True(HandleTable.Release(survivor, out NativePtr<ProbeA> handed, out _));
            Assert.Equal(survivorPointer.Ptr, handed.Ptr);

            HandleTable.Release(living, out _, out _);
            HandleTable.Release(livingOwner, out _, out _);
        }

        /// <summary>
        ///     Drives the table to the point where it reaches for slots it has not got, which is where
        ///     it reclaims orphans instead of growing, then gives everything back.
        /// </summary>
        /// <remarks>
        ///     Holding them all at once is the point. Taking and returning one slot in a loop just pops
        ///     the same slot off the free stack every time and never reaches the path that sweeps. The
        ///     count is <see cref="HandleTable.SlotsUsed" /> plus a margin because at most that many
        ///     slots can be sitting on the free stack, and it is also comfortably past the sweep's
        ///     amortisation guard.
        /// </remarks>
        private void ChurnUntilTheTableReachesForNewSlots() {
            int budget = HandleTable.SlotsUsed + 64;
            HandleId<ProbeA>[] held = new HandleId<ProbeA>[budget];

            for (int i = 0; i < budget; i++) {
                held[i] = HandleTable.Acquire(Fake(), HandleKind.Owned);
            }

            foreach (HandleId<ProbeA> id in held) {
                HandleTable.Release(id, out _, out _);
            }
        }

        // ------------------------------------------------------------------ slots and leaks

        [Fact]
        public void ASlotComesBackWithABumpedGeneration_SoTheOldIdStaysStaleForever() {
            const int Batch = 64;

            HandleId<ProbeA>[] first = new HandleId<ProbeA>[Batch];
            for (int i = 0; i < Batch; i++) {
                first[i] = HandleTable.Acquire(Fake(), HandleKind.Owned);
            }

            Dictionary<int, uint> retired = new Dictionary<int, uint>();
            for (int i = 0; i < Batch; i++) {
                retired[first[i].Slot] = first[i].Generation;
                HandleTable.Release(first[i], out _, out _);
            }

            HandleId<ProbeA>[] second = new HandleId<ProbeA>[Batch];
            for (int i = 0; i < Batch; i++) {
                second[i] = HandleTable.Acquire(Fake(), HandleKind.Owned);
            }

            // The table is process-global and other test classes hold handles in it, so which slots
            // come back is not ours to predict - but every one that does has to have moved on by
            // exactly one generation, or an id from the first batch would address the second.
            int reused = 0;
            foreach (HandleId<ProbeA> id in second) {
                if (!retired.TryGetValue(id.Slot, out uint generation)) continue;
                Assert.Equal(generation + 1, id.Generation);
                reused++;
            }

            Assert.True(reused > 0, "no slot was recycled, so nothing about recycling was tested");
            Assert.All(first, id => Assert.False(HandleTable.IsLive(id)));
            Assert.All(second, id => Assert.True(HandleTable.IsLive(id)));

            foreach (HandleId<ProbeA> id in second) {
                HandleTable.Release(id, out _, out _);
            }
        }

        [Fact]
        public void AcquireAndReleaseInALoop_DoesNotGrowTheTable() {
            // Warm the free stack so the first iteration is not the one that grows the table.
            HandleTable.Release(HandleTable.Acquire(Fake(), HandleKind.Owned), out _, out _);

            int before = HandleTable.SlotsUsed;

            NativePtr<ProbeA> pointer = Fake();
            for (int i = 0; i < 500; i++) {
                HandleId<ProbeA> id = HandleTable.Acquire(pointer, HandleKind.Owned);
                HandleTable.Release(id, out _, out _);
            }

            // Other classes may take slots of their own while this runs; what must not happen is 500
            // iterations leaving 500 slots behind.
            Assert.InRange(HandleTable.SlotsUsed - before, 0, 16);
        }

        [Fact]
        public void TheTableGrowsPastOneSegment_WithoutLosingAnythingInTheOlderOnes() {
            const int Count = 1100; // one segment is 1024 slots

            HandleId<ProbeA>[] ids = new HandleId<ProbeA>[Count];
            nint[] pointers = new nint[Count];

            for (int i = 0; i < Count; i++) {
                NativePtr<ProbeA> pointer = Fake();
                pointers[i] = pointer.Ptr;
                ids[i] = HandleTable.Acquire(pointer, HandleKind.Owned);
            }

            for (int i = 0; i < Count; i++) {
                Assert.Equal(pointers[i], HandleTable.PointerOrZero(ids[i]));
            }

            for (int i = 0; i < Count; i++) {
                HandleTable.Release(ids[i], out _, out _);
            }
        }

        [Fact]
        public void OnlyOwnedSlotsWithALiveOwnerChain_CountAsLeaks() {
            int before = HandleTable.CountLeaks();

            HandleId<ProbeA> leaked = HandleTable.Acquire(Fake(), HandleKind.Owned);
            Assert.Equal(before + 1, HandleTable.CountLeaks());

            // SDL frees it: not ours to leak.
            HandleId<ProbeA> borrowed = HandleTable.Acquire(Fake(), HandleKind.Borrowed);
            Assert.Equal(before + 1, HandleTable.CountLeaks());

            HandleTable.Release(leaked, out _, out _);
            HandleTable.Release(borrowed, out _, out _);
            Assert.Equal(before, HandleTable.CountLeaks());
        }

        [Fact]
        public void AChildOfADeadOwner_IsNotCountedAsALeak_BecauseSdlAlreadyTookIt() {
            int before = HandleTable.CountLeaks();

            HandleId<ProbeB> owner = HandleTable.Acquire(FakeB(), HandleKind.Owned);
            HandleTable.Acquire(Fake(), HandleKind.Owned, owner.AsOwner);
            Assert.Equal(before + 2, HandleTable.CountLeaks());

            HandleTable.Release(owner, out _, out _);

            // The child was never disposed, but SDL destroyed it with its owner, so there is nothing
            // left for the caller to have leaked.
            Assert.Equal(before, HandleTable.CountLeaks());
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>A root plus <paramref name="levels" /> - 1 descendants, each owned by the one above.</summary>
        private HandleId<ProbeA>[] BuildChain(int levels) {
            HandleId<ProbeA>[] chain = new HandleId<ProbeA>[levels];
            chain[0] = HandleTable.Acquire(Fake(), HandleKind.Owned);

            for (int level = 1; level < levels; level++) {
                chain[level] = HandleTable.Acquire(Fake(), HandleKind.Owned, chain[level - 1].AsOwner);
            }

            return chain;
        }

        private static void ReleaseChain(HandleId<ProbeA>[] chain) {
            for (int level = chain.Length - 1; level >= 0; level--) {
                HandleTable.Release(chain[level], out _, out _);
            }
        }
    }
}

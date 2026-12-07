// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System.Runtime.CompilerServices;
using CSDL;
using CSDL.Video;
using CSDL3.Tests.TestSupport;
using Assert = Xunit.Assert;

namespace CSDL3.Tests.Video {
    /// <summary>
    ///     The ownership chain, against a live SDL.
    /// </summary>
    /// <remarks>
    ///     Every wrapper here is a value type, and the thing that makes that safe is that none of them
    ///     carries its own liveness: a handle is live while its own slot in <see cref="HandleTable" />
    ///     matches <em>and</em> every slot up its owner chain does. So these tests are mostly about
    ///     copies - a texture in a list, in a dictionary, behind an interface, captured by a lambda,
    ///     handed to another thread - all having to go stale at the same instant SDL destroys something
    ///     above them, without anybody having registered them anywhere.
    ///     <para>
    ///         Windows are created hidden. None of this needs pixels on a screen, and a test run should
    ///         not flash a few hundred windows at whoever is watching.
    ///     </para>
    /// </remarks>
    [Collection(SdlCollection.Name)]
    public sealed class HandleLineageTests {
        private const WindowFlags Hidden = WindowFlags.Hidden;
        private const PixelFormat Format = PixelFormat.Argb8888;

        // ------------------------------------------------------------------ the chain itself

        [Fact]
        public void DisposingAWindow_TakesItsRendererAndEveryTextureWithIt() {
            using Window window = new Window("lineage/root", 64, 48, Hidden);
            Renderer renderer = new Renderer(window);
            Texture[] textures = CreateTextures(renderer, 64);

            Assert.True(renderer.IsValid);
            Assert.All(textures, texture => Assert.True(texture.IsValid));

            window.Dispose();

            Assert.False(window.IsValid);
            Assert.False(renderer.IsValid);
            Assert.All(textures, texture => Assert.False(texture.IsValid));
        }

        [Fact]
        public void DisposingARenderer_TakesItsTexturesButLeavesTheWindowAlone() {
            using Window window = new Window("lineage/renderer-only", 64, 48, Hidden);
            Renderer renderer = new Renderer(window);
            Texture[] textures = CreateTextures(renderer, 32);

            renderer.Dispose();

            Assert.False(renderer.IsValid);
            Assert.All(textures, texture => Assert.False(texture.IsValid));
            Assert.True(window.IsValid);
            Assert.Equal(new Point(64, 48), window.Size);
        }

        [Fact]
        public void DisposingOneTexture_LeavesItsSiblingsAndItsRendererAlone() {
            using Window window = new Window("lineage/sibling", 64, 48, Hidden);
            using Renderer renderer = new Renderer(window);
            Texture[] textures = CreateTextures(renderer, 8);

            textures[3].Dispose();

            Assert.False(textures[3].IsValid);
            Assert.True(renderer.IsValid);
            for (int i = 0; i < textures.Length; i++) {
                if (i == 3) continue;
                Assert.True(textures[i].IsValid, $"texture {i} should have survived its sibling");
            }

            DisposeAll(textures);
        }

        [Fact]
        public void APopupWindow_DiesWithTheWindowItWasOpenedAgainst() {
            using Window parent = new Window("lineage/popup-parent", 128, 96, Hidden);
            // SDL insists a popup declares what kind of popup it is.
            Window popup = new Window(parent, 8, 8, 32, 24, Hidden | WindowFlags.PopupMenu);
            Renderer popupRenderer = new Renderer(popup);
            Texture popupTexture = popupRenderer.CreateTexture(Format, TextureAccess.Streaming, 4, 4);

            Assert.True(popup.IsValid);
            Assert.True(popupTexture.IsValid);

            parent.Dispose();

            // Three levels below the window that was destroyed, and none of them was ever registered.
            Assert.False(popup.IsValid);
            Assert.False(popupRenderer.IsValid);
            Assert.False(popupTexture.IsValid);
        }

        [Fact]
        public void ASoftwareRenderer_DiesWithTheSurfaceItDrawsInto() {
            Surface canvas = new Surface(32, 32, Format);
            Renderer software = new Renderer(canvas);
            Texture texture = software.CreateTexture(Format, TextureAccess.Streaming, 8, 8);

            Assert.True(software.IsValid);

            canvas.Dispose();

            Assert.False(software.IsValid);
            Assert.False(texture.IsValid);
        }

        [Fact]
        public void CreateWindowAndRenderer_LinksTheRendererToTheWindowItHandsBack() {
            Window.CreateWindowAndRenderer("lineage/pair", 48, 32, Hidden, out Window window, out Renderer renderer);

            Assert.True(renderer.IsValid);
            Assert.Equal(window.Id, renderer.GetWindow().Id);

            window.Dispose();

            Assert.False(renderer.IsValid);
            renderer.Dispose(); // the `using` a caller would write must stay harmless
        }

        [Fact]
        public void TheChainIsWalkedFully_NotJustOneLevel() {
            using Window window = new Window("lineage/depth", 64, 48, Hidden);
            Renderer renderer = new Renderer(window);
            Texture texture = renderer.CreateTexture(Format, TextureAccess.Target, 16, 16);

            // Killing the middle of the chain has to reach the bottom of it.
            renderer.Dispose();
            Assert.False(texture.IsValid);
        }

        // ------------------------------------------------------------------ copies

        [Fact]
        public void EveryCopyOfAHandle_GoesStaleAtTheSameInstant() {
            using Window window = new Window("lineage/copies", 64, 48, Hidden);
            Renderer renderer = new Renderer(window);
            Texture original = renderer.CreateTexture(Format, TextureAccess.Streaming, 8, 8);

            // The shapes a handle actually ends up in, in a real program.
            Texture byValue = PassedByValue(original);
            List<Texture> inAList = new List<Texture> { original };
            Dictionary<string, Texture> inADictionary = new Dictionary<string, Texture> { ["atlas"] = original };
            Texture[] inAnArray = { original };
            Func<Texture> captured = () => original;
            INativeHandle boxed = original;
            Texture inADefault = original;

            renderer.Dispose();

            Assert.False(original.IsValid);
            Assert.False(byValue.IsValid);
            Assert.False(inAList[0].IsValid);
            Assert.False(inADictionary["atlas"].IsValid);
            Assert.False(inAnArray[0].IsValid);
            Assert.False(captured().IsValid);
            Assert.False(boxed.IsValid);
            Assert.False(inADefault.IsValid);
        }

        [Fact]
        public void ACopyThatOutlivesItsOwner_ThrowsInsteadOfHandingSdlAFreedPointer() {
            Texture escaped;
            using (Window window = new Window("lineage/escape", 64, 48, Hidden)) {
                using Renderer renderer = new Renderer(window);
                escaped = renderer.CreateTexture(Format, TextureAccess.Streaming, 8, 8);
            }

            Assert.False(escaped.IsValid);
            Assert.Equal(0, escaped.NativePointer);
            Assert.Throws<ObjectDisposedException>(() => escaped.Size);
        }

        [Fact]
        public void DisposingACopy_IsSafeHoweverManyTimesAndInWhateverOrder() {
            using Window window = new Window("lineage/idempotent", 64, 48, Hidden);
            using Renderer renderer = new Renderer(window);
            Texture texture = renderer.CreateTexture(Format, TextureAccess.Streaming, 8, 8);
            Texture copy = texture;

            texture.Dispose();
            copy.Dispose();    // the same resource, through a different value - must not double free
            texture.Dispose();
            copy.Dispose();

            Assert.False(texture.IsValid);
            Assert.False(copy.IsValid);
        }

        // ------------------------------------------------------------------ views

        [Fact]
        public void AViewHandedOutByGetTarget_CannotDestroyTheTextureItsCallerStillHolds() {
            using Window window = new Window("lineage/view-target", 64, 48, Hidden);
            using Renderer renderer = new Renderer(window);
            using Texture target = renderer.CreateTexture(Format, TextureAccess.Target, 16, 16);

            Assert.True(renderer.SetTarget(target), Error.GetError());

            Texture view = renderer.GetTarget();
            Assert.False(view.IsDefault);
            Assert.Equal(target, view);

            // This is the whole point of the view flag: whoever receives a borrowed wrapper may write
            // `using` around it, and that must not free a resource somebody else created.
            view.Dispose();

            Assert.True(target.IsValid);
            Assert.True(renderer.SetTarget(default), Error.GetError());
        }

        [Fact]
        public void AViewOfARenderer_ResolvesAndComparesAsTheRendererItself() {
            using Window window = new Window("lineage/view-renderer", 64, 48, Hidden);
            using Renderer renderer = new Renderer(window);

            Renderer view = Renderer.GetRenderer(window);

            Assert.Equal(renderer, view);
            Assert.Equal(renderer.GetHashCode(), view.GetHashCode());
            Assert.Equal(renderer.NativePointer, view.NativePointer);

            view.Dispose();
            Assert.True(renderer.IsValid);
        }

        [Fact]
        public void AViewGoesStale_WhenTheResourceBehindItIsDestroyed() {
            using Window window = new Window("lineage/view-stale", 64, 48, Hidden);
            Renderer renderer = new Renderer(window);
            Renderer view = Renderer.GetRenderer(window);

            renderer.Dispose();

            Assert.False(view.IsValid);
            Assert.Equal(0, view.NativePointer);
        }

        [Fact]
        public void TwoWrappersReachedByDifferentRoutes_AreOneIdentity() {
            using Window window = new Window("lineage/identity", 64, 48, Hidden);
            using Renderer renderer = new Renderer(window);

            Window fromRenderer = renderer.GetWindow();
            Window fromId = Window.FromID(window.Id);

            Assert.False(fromId.IsDefault);
            Assert.Equal(window, fromRenderer);
            Assert.Equal(window, fromId);
            Assert.Equal(window.GetHashCode(), fromRenderer.GetHashCode());
            Assert.True(window == fromRenderer);
            Assert.False(window != fromRenderer);
        }

        // ------------------------------------------------------------------ many objects at once

        [Fact]
        public void EightIndependentTrees_DoNotDisturbEachOther() {
            const int trees = 8;
            const int texturesPerTree = 25;

            Window[] windows = new Window[trees];
            Renderer[] renderers = new Renderer[trees];
            Texture[][] textures = new Texture[trees][];

            for (int i = 0; i < trees; i++) {
                windows[i] = new Window($"lineage/tree-{i}", 32, 32, Hidden);
                renderers[i] = new Renderer(windows[i]);
                textures[i] = CreateTextures(renderers[i], texturesPerTree);
            }

            try {
                // Take down every other tree and check that the survivors did not notice.
                for (int i = 0; i < trees; i += 2) {
                    windows[i].Dispose();
                }

                for (int i = 0; i < trees; i++) {
                    bool alive = i % 2 == 1;
                    Assert.Equal(alive, windows[i].IsValid);
                    Assert.Equal(alive, renderers[i].IsValid);
                    Assert.All(textures[i], texture => Assert.Equal(alive, texture.IsValid));
                }
            } finally {
                for (int i = 1; i < trees; i += 2) {
                    windows[i].Dispose();
                }
            }
        }

        [Fact]
        public void AThousandTexturesAcrossOneRenderer_AllDieWithIt() {
            const int count = 1000;

            using Window window = new Window("lineage/many", 32, 32, Hidden);
            Renderer renderer = new Renderer(window);
            Texture[] textures = CreateTextures(renderer, count);

            Assert.Equal(count, textures.Count(texture => texture.IsValid));

            renderer.Dispose();

            Assert.Equal(0, textures.Count(texture => texture.IsValid));
        }

        // ------------------------------------------------------------------ the table underneath

        [Fact]
        public void SlotsComeBack_WhenResourcesAreDisposedInALoop() {
            using Window window = new Window("lineage/churn", 32, 32, Hidden);
            using Renderer renderer = new Renderer(window);

            // Warm up, so the measurement is not paying for this test's own first allocations.
            for (int i = 0; i < 16; i++) {
                renderer.CreateTexture(Format, TextureAccess.Streaming, 4, 4).Dispose();
            }

            int slotsBefore = HandleTable.SlotsUsed;

            for (int i = 0; i < 2000; i++) {
                renderer.CreateTexture(Format, TextureAccess.Streaming, 4, 4).Dispose();
            }

            // A create/dispose loop must not grow the table. Slack of a few slots covers anything SDL
            // allocated of its own behind our back during the run.
            Assert.InRange(HandleTable.SlotsUsed - slotsBefore, 0, 8);
        }

        [Fact]
        public void SlotsComeBack_EvenWhenNobodyDisposesTheChildren() {
            // The other half of the same promise, and the one that used to be false. Textures that die
            // with their renderer are never released by anybody - Release refuses a dead owner chain -
            // so nothing retired their slots and the table grew by one per texture, for good. A game
            // reloading a level did this every time.
            using Window window = new Window("lineage/orphan-churn", 32, 32, Hidden);

            for (int warmup = 0; warmup < 2; warmup++) {
                Renderer warm = new Renderer(window);
                CreateTextures(warm, 16);
                warm.Dispose();
            }

            int slotsBefore = HandleTable.SlotsUsed;

            for (int round = 0; round < 100; round++) {
                Renderer renderer = new Renderer(window);
                CreateTextures(renderer, 16);

                // Only the renderer. The sixteen textures are left exactly as a forgetful caller leaves
                // them - SDL frees them here, and the table has to notice that by itself.
                renderer.Dispose();
            }

            // 1700 handles went through the table without a single texture being disposed.
            Assert.InRange(HandleTable.SlotsUsed - slotsBefore, 0, 64);
        }

        [Fact]
        public void ReclaimingASlotDoesNotResurrectTheHandleThatUsedToOwnIt() {
            using Window window = new Window("lineage/orphan-identity", 32, 32, Hidden);
            Renderer renderer = new Renderer(window);
            Texture[] orphans = CreateTextures(renderer, 8);

            renderer.Dispose();
            Assert.All(orphans, texture => Assert.False(texture.IsValid));

            // Take the table past the point where it reclaims their slots, then keep the new occupants
            // alive so the old handles are pointing at live slots of somebody else's.
            using Renderer fresh = new Renderer(window);
            Texture[] newcomers = CreateTextures(fresh, 400);

            Assert.All(newcomers, texture => Assert.True(texture.IsValid));

            // The generation is what keeps them apart: a reclaimed slot comes back one generation on,
            // so no orphan can ever address whatever moved in.
            Assert.All(orphans, texture => Assert.False(texture.IsValid));
            Assert.All(orphans, texture => Assert.Equal(0, texture.NativePointer));
            Assert.All(orphans, texture => Assert.DoesNotContain(texture, newcomers));

            DisposeAll(orphans); // still a no-op, and must not touch a newcomer
            Assert.All(newcomers, texture => Assert.True(texture.IsValid));

            DisposeAll(newcomers);
        }

        [Fact]
        public void ResourcesTakenBySdl_AreNotCountedAsLeaks() {
            int before = HandleTable.CountLeaks();

            Window window = new Window("lineage/leak-accounting", 32, 32, Hidden);
            Renderer renderer = new Renderer(window);
            CreateTextures(renderer, 16);

            // The window, its renderer and sixteen textures: every one of them is ours to free.
            Assert.Equal(before + 18, HandleTable.CountLeaks());

            window.Dispose();

            // SDL freed the sixteen textures on its way out, so counting those would be reporting a
            // leak for memory that is already gone. The renderer is the exception and stays counted:
            // SDL_DestroyWindow only stopped it working, the allocation is still owed a Dispose.
            Assert.Equal(before + 1, HandleTable.CountLeaks());

            renderer.Dispose();
            Assert.Equal(before, HandleTable.CountLeaks());
        }

        [Fact]
        public void ABorrowedHandle_IsNeverCountedAsALeak() {
            int before = HandleTable.CountLeaks();

            using Window window = new Window("lineage/borrowed", 32, 32, Hidden);
            using Renderer renderer = new Renderer(window);
            renderer.GetWindow();          // a view
            Renderer.GetRenderer(window);  // another view

            Assert.Equal(before + 2, HandleTable.CountLeaks()); // the window and the renderer, not the views
        }

        [Fact]
        public void TheReadPathIsLockFree_AndSurvivesBeingHammeredFromEveryThread() {
            using Window window = new Window("lineage/threads", 32, 32, Hidden);
            using Renderer renderer = new Renderer(window);
            Texture[] textures = CreateTextures(renderer, 64);

            try {
                // Resolving walks the owner chain without taking a lock. Reading the same handles from
                // every core at once is the cheap way to notice if that walk is not actually safe.
                Parallel.For(0, 512, iteration => {
                    foreach (Texture texture in textures) {
                        Assert.True(texture.IsValid);
                        Assert.NotEqual(0, texture.NativePointer);
                    }
                });
            } finally {
                DisposeAll(textures);
            }
        }

        [Fact]
        public void ABorrowedChild_GoesStaleWithItsOwner_AndItsDisposeStaysHarmless() {
            // The shape behind the Animation frame bug: SDL lends out a resource it will reclaim
            // itself, so the wrapper is Borrowed - but it still has to name an owner. Without one the
            // slot stays interned and live after SDL frees it, and a surviving copy keeps resolving
            // onto reclaimed memory. With one, the owner's generation does the work.
            Window window = new Window("lineage/borrowed-child", 64, 48, Hidden);
            Surface lent = window.GetWindowSurface();
            if (lent.IsDefault) return; // no surface backend on this driver

            Surface copy = lent;
            Assert.True(copy.IsValid);

            window.Dispose();

            Assert.False(lent.IsValid);
            Assert.False(copy.IsValid);

            // Borrowed: neither handle may reach SDL_DestroySurface.
            lent.Dispose();
            copy.Dispose();
        }

        [Fact]
        public void TheZeroHandleAndADestroyedOne_AreDifferentThings() {
            // What carries the whole "default instead of Nullable" decision: `default` means "no
            // argument", a destroyed handle means "you used something that is gone". Collapsing the
            // two would let a use-after-dispose pass as "caller left the argument out".
            using Window window = new Window("lineage/zero-vs-dead", 64, 48, Hidden);
            using Renderer renderer = new Renderer(window);
            Texture texture = renderer.CreateTexture(Format, TextureAccess.Streaming, 8, 8);

            Assert.True(default(Texture).IsDefault);
            Assert.False(default(Texture).IsValid);

            Assert.False(texture.IsDefault);
            Assert.True(texture.IsValid);

            texture.Dispose();

            // Destroyed is emphatically not default - that is what keeps SetTarget honest.
            Assert.False(texture.IsDefault);
            Assert.False(texture.IsValid);
            Assert.Throws<ObjectDisposedException>(() => renderer.SetTarget(texture));

            // Whereas the zero handle is the documented way to say "draw to the window again".
            Assert.True(renderer.SetTarget(default), Error.GetError());
        }

        // ------------------------------------------------------------------ the zero value

        [Fact]
        public void TheDefaultHandleIsInert_ForEveryWrapperInTheChain() {
            Window window = default;
            Renderer renderer = default;
            Texture texture = default;

            Assert.False(window.IsValid);
            Assert.False(renderer.IsValid);
            Assert.False(texture.IsValid);

            Assert.Equal(0, window.NativePointer);
            Assert.Equal(0, renderer.NativePointer);
            Assert.Equal(0, texture.NativePointer);

            // Must not reach SDL with a null pointer.
            window.Dispose();
            renderer.Dispose();
            texture.Dispose();

            Assert.Throws<ObjectDisposedException>(() => window.Size);
            Assert.Throws<ObjectDisposedException>(() => renderer.Clear());
            Assert.Throws<ObjectDisposedException>(() => texture.Size);
        }

        [Fact]
        public void DefaultHandles_CompareEqualToThemselvesAndToNothingLive() {
            using Window window = new Window("lineage/default-compare", 32, 32, Hidden);

            Assert.Equal(default(Window), default(Window));
            Assert.Equal(default(Texture), default(Texture));
            Assert.NotEqual(default(Window), window);
            Assert.False(default(Window) == window);
        }

        [Fact]
        public void EveryHandleIsStillEightBytes() {
            // The whole point of the value types. A regression here means somebody put state back into
            // a wrapper that has to survive being copied.
            Assert.Equal(sizeof(long), Unsafe.SizeOf<Window>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<Renderer>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<Texture>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<Surface>());
        }

        // ------------------------------------------------------------------ state that is not per handle

        [Fact]
        public void TheClearColourIsPerRenderer_NotPerCopyOfTheHandle() {
            using Window window = new Window("lineage/clear-colour", 32, 32, Hidden);
            using Renderer renderer = new Renderer(window);
            Renderer copy = renderer;

            copy.ClearColor = new Color(7, 11, 13);

            // Set through one value, read through another: there is one renderer underneath them.
            Assert.Equal(new Color(7, 11, 13), renderer.ClearColor);
        }

        [Fact]
        public void WindowFlagsAreReadFromSdl_NotFromACacheInTheHandle() {
            using Window window = new Window("lineage/flags", 64, 48, Hidden | WindowFlags.Resizable);
            Window copy = window;

            Assert.True(copy.Resizable);
            copy.Resizable = false;

            // A cached flags field would have left the original reporting the old value.
            Assert.False(window.Resizable);
            Assert.False(window.Flags.HasFlag(WindowFlags.Resizable));
        }

        [Fact]
        public void AWindowSurface_IsRetiredWhenTheWindowIsResized() {
            using Window window = new Window("lineage/window-surface", 64, 48, Hidden);

            Surface first = window.GetWindowSurface();
            if (first.IsDefault) return; // no surface backend on this driver; nothing to assert

            nint firstPointer = first.NativePointer;
            Assert.True(first.IsValid);

            window.Size = new Point(96, 72);

            // A resize is the one destruction the owner chain cannot see: the window is very much
            // alive, but the surface it lent out is not the current one any more. SetWindowSize
            // retires it deliberately, so every handle to it stops resolving right here.
            Assert.False(first.IsValid);
            Assert.Throws<ObjectDisposedException>(() => first.Width);

            Surface second = window.GetWindowSurface();
            Assert.False(second.IsDefault);
            Assert.True(second.IsValid);

            // SDL is free to hand back the very same address for the replacement - allocators reuse
            // blocks. That must not resurrect the old handle, and this is exactly what the generation
            // counter is for: same pointer, different generation, so `first` stays dead.
            if (second.NativePointer == firstPointer) {
                Assert.False(first.IsValid);
                Assert.NotEqual(first, second);
            }
        }

        [Fact]
        public void AWindowSurface_DiesWithItsWindowWithoutBeingTracked() {
            Window window = new Window("lineage/surface-lifetime", 64, 48, Hidden);
            Surface surface = window.GetWindowSurface();

            window.Dispose();

            if (!surface.IsDefault) {
                Assert.False(surface.IsValid);
                surface.Dispose(); // borrowed: must not reach SDL_DestroySurface
            }
        }

        // ------------------------------------------------------------------ teardown orders

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void BothTeardownOrders_LeaveNothingDangling(bool rendererFirst) {
            Window window = new Window("lineage/order", 64, 48, Hidden);
            Renderer renderer = new Renderer(window);
            Texture[] textures = CreateTextures(renderer, 16);

            if (rendererFirst) {
                DisposeAll(textures);
                renderer.Dispose();
                window.Dispose();
            } else {
                window.Dispose();
                renderer.Dispose(); // already gone with the window
                DisposeAll(textures);
            }

            Assert.False(window.IsValid);
            Assert.False(renderer.IsValid);
            Assert.All(textures, texture => Assert.False(texture.IsValid));
        }

        /// <summary>
        ///     SDL_DestroyWindow calls SDL_DestroyRendererWithoutFreeing: it stops the renderer working
        ///     but deliberately leaves the SDL_Renderer allocation alone, so that an app may destroy the
        ///     two in either order. Only SDL_DestroyRenderer frees it - which is why a renderer is the
        ///     one handle here whose Dispose still has to reach SDL after its owner is gone.
        /// </summary>
        /// <remarks>
        ///     These read SDL's own answer rather than CSDL's: while the object is still registered the
        ///     error names the window, and once it is freed the error is about an invalid parameter.
        /// </remarks>
        [Fact]
        public void DisposingARendererAfterItsWindow_StillReachesSdl() {
            Window window = new Window("lineage/renderer-shell", 64, 48, Hidden);
            Renderer renderer = new Renderer(window);
            NativePtr<CSDL.Opaque.SdlRenderer> raw = new NativePtr<CSDL.Opaque.SdlRenderer>(renderer.NativePointer);

            window.Dispose();

            // Unusable, but not yet freed - SDL still has it.
            Assert.False(renderer.IsValid);
            Assert.Equal("Renderer's window has been destroyed, can't use further", NameError(raw));

            renderer.Dispose();

            // Now it is gone, because Dispose was allowed through despite the dead owner.
            Assert.Equal("Parameter 'renderer' is invalid", NameError(raw));

            // And a second one does nothing at all.
            renderer.Dispose();
        }

        [Fact]
        public void ARendererThatOutlivedItsWindowUndisposed_IsReportedAsALeak() {
            int before = HandleTable.CountLeaks();

            Window window = new Window("lineage/renderer-leak", 64, 48, Hidden);
            Renderer renderer = new Renderer(window);
            window.Dispose();

            // The window took the renderer's contents but not its allocation, so the missing Dispose
            // is a real leak and has to be visible as one - a dead owner chain is not an excuse here.
            Assert.Equal(before + 1, HandleTable.CountLeaks());

            renderer.Dispose();
            Assert.Equal(before, HandleTable.CountLeaks());
        }

        [Fact]
        public void TexturesStillDieWithTheWindow_EvenThoughTheirRendererDoesNot() {
            Window window = new Window("lineage/renderer-children", 64, 48, Hidden);
            Renderer renderer = new Renderer(window);
            Texture[] textures = CreateTextures(renderer, 8);

            window.Dispose();

            // SDL_free'd every one of them on the way out, so no copy may resolve - the renderer being
            // releasable for a moment longer must not keep its children addressable.
            Assert.All(textures, texture => Assert.False(texture.IsValid));
            Assert.All(textures, texture => Assert.Equal(0, texture.NativePointer));
            DisposeAll(textures); // must not reach SDL_DestroyTexture

            Assert.Throws<ObjectDisposedException>(() => renderer.Clear());

            renderer.Dispose();
        }

        [Fact]
        public void ASoftwareRendererIsNotReleasableAfterItsSurface_BecauseSdlWouldFlushIntoFreedPixels() {
            // Nothing in SDL ties a software renderer to the surface it draws into, and
            // SDL_DestroyRenderer flushes pending commands into that surface on its way out. So this
            // one stays a plain child: disposing it after its surface is a no-op, not a flush.
            Surface surface = new Surface(32, 32, Format);
            Renderer renderer = new Renderer(surface);

            surface.Dispose();

            Assert.False(renderer.IsValid);
            renderer.Dispose(); // must not reach SDL_DestroyRenderer
        }

        private static string NameError(NativePtr<CSDL.Opaque.SdlRenderer> renderer) {
            Error.ClearError();
            CSDL.Video.SDL.GetRendererName(renderer);
            return Error.GetError();
        }

        [Fact]
        public void DrawingThroughADeadRenderer_ThrowsRatherThanCrashing() {
            Window window = new Window("lineage/draw-after-death", 64, 48, Hidden);
            Renderer renderer = new Renderer(window);
            Texture texture = renderer.CreateTexture(Format, TextureAccess.Streaming, 8, 8);

            window.Dispose();

            Assert.Throws<ObjectDisposedException>(() => renderer.Clear());
            Assert.Throws<ObjectDisposedException>(() => renderer.Present());
            Assert.Throws<ObjectDisposedException>(() => renderer.RenderTexture(texture, null, null));
            Assert.Throws<ObjectDisposedException>(() => renderer.CreateTexture(Format, TextureAccess.Streaming, 4, 4));
        }

        // ------------------------------------------------------------------ helpers

        private static Texture[] CreateTextures(Renderer renderer, int count) {
            Texture[] textures = new Texture[count];
            for (int i = 0; i < count; i++) {
                textures[i] = renderer.CreateTexture(Format, TextureAccess.Streaming, 4, 4);
            }
            return textures;
        }

        private static void DisposeAll(Texture[] textures) {
            foreach (Texture texture in textures) {
                texture.Dispose();
            }
        }

        /// <summary>A handle that went through a by-value parameter, which is where a struct wrapper
        /// loses any per-instance flag it might have been tempted to keep.</summary>
        private static Texture PassedByValue(Texture texture) {
            return texture;
        }
    }
}

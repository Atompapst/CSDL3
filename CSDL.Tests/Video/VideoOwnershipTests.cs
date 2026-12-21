// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using CSDL.Video;
using CSDL3.Tests.TestSupport;

namespace CSDL3.Tests.Video {
    /// <summary>
    ///     Video resources SDL frees as a side effect of another call. Each handle has to go stale at
    ///     exactly that point instead of resolving to freed memory.
    /// </summary>
    [Collection(SdlCollection.Name)]
    public sealed class VideoOwnershipTests : VideoSubsystemScope {
        private static Window HiddenWindow(string title) {
            return new Window(title, 32, 32, WindowFlags.Hidden);
        }

        [Fact]
        public void AChildFromCreateProperties_DiesWithItsParent() {
            Window parent = HiddenWindow("CSDL3 parent");
            Window child;
            using (WindowCreateProperties properties = new WindowCreateProperties()) {
                properties.Title.Set("CSDL3 child");
                properties.Width.Set(16);
                properties.Height.Set(16);
                properties.Hidden.Set(true);
                properties.Parent.Set(parent.NativePointer);
                child = new Window(properties);
            }

            Assert.True(child.IsValid);

            // SDL_DestroyWindow destroys every child first.
            parent.Dispose();
            Assert.False(child.IsValid);
            child.Dispose(); // no double destroy
        }

        [Fact]
        public void SetWindowParent_MakesTheChildDieWithItsParent() {
            Window parent = HiddenWindow("CSDL3 parent");
            Window child = HiddenWindow("CSDL3 child");

            Assert.True(child.SetWindowParent(parent));

            parent.Dispose();
            Assert.False(child.IsValid);
            child.Dispose();
        }

        [Fact]
        public void SetWindowParentToDefault_DetachesTheChildAgain() {
            Window parent = HiddenWindow("CSDL3 parent");
            using Window child = HiddenWindow("CSDL3 child");

            Assert.True(child.SetWindowParent(parent));
            Assert.True(child.SetWindowParent(default));

            parent.Dispose();
            Assert.True(child.IsValid);
            Assert.Equal(new Point(32, 32), child.Size);
        }

        [Fact]
        public void AlternateImages_DieWithTheSurfaceThatHoldsThem() {
            Surface surface = new Surface(8, 8, PixelFormat.Argb8888);
            Surface alternate = new Surface(16, 16, PixelFormat.Argb8888);
            Assert.True(surface.AddAlternateImage(alternate));

            // The surface keeps its own reference; ours can go.
            alternate.Dispose();

            Surface[] images = surface.GetAlternateImages();
            Assert.Equal(2, images.Length);
            Assert.Equal(surface, images[0]);
            Assert.True(images[1].IsValid);
            Assert.Equal(16, images[1].Width);

            surface.Dispose();
            Assert.False(images[1].IsValid);
        }

        [Fact]
        public void RemoveAlternateImages_RetiresTheAlternates() {
            using Surface surface = new Surface(8, 8, PixelFormat.Argb8888);
            using (Surface alternate = new Surface(16, 16, PixelFormat.Argb8888)) {
                Assert.True(surface.AddAlternateImage(alternate));
            }

            Surface[] images = surface.GetAlternateImages();
            Assert.True(images[1].IsValid);

            surface.RemoveAlternateImages();
            Assert.False(images[1].IsValid);
            Assert.True(surface.IsValid);
        }

        [Fact]
        public void AnAlternateStillHeldElsewhere_StaysTheCallersHandle() {
            using Surface surface = new Surface(8, 8, PixelFormat.Argb8888);
            using Surface alternate = new Surface(16, 16, PixelFormat.Argb8888);
            Assert.True(surface.AddAlternateImage(alternate));

            Surface[] images = surface.GetAlternateImages();
            Assert.Equal(alternate, images[1]);

            surface.RemoveAlternateImages();
            Assert.True(alternate.IsValid);
        }

        [Fact]
        public void ReplacingASurfacesOwnPalette_RetiresIt() {
            using Surface surface = new Surface(4, 4, PixelFormat.Index8);
            Palette created = surface.CreatePalette();
            Assert.True(created.IsValid);

            using Palette replacement = new Palette(256);
            Assert.True(surface.SetPalette(replacement));

            // The surface held the only reference, so SDL_SetSurfacePalette freed it.
            Assert.False(created.IsValid);
            Assert.Equal(replacement, surface.Palette);
        }

        [Fact]
        public void ReplacingAPaletteSomeoneStillHolds_LeavesItAlone() {
            using Surface surface = new Surface(4, 4, PixelFormat.Index8);
            using Palette mine = new Palette(256);
            Assert.True(surface.SetPalette(mine));

            Assert.True(surface.SetPalette(default));

            Assert.True(mine.IsValid);
        }

        [Fact]
        public void DisposingASoftwareRenderer_RetiresTheWindowSurfaceItDrewInto() {
            using Window window = HiddenWindow("CSDL3 software");
            Renderer renderer = new Renderer(window, CSDL.Video.Macros.SoftwareRenderer);

            Surface surface = window.GetWindowSurface();
            if (surface.IsDefault) {
                renderer.Dispose();
                return; // this video driver hands out no window surface next to a renderer
            }

            Assert.True(surface.IsValid);

            // SW_DestroyRenderer destroys the window surface.
            renderer.Dispose();
            Assert.False(surface.IsValid);
        }
    }
}

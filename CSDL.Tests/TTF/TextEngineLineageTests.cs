// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System.Runtime.CompilerServices;
using CSDL.TTF;
using CSDL.Video;
using CSDL3.Tests.TestSupport;
using Assert = Xunit.Assert;

namespace CSDL3.Tests.TTF {
    /// <summary>
    ///     What a text engine and a text object die with, against a live SDL_ttf.
    /// </summary>
    /// <remarks>
    ///     SDL_ttf does not clean up after itself across these boundaries, and the two directions look
    ///     alike from the outside:
    ///     <list type="bullet">
    ///         <item>
    ///             <c>TTF_DestroyRendererTextEngine</c> frees the glyph atlas, which is textures owned
    ///             by the renderer - so the engine must not outlive that renderer.
    ///         </item>
    ///         <item>
    ///             it leaves the <c>TTF_Text</c> objects alone, though, and their <c>internal->engine</c>
    ///             keeps pointing at freed memory - so a text must not outlive its engine either.
    ///         </item>
    ///         <item>
    ///             <c>TTF_CloseFont</c>, by contrast, only clears itself off the texts laid out with it
    ///             (<c>RemoveOneTextCallback</c> calls <c>TTF_SetTextFont(text, NULL)</c>). Those texts
    ///             stay alive and still have to be disposed - so a font is not an owner.
    ///         </item>
    ///     </list>
    /// </remarks>
    [Collection(SdlCollection.Name)]
    public sealed class TextEngineLineageTests {
        private const WindowFlags Hidden = WindowFlags.Hidden;
        private static readonly string FontPath = System.IO.Path.Combine(
            AppContext.BaseDirectory, "Assets", "TTF", "pixelbasel.medium.ttf");

        [Fact]
        public void ARendererTextEngine_GoesStaleWithTheRendererItDrawsThrough() {
            using Window window = new Window("ttf/engine-renderer", 64, 48, Hidden);
            Renderer renderer = new Renderer(window);
            RendererTextEngine engine = new RendererTextEngine(renderer);

            Assert.True(engine.IsValid);

            renderer.Dispose();

            // The atlas textures went with the renderer; the engine has nothing left to free.
            Assert.False(engine.IsValid);
            Assert.Equal(0, engine.NativePointer);
            engine.Dispose(); // must not reach TTF_DestroyRendererTextEngine
        }

        [Fact]
        public void ARendererTextEngine_BuiltFromProperties_IsOwnedByTheRendererNamedInThem() {
            using Window window = new Window("ttf/engine-props", 64, 48, Hidden);
            Renderer renderer = new Renderer(window);

            using RendererTextEngineCreateProperties properties = new RendererTextEngineCreateProperties(renderer);
            RendererTextEngine engine = new RendererTextEngine(properties);

            Assert.True(engine.IsValid);

            renderer.Dispose();

            // The renderer was only ever named inside the property set, and reading it back out is
            // what keeps this constructor as safe as the one taking a Renderer.
            Assert.False(engine.IsValid);
            engine.Dispose();
        }

        [Fact]
        public void ATextObject_GoesStaleWithTheEngineThatLaysItOut() {
            using Window window = new Window("ttf/text-engine", 64, 48, Hidden);
            using Renderer renderer = new Renderer(window);
            using Font font = new Font(FontPath, 16f);
            RendererTextEngine engine = new RendererTextEngine(renderer);

            TextObject text = new TextObject(engine, font, "lineage");
            Assert.True(text.IsValid);

            engine.Dispose();

            // SDL_ttf left the TTF_Text behind with a dangling engine pointer; the handle table is
            // what stops anybody from following it.
            Assert.False(text.IsValid);
            Assert.Throws<ObjectDisposedException>(() => text.AppendString("!"));
            text.Dispose(); // must not reach TTF_DestroyText
        }

        [Fact]
        public void ATextObject_OutlivesTheFontItWasLaidOutWith() {
            using Window window = new Window("ttf/text-font", 64, 48, Hidden);
            using Renderer renderer = new Renderer(window);
            using RendererTextEngine engine = new RendererTextEngine(renderer);

            Font font = new Font(FontPath, 16f);
            TextObject text = new TextObject(engine, font, "outlives");

            font.Dispose();

            // TTF_CloseFont only unset itself; the text is still ours to dispose.
            Assert.True(text.IsValid);
            Assert.True(text.Font.IsDefault || !text.Font.IsValid);
            text.Dispose();
            Assert.False(text.IsValid);
        }

        [Fact]
        public void SetEngine_MovesTheTextUnderTheEngineThatNowDrawsIt() {
            using Window window = new Window("ttf/text-reengine", 64, 48, Hidden);
            using Renderer renderer = new Renderer(window);
            using Font font = new Font(FontPath, 16f);

            RendererTextEngine first = new RendererTextEngine(renderer);
            RendererTextEngine second = new RendererTextEngine(renderer);

            TextObject text = new TextObject(first, font, "re-homed");
            Assert.True(text.SetEngine(second));

            first.Dispose();

            // The engine that draws it is the one whose destruction has to take it down, and that is
            // no longer the one it was created with.
            Assert.True(text.IsValid);
            Assert.True(text.AppendString("!"));

            second.Dispose();

            Assert.False(text.IsValid);
            text.Dispose();
        }

        [Fact]
        public void TheWholeChainFromTheWindowDown_GoesStaleAtOnce() {
            Window window = new Window("ttf/chain", 64, 48, Hidden);
            Renderer renderer = new Renderer(window);
            using Font font = new Font(FontPath, 16f);
            RendererTextEngine engine = new RendererTextEngine(renderer);
            TextObject text = new TextObject(engine, font, "chain");

            // Window > Renderer > RendererTextEngine > TextObject is four levels, well inside what a
            // resolve will walk.
            Assert.True(text.IsValid);

            window.Dispose();

            Assert.False(renderer.IsValid);
            Assert.False(engine.IsValid);
            Assert.False(text.IsValid);

            text.Dispose();
            engine.Dispose();
            renderer.Dispose();
        }

        [Fact]
        public void EveryTtfHandleIsStillEightBytes() {
            Assert.Equal(sizeof(long), Unsafe.SizeOf<TextEngine>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<RendererTextEngine>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<GPUTextEngine>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<SurfaceTextEngine>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<GLTextEngine>());
            Assert.Equal(sizeof(long), Unsafe.SizeOf<TextObject>());
        }

        [Fact]
        public void EveryCopyOfATextHandle_GoesStaleAtTheSameInstant() {
            using Window window = new Window("ttf/copies", 64, 48, Hidden);
            using Renderer renderer = new Renderer(window);
            using Font font = new Font(FontPath, 16f);
            RendererTextEngine engine = new RendererTextEngine(renderer);

            TextObject text = new TextObject(engine, font, "copies");

            // The places a value wrapper loses any per-instance flag it might have kept.
            TextObject[] list = [text, text];
            Dictionary<string, TextObject> map = new Dictionary<string, TextObject> { ["a"] = text };
            Func<TextObject> captured = () => text;
            TextObject byValue = PassedByValue(text);

            engine.Dispose();

            Assert.False(text.IsValid);
            Assert.All(list, copy => Assert.False(copy.IsValid));
            Assert.False(map["a"].IsValid);
            Assert.False(captured().IsValid);
            Assert.False(byValue.IsValid);

            // ... and all of them are one identity, so disposing any one is the same no-op.
            Assert.Equal(text, byValue);
            byValue.Dispose();
            text.Dispose();
        }

        [Fact]
        public void SetEngine_MovesEveryCopyOfTheText_NotJustTheOneItWasCalledOn() {
            using Window window = new Window("ttf/reparent-copies", 64, 48, Hidden);
            using Renderer renderer = new Renderer(window);
            using Font font = new Font(FontPath, 16f);

            RendererTextEngine first = new RendererTextEngine(renderer);
            RendererTextEngine second = new RendererTextEngine(renderer);

            TextObject text = new TextObject(first, font, "moved");
            TextObject copy = text;

            Assert.True(text.SetEngine(second));

            // The owner lives in the slot, not in the handle, so the copy followed. A wrapper that
            // kept its owner in a field could only ever have re-homed the one it was called on, and
            // this copy would have died with the wrong engine.
            first.Dispose();
            Assert.True(text.IsValid);
            Assert.True(copy.IsValid);
            Assert.Equal((TextEngine)second, copy.Engine);

            second.Dispose();
            Assert.False(text.IsValid);
            Assert.False(copy.IsValid);

            text.Dispose();
        }

        [Fact]
        public void ATextEngineReference_ResolvesAndComparesAsTheEngineItCameFrom() {
            using Window window = new Window("ttf/engine-view", 64, 48, Hidden);
            using Renderer renderer = new Renderer(window);
            RendererTextEngine owned = new RendererTextEngine(renderer);

            TextEngine reference = owned;

            Assert.Equal(owned.NativePointer, reference.NativePointer);
            Assert.True(reference.IsValid);
            Assert.False(reference.IsDefault);

            // The reference has no Dispose at all - there is no way to know which of SDL_ttf's four
            // destroy functions it would need - so only the owning wrapper can end it.
            owned.Dispose();

            Assert.False(reference.IsValid);
            Assert.Equal(0, reference.NativePointer);
        }

        [Fact]
        public void ATextWithNoEngine_IsAllowedAndAnswersNobody() {
            using Font font = new Font(FontPath, 16f);

            // SDL_ttf takes a null engine; default is how that is spelled here, and it must not be
            // confused with an engine that was destroyed.
            using TextObject text = new TextObject(default, font, "engineless");

            Assert.True(text.IsValid);
            Assert.True(text.Engine.IsDefault);
            Assert.False(text.Engine.IsValid);
        }

        [Fact]
        public void AnEngineWithNothingAboveIt_IsNobodysChild() {
            // A surface engine draws through no SDL object of its own, so it answers to nobody and has
            // to be disposed on its own.
            SurfaceTextEngine engine = new SurfaceTextEngine();

            Assert.True(engine.IsValid);
            engine.Dispose();
            Assert.False(engine.IsValid);
        }

        private static TextObject PassedByValue(TextObject text) {
            return text;
        }
    }
}

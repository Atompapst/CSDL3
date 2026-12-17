// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.TTF {
    /// <summary>
    /// Any of the backends that can lay out and draw a <see cref="TextObject"/>, as something to hand
    /// to one - never as something to destroy.
    /// </summary>
    /// <remarks>
    /// SDL_ttf has one native type for all four backends and four functions to destroy it with, each
    /// of which quietly does nothing if handed an engine of a different kind. So the kind is not
    /// something a handle can be asked for afterwards - it is something the caller has to still know,
    /// and the four wrappers are separate types exactly so that they cannot forget it. That is the same
    /// reason <see cref="CSDL.GPU.GPURenderPass"/> and its siblings are three types rather than one.
    /// <para>
    /// This is what is left when the kind is dropped: a borrowed reference to an engine somebody else
    /// owns. It resolves, it compares equal to the wrapper it came from, and it can be named as an
    /// owner - but it has no <see cref="IDisposable.Dispose"/>, because there is no correct way to
    /// destroy an engine whose backend is no longer known.
    /// </para>
    /// </remarks>
    /// <seealso cref="GLTextEngine"/>
    /// <seealso cref="GPUTextEngine"/>
    /// <seealso cref="RendererTextEngine"/>
    /// <seealso cref="SurfaceTextEngine"/>
    public readonly struct TextEngine : IEquatable<TextEngine> {
        private readonly HandleId<Opaque.SdlTextEngine> _id;

        internal TextEngine(HandleId<Opaque.SdlTextEngine> id) {
            _id = id;
        }

        /// <summary>The table identity of the engine this refers to.</summary>
        internal HandleId<Opaque.SdlTextEngine> Id => _id;

        /// <summary>What a <see cref="TextObject"/> laid out with this engine records as its owner.</summary>
        internal OwnerId AsOwner => _id.AsOwner;

        /// <summary>
        /// The live pointer behind this handle.
        /// </summary>
        /// <exception cref="ObjectDisposedException">
        /// The engine was destroyed, or whatever it draws through was.
        /// </exception>
        internal NativePtr<Opaque.SdlTextEngine> Handle => HandleTable.Resolve(_id);

        /// <summary>The raw native pointer, or <c>0</c> once the engine is gone.</summary>
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <summary>Whether the engine behind this reference is still alive.</summary>
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <summary>
        ///     Destroys every <see cref="TextObject"/> the engine behind <paramref name="engine"/>
        ///     owns. Call while the engine is still alive, right before destroying it.
        /// </summary>
        /// <remarks>
        ///     SDL_ttf does not free texts with their engine, and TTF_DestroyText calls back into the
        ///     engine, so afterwards the texts could neither be freed nor be left alone: their handles
        ///     would only go stale while the memory leaked. Destroying them first keeps the documented
        ///     outcome (every text of the engine becomes invalid) without the leak.
        /// </remarks>
        internal static void DestroyTextsOf(HandleId<Opaque.SdlTextEngine> engine) {
            if (engine.IsDefault || engine.IsView || !HandleTable.IsLive(engine)) {
                return;
            }

            ushort textTag = HandleTable.TagOf<Text>();
            Span<HandleTable.OwnedEntry> batch = stackalloc HandleTable.OwnedEntry[32];
            while (true) {
                int found = HandleTable.FindOwned(engine.AsOwner, batch);
                int destroyed = 0;
                for (int i = 0; i < found; i++) {
                    if (batch[i].Tag != textTag) continue;
                    if (HandleTable.Release(new HandleId<Text>(batch[i].Id), out NativePtr<Text> text, out bool owned)) {
                        destroyed++;
                        if (owned && !text.IsNull) {
                            SDL.DestroyText(ref text.AsRef());
                        }
                    }
                }

                // A batch with nothing left to release means every remaining entry is something else.
                if (found < batch.Length || destroyed == 0) {
                    return;
                }
            }
        }

        /// <summary>The pointer to hand to SDL for an optional engine argument.</summary>
        internal static NativePtr<Opaque.SdlTextEngine> HandleOrZero(TextEngine engine) {
            return engine.IsDefault ? NativePtr<Opaque.SdlTextEngine>.Zero : engine.Handle;
        }

        /// <summary>Two references to the same engine are equal, whichever wrapper they came from.</summary>
        public bool Equals(TextEngine other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is TextEngine other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(TextEngine left, TextEngine right) {
            return left.Equals(right);
        }

        public static bool operator !=(TextEngine left, TextEngine right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(TextEngine)}({_id})";
        }
    }
}

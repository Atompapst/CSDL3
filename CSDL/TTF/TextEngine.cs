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

// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using CSDL.Extensions;
using CSDL.File;
using CSDL.Video;

namespace CSDL.Image {
    /// <summary>
    /// Create an encoder to save a series of images to a file.
    /// </summary>
    public readonly partial struct AnimationEncoder {
        /// <inheritdoc cref="CSDL.Internal.Docs.Image.CreateAnimationEncoder"/>
        public AnimationEncoder(string path)
            : this(FromPath(path), HandleKind.Owned) { }

        /// <inheritdoc cref="CSDL.Internal.Docs.Image.CreateAnimationEncoder_IO"/>
        public AnimationEncoder(IOStream stream, ImageType type, bool closeio = false)
            : this(FromStream(stream, type, closeio), HandleKind.Owned) { }

        /// <inheritdoc cref="CSDL.Internal.Docs.Image.CreateAnimationEncoderWithProperties"/>
        public AnimationEncoder(AnimationEncoderProperties props)
            : this(SDL.CreateAnimationEncoderWithProperties(props.Handle).ThrowIfInvalid(), HandleKind.Owned) { }

        /// <inheritdoc cref="CSDL.Internal.Docs.Image.CreateAnimationEncoder"/>
        private static NativePtr<Opaque.SdlAnimationEncoder> FromPath(string path) {
            return SDL.CreateAnimationEncoder(path).ThrowIfInvalid();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Image.CreateAnimationEncoder_IO"/>
        /// <remarks>
        ///     The stream is retired before the result is checked, on purpose: when
        ///     <paramref name="closeio"/> is set SDL closes it either way, success or failure.
        /// </remarks>
        private static NativePtr<Opaque.SdlAnimationEncoder> FromStream(IOStream stream, ImageType type, bool closeio) {
            NativePtr<Opaque.SdlAnimationEncoder> encoder = SDL.CreateAnimationEncoder_IO(stream.Handle, closeio, type.ToString());
            if (closeio) {
                stream.Invalidate();
            }
            return encoder.ThrowIfInvalid();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Image.AddAnimationEncoderFrame"/>
        public bool AddFrame(Surface surface, ulong durationMs) {
            return SDL.AddAnimationEncoderFrame(Handle, surface.Handle, durationMs).LogIfFalse();
        }

    }
}

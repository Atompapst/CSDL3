// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using CSDL.Extensions;
using CSDL.File;
using CSDL.Video;

namespace CSDL.Image {
    public readonly partial struct AnimationDecoder {
        public Metadata Metadata => new Metadata(SDL.GetAnimationDecoderProperties(Handle));

        /// <inheritdoc cref="CSDL.Internal.Docs.Image.CreateAnimationDecoder"/>
        public AnimationDecoder(string path)
            : this(FromPath(path), HandleKind.Owned) { }

        /// <inheritdoc cref="CSDL.Internal.Docs.Image.CreateAnimationDecoder_IO"/>
        public AnimationDecoder(IOStream stream, ImageType type, bool closeio = false)
            : this(FromStream(stream, type, closeio), HandleKind.Owned) { }

        /// <inheritdoc cref="CSDL.Internal.Docs.Image.CreateAnimationDecoderWithProperties"/>
        public AnimationDecoder(AnimationDecoderProperties props)
            : this(SDL.CreateAnimationDecoderWithProperties(props.Handle).ThrowIfInvalid(), HandleKind.Owned) { }

        /// <inheritdoc cref="CSDL.Internal.Docs.Image.CreateAnimationDecoder"/>
        private static NativePtr<Opaque.SdlAnimationDecoder> FromPath(string path) {
            return SDL.CreateAnimationDecoder(path).ThrowIfInvalid();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Image.CreateAnimationDecoder_IO"/>
        private static NativePtr<Opaque.SdlAnimationDecoder> FromStream(IOStream stream, ImageType type, bool closeio) {
            NativePtr<Opaque.SdlAnimationDecoder> decoder = SDL.CreateAnimationDecoder_IO(stream.Handle, closeio, type.ToString());
            if (closeio) {
                stream.Invalidate();
            }
            return decoder.ThrowIfInvalid();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Image.GetAnimationDecoderFrame"/>
        /// <remarks>
        ///     On <see langword="false" /> - and for a decoder that reported success without a frame -
        ///     <paramref name="frame" /> is <see langword="default" />, which is inert: disposing it does
        ///     nothing and using it throws <see cref="System.ObjectDisposedException" /> rather than
        ///     dereferencing a null pointer.
        /// </remarks>
        public bool GetFrame(out Surface frame, out ulong durationMs) {
            ulong duration = 0;
            bool success = SDL.GetAnimationDecoderFrame(Handle, out NativePtr<SurfaceData> framePtr, NativePtr<ulong>.FromRef(ref duration)).LogIfFalse();
            durationMs = duration;
            frame = success && !framePtr.IsNull ? new Surface(framePtr, true) : default(Surface);
            return success && frame.IsValid;
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Image.GetAnimationDecoderStatus"/>
        public AnimationDecoderStatus Status => SDL.GetAnimationDecoderStatus(Handle);

        /// <inheritdoc cref="CSDL.Internal.Docs.Image.ResetAnimationDecoder"/>
        public bool Reset() {
            return SDL.ResetAnimationDecoder(Handle).LogIfFalse();
        }

    }
}

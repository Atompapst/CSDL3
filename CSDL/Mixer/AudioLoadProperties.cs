// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using CSDL.Properties;

using CSDL.Extensions;

namespace CSDL.Mixer {
    public class AudioLoadProperties : PropertyGroup {
        public AudioLoadProperties() { }

        /// <inheritdoc cref="Props.AudioLoadIostreamPointer"/>
        public PointerProperty IOStream => PropPointer(Props.AudioLoadIostreamPointer);

        /// <inheritdoc cref="Props.AudioLoadCloseioBoolean"/>
        public BooleanProperty CloseIO => PropBool(Props.AudioLoadCloseioBoolean);

        /// <inheritdoc cref="Props.AudioLoadPredecodeBoolean"/>
        public BooleanProperty Predecode => PropBool(Props.AudioLoadPredecodeBoolean);

        /// <inheritdoc cref="Props.AudioLoadPreferredMixerPointer"/>
        public PointerProperty PreferredMixer => PropPointer(Props.AudioLoadPreferredMixerPointer);

        /// <inheritdoc cref="Props.AudioLoadSkipMetadataTagsBoolean"/>
        public BooleanProperty SkipMetadataTags => PropBool(Props.AudioLoadSkipMetadataTagsBoolean);

        /// <inheritdoc cref="Props.AudioLoadIgnoreLoopsBoolean"/>
        public BooleanProperty IgnoreLoops => PropBool(Props.AudioLoadIgnoreLoopsBoolean);

        /// <inheritdoc cref="Props.AudioDecoderString"/>
        public StringProperty Decoder => PropString(Props.AudioDecoderString);

        /// <summary>
        /// Sets <see cref="IOStream"/> (required) - and <see cref="CloseIO"/>, if SDL_mixer should
        /// close <paramref name="source"/> once it is done loading.
        /// </summary>
        public AudioLoadProperties Source(File.IOStream source, bool closeAfter = false) {
            source.ThrowIfInvalid(nameof(source));
            IOStream.Set(source.NativePointer);
            CloseIO.Set(closeAfter);
            return this;
        }

        /// <summary>
        ///     Retires the handle of a stream SDL_mixer closed. MIX_LoadAudioWithProperties closes it
        ///     on every path once the library is initialized, success or failure.
        /// </summary>
        /// <remarks>
        ///     Read from the properties rather than remembered by <see cref="Source"/>, so a stream
        ///     set through <see cref="IOStream"/> directly is covered too.
        /// </remarks>
        internal void CompleteLoad() {
            if (CloseIO.Get()) {
                File.IOStream.InvalidateTakenOver(IOStream.Get());
            }
        }
    }
}

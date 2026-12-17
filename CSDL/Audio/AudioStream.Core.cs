// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.Audio {
    public readonly partial struct AudioStream : INativeHandle, IEquatable<AudioStream> {
        private readonly HandleId<Opaque.SdlAudioStream> _id;
        private static readonly object CallbackLock = new object();

        internal AudioStream(NativePtr<Opaque.SdlAudioStream> handle, bool ownsHandle = false)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal AudioStream(NativePtr<Opaque.SdlAudioStream> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
            if (kind == HandleKind.Owned && !_id.IsDefault) {
                HoldAudioSubsystem(handle);
            }
        }

        /// <summary>
        ///     Takes one reference on the audio subsystem for as long as this stream is owned here.
        /// </summary>
        /// <remarks>
        ///     <c>SDL_QuitAudio</c> destroys every stream with <c>SDL_PROP_AUDIOSTREAM_AUTO_CLEANUP_BOOLEAN</c>
        ///     set (the default). Without a reference of our own, whoever else holds the last one -
        ///     SDL_mixer's <c>MIX_DestroyMixer</c>, say, which balances the <c>SDL_Init(AUDIO)</c> of
        ///     <c>MIX_CreateMixerDevice</c> - would quit audio under a stream we still free in
        ///     <see cref="Dispose" />. <see cref="Init.InitSubSystem" /> does not count: it skips
        ///     subsystems that are already up. A full <see cref="Init.Quit" /> still ends everything;
        ///     the handle table is reset with it, so <see cref="Dispose" /> then gives nothing back.
        /// </remarks>
        private void HoldAudioSubsystem(NativePtr<Opaque.SdlAudioStream> handle) {
            if (CSDL.SDL.InitSubSystem(InitFlags.Audio)) return;

            string error = Error.GetError();
            HandleTable.Release(_id, out _, out _);
            SDL.DestroyAudioStream(handle);
            throw new InvalidOperationException($"{nameof(CSDL.SDL.InitSubSystem)}(Audio) failed: {error}");
        }

        internal HandleId<Opaque.SdlAudioStream> TableId => _id;

        internal static string GetCallbackIdFor(nint stream) {
            return $"audiostreamget:{stream}";
        }

        internal static string PutCallbackIdFor(nint stream) {
            return $"audiostreamput:{stream}";
        }

        internal NativePtr<Opaque.SdlAudioStream> Handle => HandleTable.Resolve(_id);

        internal static AudioStream FromTableId(long id) {
            return new AudioStream(new HandleId<Opaque.SdlAudioStream>(id));
        }

        internal bool AddRef() {
            return HandleTable.AddRef(_id);
        }

        internal void Invalidate() {
            HandleTable.Invalidate(_id);
        }

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Audio.DestroyAudioStream" />
        /// <remarks>A mixer track that uses this stream keeps it alive until the track lets go of it.</remarks>
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlAudioStream> handle, out bool ownsHandle)) return;
            if (!ownsHandle || handle.IsNull) return;

            lock (CallbackLock) {
                SDL.SetAudioStreamGetCallback(handle, null!, IntPtr.Zero);
                SDL.SetAudioStreamPutCallback(handle, null!, IntPtr.Zero);
                Unregister(GetCallbackIdFor(handle.Ptr));
                Unregister(PutCallbackIdFor(handle.Ptr));
            }
            SDL.DestroyAudioStream(handle);
            CSDL.SDL.QuitSubSystem(InitFlags.Audio); // the reference HoldAudioSubsystem took
        }

        public bool Equals(AudioStream other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is AudioStream other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(AudioStream left, AudioStream right) {
            return left.Equals(right);
        }

        public static bool operator !=(AudioStream left, AudioStream right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(AudioStream)}({_id})";
        }

        private AudioStream(HandleId<Opaque.SdlAudioStream> id) {
            _id = id;
        }

        private static bool Unregister(string id) {
            return CallbackRegistry.Unregister<AudioStreamCallback, SDL_AudioStreamCallbackNative>(id);
        }
    }
}

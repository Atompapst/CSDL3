// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using System.Collections.Generic;
using CSDL.Properties;

namespace CSDL.Mixer {
    public readonly partial struct Track : INativeHandle, IEquatable<Track> {
        private readonly HandleId<Opaque.SdlTrack> _id;
        private static readonly object CallbackLock = new object();

        /// <summary>The table id of the stream this track holds a reference on, or 0 for none.</summary>
        internal const string InputAudioStreamProperty = "csdl.track.input.audiostream";

        /// <summary>The table id of the <see cref="File.IOStream" /> this track holds a reference on.</summary>
        internal const string InputIOStreamProperty = "csdl.track.input.iostream";

        internal Track(NativePtr<Opaque.SdlTrack> handle, bool ownsHandle, Mixer owner)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed, owner.AsOwner) { }

        internal Track(NativePtr<Opaque.SdlTrack> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal static string CookedCallbackIdFor(nint track) {
            return $"trackcooked:{track}";
        }

        internal static string RawCallbackIdFor(nint track) {
            return $"trackraw:{track}";
        }

        internal static string StoppedCallbackIdFor(nint track) {
            return $"trackstopped:{track}";
        }

        internal NativePtr<Opaque.SdlTrack> Handle => HandleTable.Resolve(_id);

        internal void AdoptInput(CSDL.Audio.AudioStream stream) {
            uint properties = InputProperties();
            if (properties == 0) return;

            (long previousStream, long previousIO) = TakeNotes(properties);
            if (stream.AddRef()) {
                new NumberProperty(properties, InputAudioStreamProperty).Set(stream.TableId.Value);
            }
            ReleaseInputs(previousStream, previousIO);
        }

        internal void AdoptInput(File.IOStream io) {
            uint properties = InputProperties();
            if (properties == 0) return;

            (long previousStream, long previousIO) = TakeNotes(properties);
            if (io.AddRef()) {
                new NumberProperty(properties, InputIOStreamProperty).Set(io.TableId.Value);
            }
            ReleaseInputs(previousStream, previousIO);
        }

        internal void ReleaseInputs() {
            (long stream, long io) = TakeInputs(Handle);
            ReleaseInputs(stream, io);
        }

        internal static (long Stream, long IO) TakeInputs(NativePtr<Opaque.SdlTrack> track) {
            uint properties = SDL.GetTrackProperties(track);
            return properties == 0 ? default : TakeNotes(properties);
        }

        internal static void ReleaseInputs(long stream, long io) {
            if (stream != 0) CSDL.Audio.AudioStream.FromTableId(stream).Dispose();
            if (io != 0) File.IOStream.FromTableId(io).Dispose();
        }

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Mixer.DestroyTrack" />
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlTrack> handle, out bool ownsHandle)) return;
            if (!ownsHandle || handle.IsNull) return;

            // The notes live in the track's property set, which SDL_mixer frees with the track. The inputs
            // themselves are released only after the track is gone, since the mixer thread may still read them.
            (long stream, long io) = TakeInputs(handle);

            if (IsInOwnCallback(handle.Ptr)) {
                // SDL_mixer only marks the track and destroys it after this callback returned, so
                // its inputs and callbacks stay in use until then - see Track.Deferred.cs.
                nint mixer = SDL.GetTrackMixer(handle).Ptr;
                List<(string Id, bool Stopped)> retired;
                lock (CallbackLock) {
                    ClearNativeCallbacks(handle);
                    retired = RetireCallbackRegistrations(handle.Ptr);
                }

                SDL.DestroyTrack(handle);
                Defer(mixer, new DeferredRelease(stream, io, retired));
                return;
            }

            lock (CallbackLock) {
                ClearNativeCallbacks(handle);
                ReleaseCallbackRegistrations(handle.Ptr);
            }

            SDL.DestroyTrack(handle);
            ReleaseInputs(stream, io);
        }

        private static void ClearNativeCallbacks(NativePtr<Opaque.SdlTrack> handle) {
            SDL.SetTrackCookedCallback(handle, null!, IntPtr.Zero);
            SDL.SetTrackRawCallback(handle, null!, IntPtr.Zero);
            SDL.SetTrackStoppedCallback(handle, null!, IntPtr.Zero);
        }

        public bool Equals(Track other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is Track other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(Track left, Track right) {
            return left.Equals(right);
        }

        public static bool operator !=(Track left, Track right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(Track)}({_id})";
        }

        private uint InputProperties() {
            uint properties = SDL.GetTrackProperties(Handle);
            if (properties == 0) Error.LogError(nameof(SDL.GetTrackProperties));
            return properties;
        }

        private static (long Stream, long IO) TakeNotes(uint properties) {
            return (Take(properties, InputAudioStreamProperty), Take(properties, InputIOStreamProperty));
        }

        private static long Take(uint properties, string property) {
            NumberProperty slot = new NumberProperty(properties, property);
            long id = slot.Get(0);
            if (id != 0) slot.Clear();
            return id;
        }
    }
}

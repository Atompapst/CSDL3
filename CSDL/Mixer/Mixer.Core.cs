// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.Mixer {
    public readonly partial struct Mixer : INativeHandle, IHandleOwner, IEquatable<Mixer> {
        private readonly HandleId<Opaque.SdlMixer> _id;

        internal Mixer(NativePtr<Opaque.SdlMixer> handle, bool ownsHandle = false)
            : this(handle, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal Mixer(NativePtr<Opaque.SdlMixer> handle, HandleKind kind, OwnerId owner = default) {
            _id = HandleTable.Acquire(handle, kind, owner);
        }

        internal OwnerId AsOwner => _id.AsOwner;

        OwnerId IHandleOwner.AsOwner => _id.AsOwner;

        internal NativePtr<Opaque.SdlMixer> Handle => HandleTable.Resolve(_id);

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Mixer.DestroyMixer" />
        public void Dispose() {
            // Found while the mixer is still live: afterwards its tracks and groups no longer resolve.
            nint[] tracks = OwnedPointers<Opaque.SdlTrack>();
            nint[] groups = OwnedPointers<Opaque.SdlGroup>();
            if (!HandleTable.Release(_id, out NativePtr<Opaque.SdlMixer> handle, out bool ownsHandle)) return;
            if (!ownsHandle || handle.IsNull) return;

            // DestroyMixer destroys every track without Track.Dispose, so the inputs they hold are given back here.
            (long Stream, long IO)[] inputs = new (long, long)[tracks.Length];
            for (int i = 0; i < tracks.Length; i++) {
                inputs[i] = Track.TakeInputs(new NativePtr<Opaque.SdlTrack>(tracks[i]));
            }

            System.Collections.Generic.List<Track.DeferredRelease>? deferred;
            lock (Track.MixerLifetimeLock) {
                SDL.DestroyMixer(handle);
                // Tracks disposed from their own callbacks and still waiting for this mixer.
                deferred = Track.TakeDeferred(handle.Ptr);
            }

            // Only now does nothing call back into the mixer, its tracks or its groups any more.
            ReleaseCallbacks(handle.Ptr);
            foreach (nint track in tracks) {
                Track.ReleaseCallbackRegistrations(track);
            }
            foreach (nint group in groups) {
                Group.ReleaseCallbacks(group);
            }

            Track.RunDeferred(deferred);
            foreach ((long stream, long io) in inputs) {
                Track.ReleaseInputs(stream, io);
            }
        }

        public bool Equals(Mixer other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is Mixer other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(Mixer left, Mixer right) {
            return left.Equals(right);
        }

        public static bool operator !=(Mixer left, Mixer right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(Mixer)}({_id})";
        }

        private nint[] OwnedPointers<T>() where T : unmanaged {
            ushort trackTag = HandleTable.TagOf<T>();
            HandleTable.OwnedEntry[] owned = new HandleTable.OwnedEntry[16];
            int count;
            while ((count = HandleTable.FindOwned(_id.AsOwner, owned)) == owned.Length) {
                owned = new HandleTable.OwnedEntry[owned.Length * 2];
            }

            System.Collections.Generic.List<nint> tracks = new System.Collections.Generic.List<nint>(count);
            for (int i = 0; i < count; i++) {
                if (owned[i].Tag != trackTag) continue;
                nint pointer = HandleTable.PointerOrZero(new HandleId<T>(owned[i].Id));
                if (pointer != 0 && !tracks.Contains(pointer)) tracks.Add(pointer);
            }
            return tracks.ToArray();
        }
    }
}

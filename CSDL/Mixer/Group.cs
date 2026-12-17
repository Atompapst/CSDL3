// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using CSDL.Extensions;

namespace CSDL.Mixer {
    /// <summary>
    /// An optional mixing bucket: <see cref="Track"/>s assigned to a group (see
    /// <see cref="Track.SetGroup"/>) are mixed together first, letting the app inspect that combined
    /// data via <see cref="SetPostMixCallback"/> before it joins the rest of a <see cref="Mixer"/>'s
    /// final mix.
    /// </summary>
    public readonly partial struct Group {
        internal Group(NativePtr<Opaque.SdlGroup> handle, Mixer owner)
            : this(handle, HandleKind.Owned, owner.AsOwner) { }

        /// <summary>
        /// The mixer that was passed to <see cref="Mixer.CreateGroup"/> to create this group. The
        /// returned wrapper is a borrowed handle - do not dispose it.
        /// </summary>
        /// <inheritdoc cref="CSDL.Internal.Docs.Mixer.GetGroupMixer"/>
        /// <returns>A borrowed view of the owning mixer, or <see langword="default"/> if there is none.</returns>
        public Mixer Mixer {
            get {
                NativePtr<Opaque.SdlMixer> mixer = SDL.GetGroupMixer(Handle);
                if (mixer.IsNull) {
                    Error.LogError(nameof(SDL.GetGroupMixer));
                }
                // Normally a view of the mixer's own slot; should the mixer be unknown here, the
                // fallback slot at least dies with this group instead of outliving everything.
                return new Mixer(mixer, HandleKind.Borrowed, _id.AsOwner);
            }
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Mixer.GetGroupProperties"/>
        public GroupProperties? Properties {
            get {
                uint id = SDL.GetGroupProperties(Handle);
                if (id == 0) {
                    Error.LogError(nameof(SDL.GetGroupProperties));
                    return null;
                }
                return new GroupProperties(id);
            }
        }

        /// <summary>The <see cref="CallbackRegistry"/> key for this Group's post-mix callback.</summary>
        /// <remarks>
        ///     Derived from the native pointer rather than stored in a field: every copy of this value
        ///     has to mean the same registration, and <see cref="Dispose"/> needs the key after the
        ///     handle has already been retired.
        /// </remarks>
        private static string PostMixCallbackId(nint handle) {
            return $"GroupPostMix:{handle}";
        }

        private static readonly object CallbackLock = new object();

        /// <summary>Drops the post-mix callback registered for this Group, if any.</summary>
        internal static void ReleaseCallbacks(nint handle) {
            CallbackRegistry.Unregister<GroupMixCallback, MIX_GroupMixCallbackNative>(PostMixCallbackId(handle));
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Mixer.SetGroupPostMixCallback"/>
        public bool SetPostMixCallback(GroupMixCallback callback, object? userData = null) {
            ArgumentNullException.ThrowIfNull(callback);

            NativePtr<Opaque.SdlGroup> group = Handle;
            string id = PostMixCallbackId(group.Ptr);

            // One callback per Group, replaced rather than stacked. The new one is registered under
            // a throwaway id first: SDL_mixer swaps it under the mixer lock it also mixes under, so
            // the previous registration (and the userdata it pinned) may go only after the swap.
            MIX_GroupMixCallbackNative native = GroupMixCallbackWrapper.Create(callback);
            string staging = $"{id}:pending:{Guid.NewGuid()}";
            (IntPtr functionPtr, IntPtr userdataPtr) reg = CallbackRegistry.Register(staging, callback, native, userData);

            lock (CallbackLock) {
                if (!SDL.SetGroupPostMixCallback(group, native, reg.userdataPtr).LogIfFalse()) {
                    CallbackRegistry.Unregister<GroupMixCallback, MIX_GroupMixCallbackNative>(staging);
                    return false;
                }

                CallbackRegistry.Unregister<GroupMixCallback, MIX_GroupMixCallbackNative>(id);
                return CallbackRegistry.UpdateId<GroupMixCallback, MIX_GroupMixCallbackNative>(staging, id);
            }
        }

        /// <summary>Removes the Group's post-mix callback.</summary>
        public bool ClearPostMixCallback() {
            NativePtr<Opaque.SdlGroup> group = Handle;
            lock (CallbackLock) {
                if (!SDL.SetGroupPostMixCallback(group, null!, IntPtr.Zero).LogIfFalse()) {
                    return false;
                }

                ReleaseCallbacks(group.Ptr);
                return true;
            }
        }

    }
}

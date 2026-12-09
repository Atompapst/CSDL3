// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using CSDL.Extensions;

namespace CSDL.Video {
    public readonly partial struct Renderer : INativeHandle, IHandleOwner, IEquatable<Renderer> {
        private readonly HandleId<CSDL.Opaque.SdlRenderer> _id;

        internal Renderer(NativePtr<CSDL.Opaque.SdlRenderer> renderer, bool ownsHandle = false)
            : this(renderer, ownsHandle ? HandleKind.Owned : HandleKind.Borrowed) { }

        internal Renderer(NativePtr<CSDL.Opaque.SdlRenderer> renderer, HandleKind kind, OwnerId owner = default,
            bool outlivesWindow = false) {
            _id = HandleTable.Acquire(renderer, kind, owner, outlivesWindow);
        }

        internal HandleId<CSDL.Opaque.SdlRenderer> Id => _id;

        internal OwnerId AsOwner => _id.AsOwner;

        OwnerId IHandleOwner.AsOwner => _id.AsOwner;

        internal NativePtr<CSDL.Opaque.SdlRenderer> Handle => HandleTable.Resolve(_id);

        /// <inheritdoc cref="INativeHandle.NativePointer" />
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <inheritdoc cref="INativeHandle.IsValid" />
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="HandleId{T}.IsDefault"/>
        public bool IsDefault => _id.IsDefault;

        /// <inheritdoc cref="CSDL.Internal.Docs.Render.DestroyRenderer" />
        /// <remarks><b>Has to be disposed even after its <see cref="Window" /> was destroyed</b>, otherwise it leaks until <c>SDL_Quit</c>.</remarks>
        public void Dispose() {
            if (!HandleTable.Release(_id, out NativePtr<CSDL.Opaque.SdlRenderer> handle, out bool ownsHandle,
                    out nint owner)) return;
            if (!ownsHandle || handle.IsNull) return;

            // Read while the renderer still exists. The owner pointer is only set while the owner is
            // alive, so a window destroyed first - with its surface - is never looked at.
            OwnerId surfaceWindow = SoftwareWindowOf(handle, new NativePtr<CSDL.Opaque.SdlWindow>(owner));

            SDL.DestroyRenderer(handle);

            // SW_DestroyRenderer destroys the window surface it drew into.
            if (!surfaceWindow.IsNone) HandleTable.InvalidateOwnedBy<SurfaceData>(surfaceWindow);
        }

        /// <summary>
        ///     The window whose surface <paramref name="renderer"/> draws into - which SDL destroys
        ///     whenever a software renderer lets go of its window - or <see cref="OwnerId.None"/>.
        /// </summary>
        /// <param name="renderer">A renderer that has not been destroyed.</param>
        /// <param name="window">
        ///     The window it presents to, or a pointer of another type (a software renderer's surface),
        ///     or zero; anything that is not a live window CSDL knows gives <see cref="OwnerId.None"/>.
        /// </param>
        internal static OwnerId SoftwareWindowOf(NativePtr<CSDL.Opaque.SdlRenderer> renderer,
            NativePtr<CSDL.Opaque.SdlWindow> window) {
            if (!HandleTable.TryFindOwner(window, out OwnerId owner)) return OwnerId.None;
            return SDL.GetRendererName(renderer).ToUtf8String() == Macros.SoftwareRenderer ? owner : OwnerId.None;
        }

        public bool Equals(Renderer other) {
            return _id == other._id;
        }

        public override bool Equals(object? obj) {
            return obj is Renderer other && Equals(other);
        }

        public override int GetHashCode() {
            return _id.GetHashCode();
        }

        public static bool operator ==(Renderer left, Renderer right) {
            return left.Equals(right);
        }

        public static bool operator !=(Renderer left, Renderer right) {
            return !left.Equals(right);
        }

        public override string ToString() {
            return $"{nameof(Renderer)}({_id})";
        }
    }
}

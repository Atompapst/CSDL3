// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using System.Collections.Generic;
using CSDL.Properties;
using CSDL.Video;
using CSDL.Extensions;

namespace CSDL {
    /// <summary>
    ///     The property set understood by <see cref="Tray(TrayCreateProperties)"/>.
    /// </summary>
    /// <seealso cref="CSDL.Internal.Docs.Tray.CreateTrayWithProperties">SDL_CreateTrayWithProperties</seealso>
    public sealed class TrayCreateProperties : PropertyGroup {
        private readonly HashSet<string> _clickCallbackIds = new HashSet<string>();

        /// <inheritdoc cref="CSDL.Props.TrayCreateIconPointer"/>
        public PointerProperty Icon => PropPointer(Props.TrayCreateIconPointer);

        /// <inheritdoc cref="CSDL.Props.TrayCreateTooltipString"/>
        public StringProperty Tooltip => PropString(Props.TrayCreateTooltipString);

        /// <inheritdoc cref="CSDL.Props.TrayCreateLeftclickCallbackPointer"/>
        public PointerProperty LeftClickCallback => PropPointer(Props.TrayCreateLeftclickCallbackPointer);

        /// <inheritdoc cref="CSDL.Props.TrayCreateMiddleclickCallbackPointer"/>
        public PointerProperty MiddleClickCallback => PropPointer(Props.TrayCreateMiddleclickCallbackPointer);

        /// <inheritdoc cref="CSDL.Props.TrayCreateRightclickCallbackPointer"/>
        public PointerProperty RightClickCallback => PropPointer(Props.TrayCreateRightclickCallbackPointer);

        /// <inheritdoc cref="CSDL.Props.TrayCreateUserdataPointer"/>
        public PointerProperty Userdata => PropPointer(Props.TrayCreateUserdataPointer);

        /// <summary>Sets the tray icon from a surface.</summary>
        /// <remarks>SDL only reads the surface while the tray is being created.</remarks>
        public void SetIcon(Surface icon) {
            icon.ThrowIfInvalid(nameof(icon));
            Icon.Set(icon.NativePointer);
        }

        /// <inheritdoc cref="SetClickCallback"/>
        public void SetLeftClickCallback(TrayClickCallback callback, object? userdata = null) {
            SetClickCallback(Props.TrayCreateLeftclickCallbackPointer, nameof(LeftClickCallback), callback, userdata);
        }

        /// <inheritdoc cref="SetClickCallback"/>
        public void SetMiddleClickCallback(TrayClickCallback callback, object? userdata = null) {
            SetClickCallback(Props.TrayCreateMiddleclickCallbackPointer, nameof(MiddleClickCallback), callback, userdata);
        }

        /// <inheritdoc cref="SetClickCallback"/>
        public void SetRightClickCallback(TrayClickCallback callback, object? userdata = null) {
            SetClickCallback(Props.TrayCreateRightclickCallbackPointer, nameof(RightClickCallback), callback, userdata);
        }

        /// <summary>
        ///     Installs a managed click callback: the delegate is rooted for as long as it stays
        ///     registered and its native function pointer is written to the matching property.
        /// </summary>
        /// <remarks>
        ///     <paramref name="userdata"/> is bound to this callback alone. SDL keeps a single
        ///     userdata pointer per tray (<see cref="Userdata"/>), shared by every click callback; the
        ///     managed callbacks installed here do not use it, so each receives its own value and
        ///     replacing one cannot leave another reading a freed handle.
        /// </remarks>
        private void SetClickCallback(string property, string slot, TrayClickCallback callback, object? userdata) {
            ArgumentNullException.ThrowIfNull(callback);

            string id = Tray.ClickCallbackIdFor(Handle, slot);
            CallbackRegistry.Unregister<TrayClickCallback, SDL_TrayClickCallbackNative>(id);
            _clickCallbackIds.Remove(id);

            SDL_TrayClickCallbackNative native = CreateNative(callback, userdata);
            (IntPtr functionPtr, IntPtr _) = CallbackRegistry.Register(id, callback, native);
            _clickCallbackIds.Add(id);

            if (!PropPointer(property).Set(functionPtr)) {
                CallbackRegistry.Unregister<TrayClickCallback, SDL_TrayClickCallbackNative>(id);
                _clickCallbackIds.Remove(id);
                throw new SDLException(property);
            }
        }

        /// <summary>
        ///     The native trampoline for one click callback, with its userdata captured instead of
        ///     read back from SDL's shared pointer.
        /// </summary>
        private static SDL_TrayClickCallbackNative CreateNative(TrayClickCallback callback, object? userdata) {
            return (_, trayPtr) => {
                try {
                    Tray tray = new Tray(trayPtr, HandleKind.Borrowed);
                    try {
                        return callback(userdata, tray);
                    } finally {
                        tray.Dispose();
                    }
                }
                catch (Exception ex) {
                    Log.Error(ex, "Managed callback threw an exception.");
                    return default;
                }
            };
        }

        /// <summary>
        ///     Gives <paramref name="tray"/> its own registration of every click callback in this group.
        /// </summary>
        /// <remarks>
        ///     A copy, not a move: the group still holds the function pointers in its properties, so a
        ///     second tray created from it must find the delegates rooted too. The tray frees its copy
        ///     on <see cref="Tray.Dispose"/>, the group its own on <see cref="Dispose"/>.
        /// </remarks>
        internal void RehomeClickCallbacks(nint tray) {
            foreach (string slot in Tray.ClickSlots) {
                string groupId = Tray.ClickCallbackIdFor(Handle, slot);
                if (!_clickCallbackIds.Contains(groupId)) continue;
                if (!CallbackRegistry.TryGetPublic<TrayClickCallback, SDL_TrayClickCallbackNative>(groupId, out TrayClickCallback? callback)
                    || !CallbackRegistry.TryGetNative<TrayClickCallback, SDL_TrayClickCallbackNative>(groupId, out SDL_TrayClickCallbackNative? native)) {
                    Log.Error($"Tray click callback '{groupId}' vanished before the tray was created.");
                    continue;
                }

                string trayId = Tray.ClickCallbackIdFor(tray, slot);
                // A tray that used to live at this address already dropped its own; anything left
                // over is stale and would otherwise make Register throw.
                CallbackRegistry.Unregister<TrayClickCallback, SDL_TrayClickCallbackNative>(trayId);
                CallbackRegistry.Register(trayId, callback, native);
            }
        }

        /// <remarks>
        ///     Drops the group's own registrations. Trays created from it keep theirs (see
        ///     <see cref="RehomeClickCallbacks"/>) until they are disposed.
        /// </remarks>
        public override void Dispose() {
            foreach (string id in _clickCallbackIds) {
                CallbackRegistry.Unregister<TrayClickCallback, SDL_TrayClickCallbackNative>(id);
            }
            _clickCallbackIds.Clear();
            base.Dispose();
        }
    }
}

// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using CSDL.Extensions;

namespace CSDL {
    /// <summary>
    ///     A menu (or submenu) belonging to a <see cref="Tray"/>.
    /// </summary>
    /// <remarks>
    ///     Unlike most wrappers here this is not an <see cref="IDisposable"/> handle: SDL has no
    ///     "destroy menu" call - a menu lives and dies with the <see cref="Tray"/> (or the
    ///     <see cref="TrayEntry"/>) it was created from.
    /// </remarks>
    public sealed class TrayMenu {
        /// <summary>
        ///     How many submenu levels <see cref="OwnerFor"/> follows. The handle table resolves at most
        ///     eight owners per handle, and every level adds one (the entry the submenu hangs off).
        /// </summary>
        private const int MaxDepth = 8;

        private readonly HandleId<Opaque.SdlTrayMenu> _id;

        /// <summary>
        ///     What SDL destroys this menu together with: its tray, or the entry it is a submenu of.
        /// </summary>
        private readonly OwnerId _owner;

        internal TrayMenu(NativePtr<Opaque.SdlTrayMenu> handle) {
            _owner = OwnerFor(handle);
            _id = HandleTable.AcquireView(handle, _owner);
        }

        /// <exception cref="ObjectDisposedException">The tray or the entry this menu hangs off is gone.</exception>
        private NativePtr<Opaque.SdlTrayMenu> Handle => HandleTable.Resolve(_id);

        /// <summary>
        ///     The owner for a menu and for every entry in it: the tray for a top-level menu, the
        ///     parent entry for a submenu.
        /// </summary>
        /// <remarks>
        ///     SDL destroys a submenu, and every entry in it, when its parent entry is removed, and the
        ///     whole tree when the tray is destroyed. Owning entries by the nearest of the two makes
        ///     either one turn every handle below it stale at once, without anyone keeping a list.
        /// </remarks>
        internal static OwnerId OwnerFor(NativePtr<Opaque.SdlTrayMenu> menu, int depth = 0) {
            if (menu.IsNull || depth >= MaxDepth) {
                return OwnerId.None;
            }

            NativePtr<Opaque.SdlTray> tray = SDL.GetTrayMenuParentTray(menu);
            if (!tray.IsNull) {
                return new Tray(tray, HandleKind.Borrowed).AsOwner;
            }

            NativePtr<Opaque.SdlTrayEntry> entry = SDL.GetTrayMenuParentEntry(menu);
            if (entry.IsNull) {
                return OwnerId.None;
            }

            return new TrayEntry(entry, HandleKind.Borrowed, OwnerFor(SDL.GetTrayEntryParent(entry), depth + 1)).AsOwner;
        }

        /// <summary>The raw native pointer backing this menu, or zero once it was destroyed.</summary>
        public nint NativePointer => HandleTable.PointerOrZero(_id);

        /// <summary>
        ///     Whether this menu still exists - false once its tray or parent entry is gone.
        /// </summary>
        public bool IsValid => HandleTable.IsLive(_id);

        /// <inheritdoc cref="CSDL.Internal.Docs.Tray.InsertTrayEntryAt"/>
        /// <param name="pos">the index to insert at; -1 appends to the end.</param>
        /// <param name="label">the entry's label, or <see langword="null"/> for a separator.</param>
        /// <param name="flags">what kind of entry this is.</param>
        public TrayEntry Insert(int pos, string? label, TrayEntryFlags flags = TrayEntryFlags.Button) {
            NativePtr<Opaque.SdlTrayEntry> entry = SDL.InsertTrayEntryAt(Handle, pos, label, flags)
                .ThrowIfInvalid(nameof(SDL.InsertTrayEntryAt));
            return new TrayEntry(entry, HandleKind.Owned, _owner);
        }

        /// <summary>Appends an entry to the end of this menu.</summary>
        /// <seealso cref="Insert"/>
        public TrayEntry Add(string? label, TrayEntryFlags flags = TrayEntryFlags.Button) {
            return Insert(-1, label, flags);
        }

        /// <summary>Appends a separator (an entry without a label) to the end of this menu.</summary>
        /// <seealso cref="Insert"/>
        public TrayEntry AddSeparator() {
            return Insert(-1, null);
        }

        /// <summary>Appends a checkbox entry to the end of this menu.</summary>
        /// <seealso cref="Insert"/>
        public TrayEntry AddCheckbox(string label, bool @checked = false) {
            TrayEntryFlags flags = TrayEntryFlags.Checkbox;
            if (@checked) {
                flags |= TrayEntryFlags.Checked;
            }
            return Insert(-1, label, flags);
        }

        /// <summary>Appends a submenu entry to the end of this menu and creates its submenu.</summary>
        /// <seealso cref="Insert"/>
        /// <seealso cref="TrayEntry.CreateSubmenu"/>
        public TrayMenu AddSubmenu(string label) {
            TrayEntry entry = Insert(-1, label, TrayEntryFlags.Submenu);
            return entry.CreateSubmenu();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Tray.GetTrayEntries"/>
        /// <remarks>
        ///     The returned entries are views onto SDL's own list - disposing one of them removes the
        ///     entry from the menu, so treat them as borrowed unless that is what you want.
        /// </remarks>
        public TrayEntry[] Entries {
            get {
                int count = 0;
                nint entries = SDL.GetTrayEntries(Handle, NativePtr<int>.FromRef(ref count));
                if (entries == nint.Zero || count <= 0) {
                    return Array.Empty<TrayEntry>();
                }

                NativePtr<nint> list = entries;
                TrayEntry[] result = new TrayEntry[count];
                for (int i = 0; i < count; i++) {
                    result[i] = new TrayEntry(list[i], HandleKind.Borrowed, _owner);
                }
                return result;
            }
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Tray.GetTrayMenuParentTray"/>
        /// <value>The tray this menu belongs to, or <see langword="default"/> if it is a submenu.</value>
        public Tray ParentTray => new Tray(SDL.GetTrayMenuParentTray(Handle), HandleKind.Borrowed);

        /// <inheritdoc cref="CSDL.Internal.Docs.Tray.GetTrayMenuParentEntry"/>
        /// <value>The entry this submenu hangs off, or <see langword="default"/> if it is a tray's top-level menu.</value>
        public TrayEntry ParentEntry {
            get {
                NativePtr<Opaque.SdlTrayEntry> entry = SDL.GetTrayMenuParentEntry(Handle);
                return entry.IsNull
                    ? default
                    : new TrayEntry(entry, HandleKind.Borrowed, OwnerFor(SDL.GetTrayEntryParent(entry)));
            }
        }

        /// <summary>
        ///     Drops the click callback of every entry in <paramref name="menu"/> and its submenus,
        ///     freeing the userdata each one pinned. Call before SDL destroys the tree.
        /// </summary>
        internal static void ReleaseEntryCallbacks(NativePtr<Opaque.SdlTrayMenu> menu, int depth = 0) {
            if (menu.IsNull || depth >= 64) {
                return;
            }

            int count = 0;
            nint entries = SDL.GetTrayEntries(menu, NativePtr<int>.FromRef(ref count));
            if (entries == nint.Zero || count <= 0) {
                return;
            }

            NativePtr<nint> list = entries;
            // Copy first: nothing here changes the menu, but the array is SDL's own.
            nint[] snapshot = new nint[count];
            for (int i = 0; i < count; i++) {
                snapshot[i] = list[i];
            }

            foreach (nint entry in snapshot) {
                CallbackRegistry.Unregister<TrayCallback, SDL_TrayCallbackNative>(TrayEntry.CallbackIdFor(entry));
                ReleaseEntryCallbacks(SDL.GetTraySubmenu(entry), depth + 1);
            }
        }
    }
}

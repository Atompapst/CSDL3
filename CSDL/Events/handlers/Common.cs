// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using System.Threading;

namespace CSDL.EventHandlers.Interfaces {
    public interface IApplicationEvents {
        CommonEvent? LastEvent { get; }
        event Action<CommonEvent>? Any;

        bool HasEvent();
        bool QuitRequested();
        bool Terminating();
        bool LowMemory();
        bool WillEnterBackground();
        bool DidEnterBackground();
        bool WillEnterForeground();
        bool DidEnterForeground();
        bool LocaleChanged();
        bool SystemThemeChanged();
        bool LastWas(EventType type);
    }
}

namespace CSDL.EventHandlers {
    internal sealed class Common : EventHandlerBase, Interfaces.IApplicationEvents {
        private bool _quitRequested;
        private bool _terminating;
        private bool _lowMemory;
        private bool _willEnterBackground;
        private bool _didEnterBackground;
        private bool _willEnterForeground;
        private bool _didEnterForeground;
        private bool _localeChanged;
        private bool _systemThemeChanged;

        // Lifecycle events reach us only through an event watch, which SDL may call on any thread
        // and between two polls. They are parked here and published by the next BeginCycle, so the
        // flags are only ever touched on the polling thread and survive into the frame that reads them.
        private readonly object _pendingLock = new object();
        private int _pendingLifecycle;
        private CommonEvent? _pendingLastEvent;

        private const int PendingTerminating = 1 << 0;
        private const int PendingLowMemory = 1 << 1;
        private const int PendingWillEnterBackground = 1 << 2;
        private const int PendingDidEnterBackground = 1 << 3;
        private const int PendingWillEnterForeground = 1 << 4;
        private const int PendingDidEnterForeground = 1 << 5;

        public event Action<CommonEvent>? Any;

        public CommonEvent? LastEvent { get; private set; }

        internal void Handle(CommonEvent commonEvent) {
            LastEvent = commonEvent;
            MarkDirty();

            switch ((EventType)commonEvent.Type) {
                case EventType.Quit:
                    _quitRequested = true;
                    break;
                case EventType.Terminating:
                    _terminating = true;
                    break;
                case EventType.LowMemory:
                    _lowMemory = true;
                    break;
                case EventType.WillEnterBackground:
                    _willEnterBackground = true;
                    break;
                case EventType.DidEnterBackground:
                    _didEnterBackground = true;
                    break;
                case EventType.WillEnterForeground:
                    _willEnterForeground = true;
                    break;
                case EventType.DidEnterForeground:
                    _didEnterForeground = true;
                    break;
                case EventType.LocaleChanged:
                    _localeChanged = true;
                    break;
                case EventType.SystemThemeChanged:
                    _systemThemeChanged = true;
                    break;
            }

            Any?.Invoke(commonEvent);
        }

        /// <summary>
        ///     Lifecycle events from the event watch. <see cref="Any"/> still fires right away: SDL
        ///     expects e.g. <see cref="EventType.Terminating"/> to be handled within the watch call.
        /// </summary>
        internal void HandleFromWatch(CommonEvent commonEvent) {
            int bit = (EventType)commonEvent.Type switch {
                EventType.Terminating => PendingTerminating,
                EventType.LowMemory => PendingLowMemory,
                EventType.WillEnterBackground => PendingWillEnterBackground,
                EventType.DidEnterBackground => PendingDidEnterBackground,
                EventType.WillEnterForeground => PendingWillEnterForeground,
                EventType.DidEnterForeground => PendingDidEnterForeground,
                _ => 0
            };

            lock (_pendingLock) {
                _pendingLastEvent = commonEvent;
                Volatile.Write(ref _pendingLifecycle, _pendingLifecycle | bit);
            }

            Any?.Invoke(commonEvent);
        }

        protected override bool HasPendingState => Volatile.Read(ref _pendingLifecycle) != 0;

        public bool HasEvent() {
            return LastEvent.HasValue;
        }

        public bool QuitRequested() {
            return _quitRequested;
        }
        public bool Terminating() {
            return _terminating;
        }
        public bool LowMemory() {
            return _lowMemory;
        }
        public bool WillEnterBackground() {
            return _willEnterBackground;
        }
        public bool DidEnterBackground() {
            return _didEnterBackground;
        }
        public bool WillEnterForeground() {
            return _willEnterForeground;
        }
        public bool DidEnterForeground() {
            return _didEnterForeground;
        }
        public bool LocaleChanged() {
            return _localeChanged;
        }
        public bool SystemThemeChanged() {
            return _systemThemeChanged;
        }

        public bool LastWas(EventType type) {
            return LastEvent?.Type == (uint)type;
        }

        protected override void ResetState() {
            int pending;
            CommonEvent? last;
            lock (_pendingLock) {
                pending = _pendingLifecycle;
                last = _pendingLastEvent;
                Volatile.Write(ref _pendingLifecycle, 0);
                _pendingLastEvent = null;
            }
            
            _quitRequested = false;
            _localeChanged = false;
            _systemThemeChanged = false;
            
            _terminating = (pending & PendingTerminating) != 0;
            _lowMemory = (pending & PendingLowMemory) != 0;
            _willEnterBackground = (pending & PendingWillEnterBackground) != 0;
            _didEnterBackground = (pending & PendingDidEnterBackground) != 0;
            _willEnterForeground = (pending & PendingWillEnterForeground) != 0;
            _didEnterForeground = (pending & PendingDidEnterForeground) != 0;

            if (pending != 0) {
                LastEvent = last;
                MarkDirty(); // damit die Flags im übernächsten Frame wieder zurückgesetzt werden
            }
        }
    }
}

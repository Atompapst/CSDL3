// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using System.Runtime.ExceptionServices;
using CSDL.Extensions;

namespace CSDL {
    public static class Init {
        private static Threads.InitState _state;

        /// <summary>
        /// Raised when the initialization process is completed successfully.
        /// This event is invoked internally when all required subsystems are initialized.
        /// </summary>
        /// <remarks>
        /// Subscribers to this event can perform actions or execute logic upon the successful initialization
        /// of the system. It is triggered only once during the lifecycle of the application.
        /// </remarks>
        /// <seealso cref="CSDL.Init.Initialize"/>
        /// <seealso cref="CSDL.Init.InitSubSystem"/>
        public static event Action? OnInit;

        /// <summary>
        /// Raised when the quit process is triggered.
        /// This event is invoked internally during the shutdown sequence of the application.
        /// </summary>
        /// <remarks>
        /// Subscribers to this event can perform necessary cleanup or resource disposal
        /// operations prior to application termination. It is typically called once
        /// when the application is exiting and may include cleanup of subsystems and resources.
        /// </remarks>
        /// <seealso cref="CSDL.Init.Quit"/>
        /// <seealso cref="CSDL.Hints.DisposeAll"/>
        public static event Action? OnQuit;

        /// <summary>
        ///     Raised after the wrapper successfully initialized subsystems, with the flags it asked for.
        ///     Lets wrapper state that SDL drops on teardown (event watches, filters) be put back.
        /// </summary>
        internal static event Action<InitFlags>? SubSystemsInitialized;

        /// <summary>
        ///     Raised after the wrapper quit SDL or a subsystem, once SDL can no longer call back
        ///     into anything it was tearing down. <see cref="OnQuit"/> runs too early for that:
        ///     SDL_Quit still dispatches events (window destruction, device removal) to watches.
        /// </summary>
        internal static event Action? SubSystemsQuit;

        private const string MainThreadCallbackPrefix = "MainThread:";

        static Init() {
            _state = new Threads.InitState();
            SubSystemsQuit += ReleaseCanceledMainThreadCallbacks;
        }

        /// <summary>
        ///     SDL_QuitEvents cancels every main-thread callback still queued without calling it, so
        ///     the registration a <c>waitComplete: false</c> call left behind would never be freed.
        ///     (A waiting caller sees the failure and drops its own.)
        /// </summary>
        private static void ReleaseCanceledMainThreadCallbacks() {
            if ((SDL.WasInit(InitFlags.Events) & InitFlags.Events) != 0) {
                return;
            }

            CallbackRegistry.UnregisterByPrefix<MainThreadCallback, SDL_MainThreadCallbackNative>(MainThreadCallbackPrefix);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Init.IsMainThread"/>
        public static bool IsMainThread => SDL.IsMainThread();

        /// <inheritdoc cref="CSDL.Internal.Docs.Init.WasInit"/>
        public static InitFlags Initialized => SDL.WasInit(0);

        public static bool IsInitialized => Initialized != 0;

        /// <inheritdoc cref="CSDL.Internal.Docs.Init.SetAppMetadata"/>
        public static bool SetAppMetadata(string appname, string appversion, string appidentifier) {
            return SDL.SetAppMetadata(appname, appversion, appidentifier).LogIfFalse();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Init.RunOnMainThread"/>
        public static void RunOnMainThread(MainThreadCallback callback, object userdata, bool waitComplete) {
            ArgumentNullException.ThrowIfNull(callback);

            string id = MainThreadCallbackPrefix + Guid.NewGuid();
            SDL_MainThreadCallbackNative callbackWrapper = MainThreadCallbackWrapper.Create(callback);
            SDL_MainThreadCallbackNative cb = userDataPtr => {
                try {
                    callbackWrapper(userDataPtr);
                }
                finally {
                    // SDL owns the queued callback until it has been invoked. Keep the
                    // delegate and userdata alive until then, including waitComplete:false.
                    CallbackRegistry.Unregister<MainThreadCallback, SDL_MainThreadCallbackNative>(id);
                }
            };

            (IntPtr _, IntPtr userdataPtr) =
                CallbackRegistry.Register<MainThreadCallback, SDL_MainThreadCallbackNative>(id, callback, cb, userdata);

            CBool ok = SDL.RunOnMainThread(cb, userdataPtr, waitComplete);
            if (!ok) {
                CallbackRegistry.Unregister<MainThreadCallback, SDL_MainThreadCallbackNative>(id);
            }
            ok.ThrowIfFalse(nameof(SDL.RunOnMainThread));
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Init.SdlInit"/>
        public static bool Initialize(InitFlags flags) {
            return InitMissing(flags);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Init.InitSubSystem"/>
        public static bool InitSubSystem(InitFlags flags) {
            return InitMissing(flags);
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Init.QuitSubSystem"/>
        public static void QuitSubSystem(InitFlags flags) {
            if (flags == 0) {
                return;
            }
            SDL.QuitSubSystem(flags);
            SubSystemsQuit?.Invoke();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Init.Quit"/>
        /// Additional calls <see cref="OnQuit">OnQuit</see>
        public static void Quit() {
            if (!_state.ShouldQuit && Initialized == 0) {
                return;
            }

            ExceptionDispatchInfo? callbackException = null;

            try {
                callbackException = PrepareQuit();
                SDL.Quit();
            }
            finally {
                FinishQuit();
            }

            callbackException?.Throw();
        }

        /// <summary>Set between <see cref="BeginExternalQuit"/> and <see cref="EndExternalQuit"/>.</summary>
        private static bool _externalQuitPending;

        /// <summary>
        ///     The part of <see cref="Quit"/> that has to run while SDL is still up, for a caller
        ///     that is about to see SDL_Quit run without going through <see cref="Quit"/>:
        ///     SDL_QuitMainCallbacks calls it straight after SDL_AppQuit.
        /// </summary>
        /// <returns>Whatever an <see cref="OnQuit"/> handler threw, or <see langword="null"/>.</returns>
        internal static ExceptionDispatchInfo? BeginExternalQuit() {
            if (!_state.ShouldQuit && Initialized == 0) {
                return null;
            }

            _externalQuitPending = true;
            return PrepareQuit();
        }

        /// <summary>The rest of <see cref="Quit"/>, once SDL_Quit has run outside of it.</summary>
        internal static void EndExternalQuit() {
            if (!_externalQuitPending) {
                return;
            }

            _externalQuitPending = false;
            FinishQuit();
        }

        private static ExceptionDispatchInfo? PrepareQuit() {
            ExceptionDispatchInfo? callbackException = null;
            try {
                OnQuit?.Invoke();
            } catch (Exception ex) {
                callbackException = ExceptionDispatchInfo.Capture(ex);
            }
            HandleTable.ReportLeaks();
            // Before SDL_Quit: it unloads the async IO backend the reaper queue lives on.
            File.AsyncIOReaper.Shutdown();
            return callbackException;
        }

        private static void FinishQuit() {
            HandleTable.Reset();
            _state.SetFalse();
            SubSystemsQuit?.Invoke();
        }

        /// <inheritdoc cref="CSDL.Internal.Docs.Init.WasInit"/>
        /// <seealso cref="AreAllInitialized"/>
        /// <seealso cref="IsAnyInitialized"/>
        public static InitFlags WasInit(InitFlags flags = 0) {
            return SDL.WasInit(flags);
        }

        /// <summary>
        /// Determines if all specified initialization flags are set.
        /// </summary>
        /// <param name="flags">The initialization flags to check. If set to 0, checks if any module is initialized.</param>
        /// <returns>True if all specified flags are initialized; otherwise, false.</returns>
        /// <seealso cref="IsAnyInitialized"/>
        /// <seealso cref="WasInit"/>
        public static bool AreAllInitialized(InitFlags flags) {
            return flags == 0
                ? IsInitialized
                : (SDL.WasInit(flags) & flags) == flags;
        }

        /// <summary>
        /// Checks whether any of the specified initialization flags are set or if any module is initialized.
        /// </summary>
        /// <param name="flags">
        /// The initialization flags to check. If set to 0, the method determines whether any module is initialized.
        /// </param>
        /// <returns>
        /// True if any of the specified flags are initialized, or if any module is initialized when flags are 0; otherwise, false.
        /// </returns>
        /// <seealso cref="AreAllInitialized"/>
        /// <seealso cref="WasInit"/>
        public static bool IsAnyInitialized(InitFlags flags) {
            return flags == 0
                ? IsInitialized
                : (SDL.WasInit(flags) & flags) != 0;
        }

        private static bool InitMissing(InitFlags flags) {
            if (flags == 0) {
                return false;
            }

            InitFlags missing = flags & ~Initialized;

            if (missing == 0) {
                return false;
            }

            bool firstInitThroughWrapper = _state.ShouldInit;

            try {
                if (Initialized == 0) {
                    InitCore(missing, SDL.Init, nameof(SDL.Init));
                } else {
                    InitCore(missing, SDL.InitSubSystem, nameof(SDL.InitSubSystem));
                }
            } catch when (firstInitThroughWrapper) {
                // ShouldInit left the state at INITIALIZING; every later ShouldInit/ShouldQuit
                // would wait for that transition to finish, forever.
                _state.SetFalse();
                throw;
            }

            _state.SetTrue();

            SubSystemsInitialized?.Invoke(missing);

            if (firstInitThroughWrapper) {
                OnInit?.Invoke();
            }

            return true;
        }

        private static void InitCore(InitFlags flags, Func<InitFlags, CBool> initFunc, string operation) {
            initFunc(flags).ThrowIfFalse(operation);
        }
    }
}

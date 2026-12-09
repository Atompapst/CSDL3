// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System.Collections.Generic;

namespace CSDL.GPU {
    /// <summary>
    ///     Which devices have claimed which window, so that a window can be released from them
    ///     before it is destroyed.
    /// </summary>
    /// <remarks>
    ///     SDL_DestroyWindow does not release GPU claims. A device that still holds one releases it
    ///     when it is destroyed - and reads the window to do so (SDL_gpu_vulkan.c VULKAN_DestroyDevice
    ///     calls VULKAN_ReleaseWindow, which calls SDL_GetWindowProperties). Destroying the window
    ///     first therefore leaves the device with a pointer to a freed window. Keyed by the window
    ///     pointer, because that is all a window that is going away can still offer; the devices are
    ///     table ids, so a device that died in the meantime is simply skipped.
    /// </remarks>
    internal static class GPUWindowClaims {
        private static readonly Dictionary<nint, List<HandleId<Opaque.SdlGPUDevice>>> Claims =
            new Dictionary<nint, List<HandleId<Opaque.SdlGPUDevice>>>();

        internal static void Add(HandleId<Opaque.SdlGPUDevice> device, nint window) {
            lock (Claims) {
                if (!Claims.TryGetValue(window, out List<HandleId<Opaque.SdlGPUDevice>>? devices)) {
                    devices = new List<HandleId<Opaque.SdlGPUDevice>>(1);
                    Claims[window] = devices;
                }

                if (!devices.Contains(device)) devices.Add(device);
            }
        }

        internal static bool IsClaimed(nint window) {
            lock (Claims) {
                return Claims.ContainsKey(window);
            }
        }

        internal static void Remove(HandleId<Opaque.SdlGPUDevice> device, nint window) {
            lock (Claims) {
                if (!Claims.TryGetValue(window, out List<HandleId<Opaque.SdlGPUDevice>>? devices)) return;
                devices.Remove(device);
                if (devices.Count == 0) Claims.Remove(window);
            }
        }

        /// <summary>
        ///     Forgets every claim of a device that is about to be destroyed - SDL releases them
        ///     itself as part of that, while the windows are still alive.
        /// </summary>
        internal static void Forget(HandleId<Opaque.SdlGPUDevice> device) {
            lock (Claims) {
                List<nint>? emptied = null;
                foreach (KeyValuePair<nint, List<HandleId<Opaque.SdlGPUDevice>>> claim in Claims) {
                    if (claim.Value.Remove(device) && claim.Value.Count == 0) {
                        (emptied ??= new List<nint>()).Add(claim.Key);
                    }
                }

                if (emptied == null) return;
                foreach (nint window in emptied) Claims.Remove(window);
            }
        }

        /// <summary>
        ///     Releases <paramref name="window"/> from every live device that claimed it. Called right
        ///     before SDL destroys the window.
        /// </summary>
        internal static void ReleaseAll(nint window) {
            List<HandleId<Opaque.SdlGPUDevice>>? devices;
            lock (Claims) {
                if (!Claims.Remove(window, out devices)) return;
            }

            NativePtr<Opaque.SdlWindow> windowHandle = new NativePtr<Opaque.SdlWindow>(window);
            foreach (HandleId<Opaque.SdlGPUDevice> device in devices) {
                nint devicePointer = HandleTable.PointerOrZero(device);
                if (devicePointer == 0) continue;
                SDL.ReleaseWindowFromGPUDevice(new NativePtr<Opaque.SdlGPUDevice>(devicePointer), windowHandle);
            }
        }
    }
}

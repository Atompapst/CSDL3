// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using CSDL;
using CSDL.GPU;
using CSDL.Video;
using CSDL3.Tests.TestSupport;
using Assert = Xunit.Assert;

namespace CSDL3.Tests {
    /// <summary>
    ///     Generated code checked against native SDL - the defects here all came from CSDL.CodeGen.
    /// </summary>
    [Collection(SdlCollection.Name)]
    public sealed class CodeGenRegressionTests {
        [Fact]
        public void PixelMacros_AgreeWithSdlForEveryNonFourccFormat() {
            int compared = 0;
            foreach (PixelFormat format in Enum.GetValues<PixelFormat>()) {
                uint value = (uint)format;
                if (format == PixelFormat.Unknown || CSDL.Video.Macros.IspixelformatFourcc(value)) continue;

                PixelFormatDetails details;
                try {
                    details = format.GetDetails();
                } catch (SDLException) {
                    continue; // newer than the bundled runtime
                }

                // SDL_BYTESPERPIXEL is 0 below 8 bits; the details round up to a whole byte.
                uint expectedBytes = details.BitsPerPixel < 8 ? 0u : details.BytesPerPixel;
                Assert.True(expectedBytes == CSDL.Video.Macros.Bytesperpixel(value), $"{format}: bytes per pixel");
                // Masks only exist up to 32 bits (RGBA64 has alpha but no Amask).
                if (details.BytesPerPixel <= 4) {
                    Assert.True((details.Amask != 0) == CSDL.Video.Macros.IspixelformatAlpha(value), $"{format}: alpha");
                }
                compared++;
            }

            Assert.True(compared > 30, $"only {compared} formats compared");
        }

        [Fact]
        public void PixelMacros_MatchSdlPixelsH() {
            // The 8888 formats store 24 bits but take 4 bytes; Bitsperpixel / 8 said 3.
            Assert.Equal(4u, CSDL.Video.Macros.Bytesperpixel((uint)PixelFormat.Xrgb8888));
            // FourCC formats have no byte count field; SDL hardcodes 2 for the packed YUV ones.
            Assert.Equal(2u, CSDL.Video.Macros.Bytesperpixel((uint)PixelFormat.Yuy2));
            Assert.Equal(2u, CSDL.Video.Macros.Bytesperpixel((uint)PixelFormat.P010));
            Assert.Equal(1u, CSDL.Video.Macros.Bytesperpixel((uint)PixelFormat.Nv12));

            // An array format's order is an ArrayOrder; BGR24 has no alpha even though its order
            // value equals PackedOrder.Argb.
            Assert.False(CSDL.Video.Macros.IspixelformatAlpha((uint)PixelFormat.Bgr24));
            Assert.True(CSDL.Video.Macros.IspixelformatAlpha((uint)PixelFormat.Argb8888));

            Assert.True(CSDL.Video.Macros.Ispixelformat10BIT((uint)PixelFormat.Xrgb2101010));
            Assert.False(CSDL.Video.Macros.Ispixelformat10BIT((uint)PixelFormat.Xrgb8888));

            // A FourCC code is no indexed/packed/array format, whatever its bits happen to look like.
            foreach (PixelFormat fourcc in new[] { PixelFormat.Yuy2, PixelFormat.Nv12, PixelFormat.P010 }) {
                uint value = (uint)fourcc;
                Assert.False(CSDL.Video.Macros.IspixelformatIndexed(value) || CSDL.Video.Macros.IspixelformatPacked(value)
                             || CSDL.Video.Macros.IspixelformatArray(value) || CSDL.Video.Macros.IspixelformatFloat(value), fourcc.ToString());
            }
        }

        [Fact]
        public void GPUTextureFormat_IncludesTheAstcFormats() {
            // SDL_GPU_TEXTUREFORMAT_ASTC_4x4_UNORM is the 64th entry; the generator dropped every
            // member with a lowercase letter in its name, cutting the enum off before it.
            Assert.Equal(63, (int)GPUTextureFormat.Astc4x4Unorm);
            Assert.Equal(104, (int)GPUTextureFormat.Astc12x12Float);
            Assert.Equal(16u, CSDL.GPU.SDL.GPUTextureFormatTexelBlockSize(GPUTextureFormat.Astc4x4Unorm));
            Assert.Equal(16u, CSDL.GPU.SDL.GPUTextureFormatTexelBlockSize(GPUTextureFormat.Astc12x12Float));
        }

        [Fact]
        public void MessageBoxColorScheme_HoldsAllFiveColors() {
            // SDL_MessageBoxColor colors[SDL_MESSAGEBOX_COLOR_COUNT]: the symbolic length used to
            // shrink the array to one element.
            Assert.Equal(5 * Unsafe.SizeOf<MessageBoxColor>(), Unsafe.SizeOf<MessageBoxColorScheme>());
            Assert.Equal(15, Marshal.SizeOf<MessageBoxColorScheme>());
        }

        [Fact]
        public void NativeCallbacks_MarshalBoolAsOneByte() {
            MethodInfo permission = typeof(SDL_RequestAndroidPermissionCallbackNative).GetMethod("Invoke")!;
            Assert.Equal(UnmanagedType.U1, permission.GetParameters()[2].GetCustomAttribute<MarshalAsAttribute>()?.Value);

            MethodInfo filter = typeof(SDL_EventFilterNative).GetMethod("Invoke")!;
            Assert.Equal(UnmanagedType.U1, filter.ReturnParameter.GetCustomAttribute<MarshalAsAttribute>()?.Value);
        }

        [Fact]
        public void NativeCallbacks_PassVoidPointerHandlesAsPointers() {
            // SDL_EGLDisplay/SDL_EGLConfig are void*; the empty marker struct went by value instead.
            ParameterInfo[] parameters = typeof(CSDL.Video.SDL_EGLIntArrayCallbackNative).GetMethod("Invoke")!.GetParameters();
            Assert.Equal(typeof(nint), parameters[1].ParameterType);
            Assert.Equal(typeof(nint), parameters[2].ParameterType);

            // SDL_EGLAttrib is intptr_t.
            Assert.Equal(IntPtr.Size, Unsafe.SizeOf<EGLAttrib>());
        }

        [Fact]
        public void ThrowingCallbacks_ReportFailureInsteadOfCarryingOn() {
            // 0 is SDL_ASSERTION_RETRY: SDL would re-run the failed assertion forever.
            SDL_AssertionHandlerNative assertion = AssertionHandlerWrapper.Create(Throw<AssertState>);
            Assert.Equal(AssertState.Abort, assertion(0, 0));

            // 0 is SDL_APP_CONTINUE: the app kept running as if the iteration had succeeded.
            SDL_AppIterate_funcNative iterate = AppIterateFuncWrapper.Create(_ => throw new InvalidOperationException("test"));
            Assert.Equal(AppResult.Failure, iterate(0));
        }

        private static T Throw<T>(in AssertData data, object? userData) {
            throw new InvalidOperationException("test");
        }
    }
}

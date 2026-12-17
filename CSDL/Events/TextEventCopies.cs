// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;
using System.Runtime.InteropServices;

namespace CSDL {
    // The strings in text events are SDL temporary memory: SDL frees them on the next
    // SDL_PumpEvents, which SDL_PollEvent runs on every call. Event structs that outlive the
    // poll (the handlers' Last* properties) therefore have to point at a copy instead.

    public partial struct TextInputEvent {
        internal readonly nint TextPointer => _text;

        internal readonly TextInputEvent WithTextPointer(nint text) {
            TextInputEvent copy = this;
            copy._text = text;
            return copy;
        }
    }

    public partial struct TextEditingEvent {
        internal readonly nint TextPointer => _text;

        internal readonly TextEditingEvent WithTextPointer(nint text) {
            TextEditingEvent copy = this;
            copy._text = text;
            return copy;
        }
    }

    public partial struct TextEditingCandidatesEvent {
        internal readonly nint CandidatesPointer => _candidates;

        internal readonly TextEditingCandidatesEvent WithCandidatesPointer(nint candidates) {
            TextEditingCandidatesEvent copy = this;
            copy._candidates = candidates;
            return copy;
        }
    }

    /// <summary>
    ///     One native copy of a UTF-8 string or string array, owned by whoever holds this and
    ///     replaced (the previous copy freed) on every <c>Replace*</c> call.
    /// </summary>
    internal sealed unsafe class OwnedNativeText {
        private void* _block;

        /// <summary>Copies a NUL-terminated UTF-8 string; returns the copy, or 0 for a null source.</summary>
        public nint ReplaceWithString(nint utf8) {
            void* copy = null;
            if (utf8 != 0) {
                ReadOnlySpan<byte> source = MemoryMarshal.CreateReadOnlySpanFromNullTerminated((byte*)utf8);
                copy = NativeMemory.Alloc((nuint)source.Length + 1);
                source.CopyTo(new Span<byte>(copy, source.Length));
                ((byte*)copy)[source.Length] = 0;
            }
            Swap(copy);
            return (nint)copy;
        }

        /// <summary>
        ///     Copies an array of <paramref name="count"/> NUL-terminated UTF-8 strings into one block
        ///     (pointer table first, then the strings); returns the table, or 0 for a null source.
        /// </summary>
        public nint ReplaceWithStringArray(nint array, int count) {
            if (array == 0 || count <= 0) {
                Swap(null);
                return 0;
            }

            nint* sources = (nint*)array;
            nuint tableSize = (nuint)count * (nuint)sizeof(nint);
            nuint total = tableSize;
            for (int i = 0; i < count; i++) {
                if (sources[i] != 0) {
                    total += (nuint)MemoryMarshal.CreateReadOnlySpanFromNullTerminated((byte*)sources[i]).Length + 1;
                }
            }

            void* block = NativeMemory.Alloc(total);
            nint* table = (nint*)block;
            byte* cursor = (byte*)block + tableSize;
            for (int i = 0; i < count; i++) {
                if (sources[i] == 0) {
                    table[i] = 0;
                    continue;
                }
                ReadOnlySpan<byte> source = MemoryMarshal.CreateReadOnlySpanFromNullTerminated((byte*)sources[i]);
                source.CopyTo(new Span<byte>(cursor, source.Length));
                cursor[source.Length] = 0;
                table[i] = (nint)cursor;
                cursor += source.Length + 1;
            }

            Swap(block);
            return (nint)block;
        }

        private void Swap(void* block) {
            void* previous = _block;
            _block = block;
            if (previous != null) {
                NativeMemory.Free(previous);
            }
        }
    }
}

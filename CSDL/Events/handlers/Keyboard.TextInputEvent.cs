// SPDX-FileCopyrightText: 2026 Christof Ignacy
// SPDX-License-Identifier: Zlib

using System;

namespace CSDL.EventHandlers.Interfaces {
    public partial interface IKeyboardEvents {
        /// <summary>
        /// The most recent text input event. Unlike the event passed to <see cref="TextInput"/>, whose
        /// text SDL frees on the next poll, this one carries its own copy of the text, which stays
        /// valid until the next text input event is handled.
        /// </summary>
        TextInputEvent? LastTextInput { get; }
        int TextInputCount { get; }

        event Action<TextInputEvent>? TextInput;
    }
}

namespace CSDL.EventHandlers {
    internal sealed partial class Keyboard {
        private Counter _textInputCount;
        private readonly OwnedNativeText _lastTextInputText = new OwnedNativeText();

        public TextInputEvent? LastTextInput { get; private set; }
        public int TextInputCount => _textInputCount;

        public event Action<TextInputEvent>? TextInput;

        internal void Handle(TextInputEvent e) {
            LastTextInput = e.WithTextPointer(_lastTextInputText.ReplaceWithString(e.TextPointer));
            IncrementCounter(ref _textInputCount);

            TextInput?.Invoke(e);
        }

        partial void ResetTextInputState() {
            if (!_textInputCount.HasEvents) return;
            _textInputCount.Reset();
        }
    }
}

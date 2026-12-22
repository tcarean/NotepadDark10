// SPDX-License-Identifier: GPL-3.0-or-later
//
// Copyright (C) 2026 Tudor Carean
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program.  If not, see <https://www.gnu.org/licenses/>.

using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using NotepadDark10.App.Controls;
using NotepadDark10.App.Themes;
using NotepadDark10.Core.Editing;
using NotepadDark10.Core.Text;
using Xunit;

namespace NotepadDark10.UiTests.Controls;

/// <summary>
/// A <see cref="TextArea"/> laid out in Notepad's measured size and never shown, with a colour of
/// its own for each theme key, an editor and a clipboard in memory. It takes keys and text as WPF
/// events, from a keyboard whose Ctrl, Shift and Alt the test holds.
/// </summary>
internal sealed class TextAreaStage : IDisposable
{
    /// <summary>The colour of each key, none of them a mix of two others.</summary>
    public static readonly IReadOnlyDictionary<string, Color> Colors = new Dictionary<string, Color>
    {
        [ThemeKeys.TextAreaBackground] = Color.FromRgb(255, 255, 255),
        [ThemeKeys.TextAreaText] = Color.FromRgb(0, 0, 0),
        [ThemeKeys.TextAreaCaret] = Color.FromRgb(255, 0, 0),
        [ThemeKeys.TextAreaSelection] = Color.FromRgb(0, 0, 255),
        [ThemeKeys.TextAreaInactiveSelection] = Color.FromRgb(0, 128, 0),
        [ThemeKeys.TextAreaSelectedText] = Color.FromRgb(255, 255, 0),
    };

    /// <summary>Gives the events the source WPF asks for; it has no visible window.</summary>
    private readonly HwndSource source;

    /// <summary>What the control stands in, with the colours.</summary>
    private readonly Grid root = new();

    /// <summary>The keyboard.</summary>
    private readonly HeldKeys keyboard = new();

    /// <summary>The display's scaling.</summary>
    private readonly double scale;

    /// <summary>Lays a text area out.</summary>
    /// <param name="text">The editor's text.</param>
    /// <param name="scale">The display's scaling; the size in pixels grows with it.</param>
    public TextAreaStage(string text = "", double scale = 1)
        : this(TextDocument.CreateEmpty(1252), text, scale)
    {
    }

    /// <summary>Lays out a text area that shows a document, a file's for instance.</summary>
    /// <param name="document">The document, which the test disposes.</param>
    /// <param name="limits">The sizes past which an edit is refused; null for the requirements'.</param>
    public TextAreaStage(TextDocument document, EditorLimits? limits = null)
        : this(document, string.Empty, 1, limits)
    {
    }

    /// <summary>Lays a text area out.</summary>
    /// <param name="document">The editor's text before anything is typed.</param>
    /// <param name="text">What is typed into it.</param>
    /// <param name="scale">The display's scaling.</param>
    /// <param name="limits">The sizes past which an edit is refused; null for the requirements'.</param>
    private TextAreaStage(TextDocument document, string text, double scale, EditorLimits? limits = null)
    {
        this.scale = scale;
        source = new HwndSource(new HwndSourceParameters("TextAreaStage") { WindowStyle = 0 });
        VisualTreeHelper.SetRootDpi(root, new DpiScale(scale, scale));
        VisualTreeHelper.SetRootDpi(Area, new DpiScale(scale, scale));
        foreach ((string key, Color color) in Colors)
        {
            root.Resources.Add(key, new SolidColorBrush(color));
        }

        Editor = new Editor(document, limits);
        Editor.TypeText(text);
        Editor.MoveToStart(extend: false);
        root.Children.Add(Area);
        Area.Attach(Editor, Clipboard);
        Update();
    }

    /// <summary>The control.</summary>
    public ActiveTextArea Area { get; } = new();

    /// <summary>Its editor.</summary>
    public Editor Editor { get; }

    /// <summary>Its clipboard.</summary>
    public MemoryClipboard Clipboard { get; } = new();

    /// <summary>The whole text, with [ and ] around the selection or | at the caret.</summary>
    public string State
    {
        get
        {
            char[] chars = new char[(Editor.Document.Length * 2) + 8];
            string text = new(chars, 0, new DocumentReader(Editor.Document).ReadChars(0, chars, out _));
            return Editor.HasSelection
                ? text.Insert((int)Editor.SelectionEnd, "]").Insert((int)Editor.SelectionStart, "[")
                : text.Insert((int)Editor.Caret, "|");
        }
    }

    /// <summary>Runs the layout pass a change has asked for.</summary>
    public void Update()
    {
        Size size = new(767, 524);
        root.Measure(size);
        root.Arrange(new Rect(size));
        root.UpdateLayout();
    }

    /// <summary>Lets the dispatcher run what a worker posted, until no move or row waits for a long line's map, and lays out again.</summary>
    /// <param name="most">The longest wait.</param>
    public void WaitForMaps(TimeSpan most)
    {
        Stopwatch waited = Stopwatch.StartNew();
        while (Area.View!.IsWaiting)
        {
            Assert.True(waited.Elapsed < most, $"no map came back in {most}");
            Thread.Yield();
            DispatcherFrame frame = new();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, () => frame.Continue = false);
            Dispatcher.PushFrame(frame);
        }

        Update();
    }

    /// <summary>Selects a range, the caret at its second end.</summary>
    /// <param name="anchor">The first end.</param>
    /// <param name="caret">The second.</param>
    public void Select(long anchor, long caret)
    {
        Editor.MoveTo(anchor, extend: false);
        Editor.MoveTo(caret, extend: true);
        Update();
    }

    /// <summary>Presses a key.</summary>
    /// <param name="key">The key.</param>
    /// <param name="held">What is held with it.</param>
    /// <returns>Whether the control took it.</returns>
    public bool Press(Key key, ModifierKeys held = ModifierKeys.None)
    {
        keyboard.Held = held;
        KeyEventArgs e = new(keyboard, source, 0, key) { RoutedEvent = Keyboard.KeyDownEvent };
        Area.RaiseEvent(e);
        Update();
        return e.Handled;
    }

    /// <summary>Sends text as Windows does once the keys have made it.</summary>
    /// <param name="text">The text.</param>
    /// <param name="control">Characters that come with Ctrl held.</param>
    public void Type(string text, string control = "")
    {
        Area.RaiseEvent(new TextCompositionEventArgs(keyboard, new MadeText(Area, text, control)) { RoutedEvent = TextCompositionManager.TextInputEvent });
        Update();
    }

    /// <summary>Draws the control into pixels.</summary>
    /// <returns>The colour at a device pixel.</returns>
    public Func<int, int, Color> Draw()
    {
        Update();
        int width = (int)Math.Round(767 * scale);
        int height = (int)Math.Round(524 * scale);
        RenderTargetBitmap bitmap = new(width, height, 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        bitmap.Render(Area);
        byte[] pixels = new byte[width * height * 4];
        bitmap.CopyPixels(pixels, width * 4, 0);
        return (x, y) =>
        {
            int at = ((y * width) + x) * 4;
            return Color.FromRgb(pixels[at + 2], pixels[at + 1], pixels[at]);
        };
    }

    /// <inheritdoc/>
    public void Dispose() => source.Dispose();

    /// <summary>A text area that has the keyboard when the test says so, as none in the gate may take it.</summary>
    public sealed class ActiveTextArea : TextArea
    {
        /// <summary>Whether it has the keyboard.</summary>
        public bool Active { get; set; } = true;

        /// <inheritdoc/>
        internal override bool IsActive => Active;
    }

    /// <summary>A clipboard in memory.</summary>
    public sealed class MemoryClipboard : IClipboard
    {
        /// <summary>What it holds.</summary>
        public string? Held { get; set; }

        /// <inheritdoc/>
        public bool HasText => Held is not null;

        /// <inheritdoc/>
        public string? GetText() => Held;

        /// <inheritdoc/>
        public bool SetText(string text)
        {
            Held = text;
            return true;
        }
    }

    /// <summary>A keyboard on which only what the test holds is down.</summary>
    internal sealed class HeldKeys() : KeyboardDevice(InputManager.Current)
    {
        /// <summary>What is held.</summary>
        public ModifierKeys Held { get; set; }

        /// <inheritdoc/>
        protected override KeyStates GetKeyStatesFromSystem(Key key)
        {
            ModifierKeys of = key switch
            {
                Key.LeftCtrl => ModifierKeys.Control,
                Key.LeftShift => ModifierKeys.Shift,
                Key.LeftAlt => ModifierKeys.Alt,
                _ => ModifierKeys.None,
            };
            return (of & Held) != 0 ? KeyStates.Down : KeyStates.None;
        }
    }

    /// <summary>Text the keys have made.</summary>
    private sealed class MadeText : TextComposition
    {
        /// <summary>Makes it.</summary>
        /// <param name="target">The control it goes to.</param>
        /// <param name="text">The text.</param>
        /// <param name="control">Characters that came with Ctrl held.</param>
        public MadeText(IInputElement target, string text, string control)
            : base(InputManager.Current, target, text) => ControlText = control;
    }
}

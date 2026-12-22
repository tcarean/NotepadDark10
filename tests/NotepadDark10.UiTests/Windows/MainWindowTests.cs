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

using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using NotepadDark10.App.Windows;
using NotepadDark10.Core.Shell;
using NotepadDark10.UiTests.Controls;
using Xunit;

namespace NotepadDark10.UiTests.Windows;

/// <summary>The main window, built on the STA thread and never shown, with fake services.</summary>
[Collection(OnStaThread.Name)]
public class MainWindowTests
{
    [Fact]
    public void MainWindow_HasTheUntitledTitle()
    {
        string title = Ui.Run(() =>
        {
            MainWindow window = new();
            try
            {
                return window.Title;
            }
            finally
            {
                window.Close();
            }
        });

        Assert.Equal("Untitled - Notepad Dark for Windows 10", title);
    }

    /// <summary>The menu bar shows the definition's texts, with WPF's mark before each access key, and its shortcuts.</summary>
    [Fact]
    public void R008_TheMenuBar_ShowsEachText_AccessKeyAndShortcut_OfTheDefinition()
    {
        Ui.Run(() =>
        {
            using Stage stage = new();

            Assert.Equal(["_File", "_Edit", "F_ormat", "_View", "_Help"], stage.Window.MenuBar.Items.Cast<MenuItem>().Select(i => i.Header));
            Assert.Equal(Describe(MenuDefinition.MenuBar), Describe(stage.Window.MenuBar.Items));
            MenuItem edit = (MenuItem)stage.Window.MenuBar.Items[1]!;
            MenuItem find = (MenuItem)edit.Items[8]!;
            Assert.Equal(("_Find...", "Ctrl+F", (object)CommandId.Find), (find.Header, find.InputGestureText, find.Tag));
        });
    }

    [Fact]
    public void R012_TheTextAreasContextMenu_ShowsTheDefinitionsSixItems()
    {
        Ui.Run(() =>
        {
            using Stage stage = new();

            Assert.Same(stage.Window.TextAreaContextMenu, stage.Window.TextHost.TextArea.ContextMenu);
            Assert.Equal(
                "_Undo|-|Cu_t|_Copy|_Paste|_Delete|-|Select _All",
                string.Join('|', stage.Window.TextAreaContextMenu.Items.Cast<object>().Select(i => i is MenuItem m ? (string)m.Header : "-")));
        });
    }

    /// <summary>Every accelerator of the table is taken by the window before the text area, as Notepad's come first.</summary>
    [Fact]
    public void R010_EveryAccelerator_IsTakenByTheWindow()
    {
        Ui.Run(() =>
        {
            foreach (Accelerator accelerator in Accelerators.All)
            {
                using Stage stage = new();
                Assert.True(stage.Press(KeyInterop.KeyFromVirtualKey(accelerator.VirtualKey), ToWpf(accelerator.Modifiers)), accelerator.ToString());
            }
        });
    }

    [Fact]
    public void R010_AcceleratorsReachTheirCommands()
    {
        Ui.Run(() =>
        {
            using Stage stage = new();
            stage.Window.Model.Editor.TypeText("alpha");

            stage.Press(Key.A, ModifierKeys.Control);
            Assert.Equal((0L, 5L), (stage.Window.Model.Editor.SelectionStart, stage.Window.Model.Editor.SelectionEnd));
            stage.Press(Key.E, ModifierKeys.Control);
            Assert.Equal(["https://go.microsoft.com/fwlink/?linkid=873217&q=alpha&form=NPCTXT"], stage.Shell.Opened);
            stage.Press(Key.X, ModifierKeys.Control);
            Assert.Equal("alpha", stage.Clipboard.Held);
            stage.Press(Key.Back, ModifierKeys.Alt);
            Assert.Equal(5L, stage.Window.Model.Editor.Document.Length);
            stage.Press(Key.OemPlus, ModifierKeys.Control);
            stage.Press(Key.Add, ModifierKeys.Control);
            Assert.Equal(" 120%", stage.Window.Status.Parts[2].Text);
            stage.Press(Key.NumPad0, ModifierKeys.Control);
            Assert.Equal(" 100%", stage.Window.Status.Parts[2].Text);
            stage.Press(Key.N, ModifierKeys.Control | ModifierKeys.Shift);
            Assert.Equal(1, stage.Shell.NewWindows);

            bool closed = false;
            stage.Window.Closed += (_, _) => closed = true;
            stage.Press(Key.W, ModifierKeys.Control);
            Assert.True(closed);
        });
    }

    [Fact]
    public void R009_F1_IsTaken_AndChangesNothing()
    {
        Ui.Run(() =>
        {
            using Stage stage = new();
            stage.Window.Model.Editor.TypeText("a");

            Assert.True(stage.Press(Key.F1));

            Assert.Equal(("*Untitled - Notepad Dark for Windows 10", 1L), (stage.Window.Title, stage.Window.Model.Editor.Document.Length));
            Assert.Empty(stage.Shell.Opened);
        });
    }

    [Fact]
    public void AKeyThatIsNoAccelerator_IsLeftToTheTextArea()
    {
        Ui.Run(() =>
        {
            using Stage stage = new();
            stage.Press(Key.Q);

            Assert.False(stage.Press(Key.Q, ModifierKeys.Control));
            Assert.True(stage.Press(Key.Enter));
            Assert.Equal(2L, stage.Window.Model.Editor.Document.Length);
        });
    }

    /// <summary>
    /// Ctrl+Tab and Ctrl+Shift+Tab do nothing: no keyboard layout makes them a character and no
    /// accelerator of Notepad's takes them; left untaken, WPF would move the keyboard to the menu bar.
    /// </summary>
    [Fact]
    public void R010_CtrlTab_IsTaken_AndChangesNothing()
    {
        Ui.Run(() =>
        {
            using Stage stage = new();
            stage.Window.Model.Editor.TypeText("a");

            Assert.True(stage.Press(Key.Tab, ModifierKeys.Control));
            Assert.True(stage.Press(Key.Tab, ModifierKeys.Control | ModifierKeys.Shift));

            Assert.Equal((1L, 1L), (stage.Window.Model.Editor.Document.Length, stage.Window.Model.Editor.SelectionEnd));
        });
    }

    /// <summary>
    /// The arrows the text area leaves, as Ctrl+Alt+Up and AltGr+Down, keep the keyboard in it:
    /// WPF moves it by them, and would move it to the menu bar.
    /// </summary>
    [Fact]
    public void R010_TheArrowsTheTextAreaLeaves_KeepTheKeyboardInIt()
    {
        Ui.Run(() =>
        {
            using Stage stage = new();
            using HwndSource shown = new(new HwndSourceParameters("MainWindowTests") { WindowStyle = 0 });
            FrameworkElement content = (FrameworkElement)stage.Window.Content;
            stage.Window.Content = null;

            // The window's own ways of moving the keyboard, on the root that holds its content now.
            foreach (DependencyProperty mode in new[] { KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigation.TabNavigationProperty, KeyboardNavigation.ControlTabNavigationProperty })
            {
                content.SetValue(mode, stage.Window.GetValue(mode));
            }

            (content.Width, content.Height) = (784, 561);
            shown.RootVisual = content;
            content.UpdateLayout();
            try
            {
                UIElement area = stage.Window.TextHost.TextArea;
                foreach (FocusNavigationDirection direction in new[] { FocusNavigationDirection.Up, FocusNavigationDirection.Down, FocusNavigationDirection.Left, FocusNavigationDirection.Right })
                {
                    DependencyObject? next = area.PredictFocus(direction);
                    Assert.True(next is null || ReferenceEquals(next, area), $"{direction}: {next}");
                }
            }
            finally
            {
                shown.RootVisual = null;
            }
        });
    }

    /// <summary>R-046's parts of a new window, and View > Status Bar, which hides the bar.</summary>
    [Fact]
    public void R046_TheStatusBar_ShowsTheModelsTexts_AndHidesByItsCommand()
    {
        Ui.Run(() =>
        {
            using Stage stage = new();
            Assert.Equal(["", "  Ln 1, Col 1", " 100%", " Windows (CRLF)", " UTF-8"], stage.Window.Status.Parts.Select(p => p.Text));

            stage.Window.Model.Editor.TypeText("ab");
            Assert.Equal("  Ln 1, Col 3", stage.Window.Status.Parts[1].Text);

            stage.Window.Model.Execute(CommandId.StatusBar);
            Assert.Equal(Visibility.Collapsed, stage.Window.Status.Visibility);
        });
    }

    /// <summary>The program asks Windows for nothing of the network: no assembly of System.Net is referenced, but what <see cref="Uri"/> needs, which is none.</summary>
    [Fact]
    public void R071_CoreAndTheApp_ReferenceNoNetworkAssembly()
    {
        string[] referenced = [.. typeof(MainWindow).Assembly.GetReferencedAssemblies()
            .Concat(typeof(WindowModel).Assembly.GetReferencedAssemblies())
            .Select(a => a.Name!)];

        Assert.Contains("NotepadDark10.Core", referenced);
        Assert.DoesNotContain(referenced, name => name.StartsWith("System.Net", StringComparison.Ordinal));
    }

    /// <summary>Each item of a menu: its text, shortcut and command, or a dash for a separator, submenus nested in brackets.</summary>
    private static string Describe(IEnumerable<MenuEntry> entries) => string.Join('|', entries.Select(e =>
        e.IsSeparator ? "-" : $"{MainWindow.ToAccessText(e.Text)}\t{e.Shortcut}\t{e.Command}" + (e.IsSubmenu ? $"[{Describe(e.Items)}]" : string.Empty)));

    /// <summary>The same of the items the window built.</summary>
    private static string Describe(ItemCollection items) => string.Join('|', items.Cast<object>().Select(i =>
        i is not MenuItem m ? "-" : $"{m.Header}\t{m.InputGestureText}\t{m.Tag}" + (m.HasItems ? $"[{Describe(m.Items)}]" : string.Empty)));

    /// <summary>Core's keys held, as WPF's.</summary>
    private static ModifierKeys ToWpf(KeyModifiers modifiers) =>
        (modifiers.HasFlag(KeyModifiers.Control) ? ModifierKeys.Control : ModifierKeys.None)
        | (modifiers.HasFlag(KeyModifiers.Shift) ? ModifierKeys.Shift : ModifierKeys.None)
        | (modifiers.HasFlag(KeyModifiers.Alt) ? ModifierKeys.Alt : ModifierKeys.None);

    /// <summary>A main window with fake services, never shown, which takes keys as WPF events from a keyboard the test holds.</summary>
    private sealed class Stage : IDisposable
    {
        /// <summary>Gives the events the source WPF asks for; it has no visible window.</summary>
        private readonly HwndSource source = new(new HwndSourceParameters("MainWindowTests") { WindowStyle = 0 });

        /// <summary>The keyboard.</summary>
        private readonly TextAreaStage.HeldKeys keyboard = new();

        /// <summary>Whether the window has closed, as Exit closes it.</summary>
        private bool closed;

        /// <summary>Makes the window.</summary>
        public Stage()
        {
            Window = new MainWindow(new WindowServices(Clipboard, Shell, new FixedClock(), new CultureInfo("en-GB", useUserOverride: false)));
            Window.Closed += (_, _) => closed = true;
        }

        public MainWindow Window { get; }

        public TextAreaStage.MemoryClipboard Clipboard { get; } = new();

        public RecordingShell Shell { get; } = new();

        /// <summary>Presses a key in the text area: it tunnels down from the window, then bubbles up.</summary>
        /// <returns>Whether anything took it.</returns>
        public bool Press(Key key, ModifierKeys held = ModifierKeys.None)
        {
            keyboard.Held = held;
            UIElement target = Window.TextHost.TextArea;
            KeyEventArgs preview = new(keyboard, source, 0, key) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
            target.RaiseEvent(preview);
            if (preview.Handled)
            {
                return true;
            }

            KeyEventArgs down = new(keyboard, source, 0, key) { RoutedEvent = Keyboard.KeyDownEvent };
            target.RaiseEvent(down);
            return down.Handled;
        }

        public void Dispose()
        {
            if (!closed)
            {
                Window.Close();
            }

            source.Dispose();
        }
    }

    /// <summary>A shell that records what it was asked.</summary>
    private sealed class RecordingShell : IShell
    {
        public List<string> Opened { get; } = [];

        public int NewWindows { get; private set; }

        public void OpenUrl(string address) => Opened.Add(address);

        public void StartNewWindow() => NewWindows++;
    }

    /// <summary>18 December 2026, 14:05.</summary>
    private sealed class FixedClock : IClock
    {
        public DateTime Now => new(2026, 12, 18, 14, 5, 0);
    }
}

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

using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using NotepadDark10.App.Controls;
using NotepadDark10.App.Interop;
using NotepadDark10.App.Services;
using NotepadDark10.Core.Editing;
using NotepadDark10.Core.Shell;
using NotepadDark10.Core.Text;

namespace NotepadDark10.App.Windows;

/// <summary>
/// The main window: Notepad's menu bar, context menu, accelerators and status bar around the
/// text area. What it does is <see cref="WindowModel"/>'s; the window shows it and passes it the
/// commands and the keys (docs/design/window-model.md).
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>The placement a context menu takes from its owner's <see cref="ContextMenuService"/> values over its own.</summary>
    private static readonly DependencyProperty[] PlacementValues =
    [
        ContextMenuService.PlacementTargetProperty,
        ContextMenuService.PlacementProperty,
        ContextMenuService.HorizontalOffsetProperty,
        ContextMenuService.VerticalOffsetProperty,
    ];

    /// <summary>The text area's context menu, built from <see cref="MenuDefinition.TextAreaContextMenu"/>.</summary>
    private readonly ContextMenu contextMenu = new();

    /// <summary>Whether the user has let the window close as Windows ends the session: closing it then asks nothing more.</summary>
    private bool isSessionEnding;

    /// <summary>Makes the window on a new text, with Windows' services.</summary>
    public MainWindow()
        : this(WindowsServices)
    {
    }

    /// <summary>Makes the window on a new text, titled as an untitled text with no changes.</summary>
    /// <param name="makeServices">Makes what the model reaches the outside through, for this window; the tests give fakes.</param>
    internal MainWindow(Func<Window, WindowServices> makeServices)
    {
        InitializeComponent();
        WindowServices services = makeServices(this);
        Model = new WindowModel(TextDocument.CreateEmpty(services.Files.Open.AnsiCodePage), TextHost.TextArea.Measurer, services);
        TextHost.Attach(Model.View, services.Clipboard);

        foreach (MenuEntry entry in MenuDefinition.MenuBar)
        {
            MenuBar.Items.Add(Build(entry));
        }

        foreach (MenuEntry entry in MenuDefinition.TextAreaContextMenu)
        {
            contextMenu.Items.Add(Build(entry));
        }

        MenuBar.AddHandler(MenuItem.SubmenuOpenedEvent, new RoutedEventHandler(OnSubmenuOpened));
        TextHost.TextArea.ContextMenu = contextMenu;
        TextHost.TextArea.ContextMenuOpening += OnContextMenuOpening;
        TextHost.TextArea.Updated += (_, _) => Status.Show(Model.StatusBar);
        Model.Changed += (_, _) => ShowModel();
        Model.CloseRequested += (_, _) => Close();
        Model.BusyChanged += (_, _) => TextHost.TextArea.TakesInput = !Model.IsBusy;
        TextHost.TextArea.EditRefused += (_, _) => Model.Report(EditResult.TooLarge);
        TextHost.TextArea.ReadFailed += error => Model.ReportReadError(error);
        PreviewKeyDown += OnPreviewKeyDown;
        PreviewMouseWheel += OnPreviewMouseWheel;
        AllowDrop = true;
        DragEnter += OnDragOver;
        DragOver += OnDragOver;
        Drop += OnDrop;
        SourceInitialized += (_, _) => HwndSource.FromHwnd(new WindowInteropHelper(this).Handle)?.AddHook(OnMessage);
        ShowModel();
        FocusManager.SetFocusedElement(this, TextHost.TextArea);
    }

    /// <summary>What the window shows.</summary>
    internal WindowModel Model { get; }

    /// <summary>The text area's context menu.</summary>
    internal ContextMenu TextAreaContextMenu => contextMenu;

    /// <summary>Whether Windows may end the session (R-026): asks to save the changes first. WPF closes the window after a yes, which then asks nothing more.</summary>
    /// <returns>False when the window is to stay.</returns>
    internal bool ConfirmSessionEnd() => isSessionEnding = isSessionEnding || Model.RequestSessionEnd();

    /// <summary>Closes the window only when its changes are saved or given up (R-026).</summary>
    /// <param name="e">Cancelled to keep the window.</param>
    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        e.Cancel = e.Cancel || (!isSessionEnding && !Model.RequestClose());
    }

    /// <summary>Windows' services for a window, whose dialogs and boxes open over it.</summary>
    /// <param name="owner">The window.</param>
    /// <returns>The services.</returns>
    private static WindowServices WindowsServices(Window owner)
    {
        WindowBoxes boxes = new(owner);
        FileOpenOptions open = new(Kernel32.GetAnsiCodePage(), new WindowsTextUnicodeTest());
        SaveOptions save = new(new WindowsFilePermissions());
        return new WindowServices(
            new WpfClipboard(), new ShellService(), new SystemClock(), CultureInfo.CurrentCulture, boxes,
            new FileServices(new ShellFileDialogs(owner), boxes, new DispatcherRunner(), open, save));
    }

    /// <summary>Turns a menu text of Notepad's, <c>&amp;</c> before the access key, into WPF's, which marks it with <c>_</c>.</summary>
    /// <param name="text">The text, as <c>Cu&amp;t</c>.</param>
    /// <returns>WPF's, as <c>Cu_t</c>.</returns>
    internal static string ToAccessText(string text) => text.Replace("_", "__", StringComparison.Ordinal).Replace('&', '_');

    /// <summary>The keys held, as an accelerator asks for them.</summary>
    /// <param name="modifiers">WPF's.</param>
    /// <returns>Core's.</returns>
    private static KeyModifiers ToKeyModifiers(ModifierKeys modifiers) =>
        (modifiers.HasFlag(ModifierKeys.Control) ? KeyModifiers.Control : KeyModifiers.None)
        | (modifiers.HasFlag(ModifierKeys.Shift) ? KeyModifiers.Shift : KeyModifiers.None)
        | (modifiers.HasFlag(ModifierKeys.Alt) ? KeyModifiers.Alt : KeyModifiers.None);

    /// <summary>Makes the item of a menu entry, with its submenu.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>A <see cref="MenuItem"/>, or a <see cref="Separator"/>.</returns>
    private Control Build(MenuEntry entry)
    {
        if (entry.IsSeparator)
        {
            return new Separator();
        }

        MenuItem item = new() { Header = ToAccessText(entry.Text), InputGestureText = entry.Shortcut, Tag = entry.Command };
        foreach (MenuEntry child in entry.Items)
        {
            item.Items.Add(Build(child));
        }

        if (entry.Command is { } command)
        {
            item.Click += (_, _) => Model.Execute(command);
        }

        return item;
    }

    /// <summary>Shows the title, the status bar and the zoom the model has now.</summary>
    private void ShowModel()
    {
        Title = Model.Title;
        Status.Visibility = Model.IsStatusBarVisible ? Visibility.Visible : Visibility.Collapsed;
        Status.Show(Model.StatusBar);
        TextHost.TextArea.SetZoom(Model.Zoom);
    }

    /// <summary>Greys and checks the items of a menu as it opens (R-011).</summary>
    /// <param name="sender">The menu bar.</param>
    /// <param name="e">The item whose menu opened.</param>
    private void OnSubmenuOpened(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is not MenuItem opened)
        {
            return;
        }

        foreach (MenuItem item in opened.Items.OfType<MenuItem>())
        {
            if (item.Tag is CommandId command)
            {
                item.IsEnabled = Model.CanExecute(command);
                item.IsChecked = Model.IsChecked(command);
            }
        }
    }

    /// <summary>
    /// Greys the context menu's items as Notepad's (R-012) and places it as Notepad's: at the mouse
    /// after a right-click; after Shift+F10 or the Menu key, from the text area's centre, wherever
    /// the caret is.
    /// </summary>
    /// <param name="sender">The text area.</param>
    /// <param name="e">The opening.</param>
    private void OnContextMenuOpening(object sender, ContextMenuEventArgs e)
    {
        foreach (MenuItem item in contextMenu.Items.OfType<MenuItem>())
        {
            item.IsEnabled = Model.CanExecuteFromContextMenu((CommandId)item.Tag);
        }

        // After this event WPF gives the menu its owner, then sets the menu's own placement,
        // centred from the keyboard; the owner's ContextMenuService values win over the menu's.
        // WPF gives -1, -1 for the keyboard. A point placement, as Windows' menus, opens above
        // the point where the work area's bottom leaves no room.
        UIElement owner = TextHost.TextArea;
        if (e.CursorLeft == -1 && e.CursorTop == -1)
        {
            double scale = TextHost.TextArea.Measurer.PixelsPerDip;
            ContextMenuService.SetPlacementTarget(owner, TextHost);
            ContextMenuService.SetPlacement(owner, PlacementMode.RelativePoint);
            ContextMenuService.SetHorizontalOffset(owner, Math.Floor(TextHost.ActualWidth * scale / 2) / scale);
            ContextMenuService.SetVerticalOffset(owner, Math.Floor(TextHost.ActualHeight * scale / 2) / scale);
        }
        else
        {
            foreach (DependencyProperty placement in PlacementValues)
            {
                owner.ClearValue(placement);
            }
        }

        // WPF lets go of the menu's owner only once the menu's window is gone, on a timer after it
        // closes (some 150 ms with menu fade); an opening before that, as a right-click while the
        // menu fades or keys sent together, keeps the owner, and the menu would keep the last
        // opening's values unless coerced again here.
        foreach (DependencyProperty placement in PlacementValues)
        {
            contextMenu.CoerceValue(placement);
        }
    }

    /// <summary>
    /// Gives a key to the model before the text area sees it, as Notepad's accelerators come
    /// first (R-010); F1 does nothing (R-009), nor does Ctrl+Tab (R-010). While a menu is open
    /// the keys are the menu's.
    /// </summary>
    /// <param name="sender">The window.</param>
    /// <param name="e">The key.</param>
    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Handled || contextMenu.IsOpen || Keyboard.FocusedElement is MenuItem)
        {
            return;
        }

        // No keyboard layout here makes Ctrl+Tab a character and no accelerator of Notepad's takes
        // it, so Notepad's edit control gets nothing to do (not measured in Notepad: the
        // reference's "To measure"); left untaken, WPF would move the keyboard to the menu bar.
        Key key = e.Key == Key.System ? e.SystemKey : e.Key;
        ModifierKeys held = e.KeyboardDevice.Modifiers;
        e.Handled = key == Key.F1
            || (key == Key.Tab && held.HasFlag(ModifierKeys.Control))
            || Model.PressKey(KeyInterop.VirtualKeyFromKey(key), ToKeyModifiers(held));
    }

    /// <summary>Zooms with Ctrl and the wheel (R-045); without Ctrl the wheel is the text area's.</summary>
    /// <param name="sender">The window.</param>
    /// <param name="e">The turn.</param>
    private void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
        {
            Model.ZoomByWheel(e.Delta);
            e.Handled = true;
        }
    }

    /// <summary>
    /// Says that files dragged over the window can be dropped on it (R-024), as a copy or a link and
    /// never as a move, after which Explorer would delete them.
    /// </summary>
    /// <param name="sender">The window.</param>
    /// <param name="e">The drag.</param>
    private void OnDragOver(object sender, DragEventArgs e)
    {
        bool takes = Model.TakesFiles && e.Data.GetDataPresent(DataFormats.FileDrop);
        e.Effects = takes && e.AllowedEffects.HasFlag(DragDropEffects.Copy) ? DragDropEffects.Copy
            : takes && e.AllowedEffects.HasFlag(DragDropEffects.Link) ? DragDropEffects.Link
            : DragDropEffects.None;
        e.Handled = true;
    }

    /// <summary>
    /// Opens the first of the files dropped on the window, as Notepad does (R-024): once the drop is
    /// answered, since the program they come from waits for it, and the save prompt would hold it.
    /// </summary>
    /// <param name="sender">The window.</param>
    /// <param name="e">The drop.</param>
    private void OnDrop(object sender, DragEventArgs e)
    {
        OnDragOver(sender, e);
        if (e.Effects != DragDropEffects.None && e.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } files)
        {
            Dispatcher.BeginInvoke(() =>
            {
                User32.SetActiveWindow(new WindowInteropHelper(this).Handle);
                Model.OpenPath(files[0]);
            });
        }
    }

    /// <summary>
    /// Scrolls the text across when the wheel is tilted over the text area or its scroll bars, as
    /// Notepad's edit control does (R-010), and makes the status bar's grip size the window from
    /// its bottom-right corner, as a Win32 status bar's does.
    /// </summary>
    /// <param name="hwnd">The window.</param>
    /// <param name="msg">The message.</param>
    /// <param name="wParam">Its first parameter: for a tilt, the tilt in its high word.</param>
    /// <param name="lParam">Its second: for a hit test, the point on the screen.</param>
    /// <param name="handled">Set when the message is answered here.</param>
    /// <returns>The answer.</returns>
    private nint OnMessage(nint hwnd, int msg, nint wParam, nint lParam, ref bool handled)
    {
        // WPF raises no event for a tilt.
        if (msg == User32.WmMouseHWheel)
        {
            if (TextHost.IsMouseOver)
            {
                TextHost.TextArea.Tilt((short)((wParam >> 16) & 0xFFFF));
                handled = true;
            }

            return 0;
        }

        if (msg != User32.WmNcHitTest || Status.Visibility != Visibility.Visible || WindowState != WindowState.Normal)
        {
            return 0;
        }

        Point point = Status.PointFromScreen(new Point((short)(lParam & 0xFFFF), (short)((lParam >> 16) & 0xFFFF)));
        if (point.X >= Status.ActualWidth - StatusStrip.GripWidth && point.X < Status.ActualWidth && point.Y >= 0 && point.Y < Status.ActualHeight)
        {
            handled = true;
            return User32.HtBottomRight;
        }

        return 0;
    }
}

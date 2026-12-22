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
using System.Text;
using NotepadDark10.Core.Editing;
using NotepadDark10.Core.Layout;
using NotepadDark10.Core.Text;

namespace NotepadDark10.Core.Shell;

/// <summary>The texts of the status bar's five parts (R-046), each as the part shows it.</summary>
/// <param name="Message">The first part: empty, or strings 55 and 54 after a search that wrapped around.</param>
/// <param name="Position">The caret's line and column, as <c>  Ln 2, Col 4</c>.</param>
/// <param name="Zoom">The zoom, as <c> 100%</c>.</param>
/// <param name="LineEnding">The line end, as <c> Windows (CRLF)</c>.</param>
/// <param name="Encoding">The encoding, as <c> UTF-8</c>.</param>
public sealed record StatusBarTexts(string Message, string Position, string Zoom, string LineEnding, string Encoding);

/// <summary>
/// The main window without a window, on its thread: its editor and view, its commands, what is
/// enabled and checked, the title and the status bar (docs/design/window-model.md). The App shows
/// what it says and passes it the menus' commands and the keys.
/// </summary>
public sealed partial class WindowModel
{
    /// <summary>The zoom of a new window, in percent (R-045).</summary>
    public const int DefaultZoom = 100;

    /// <summary>The least zoom.</summary>
    public const int MinZoom = 10;

    /// <summary>The largest zoom.</summary>
    public const int MaxZoom = 500;

    /// <summary>What a step of the zoom adds or takes, in percentage points.</summary>
    public const int ZoomStep = 10;

    /// <summary>One notch of the mouse wheel, as Windows counts it.</summary>
    private const int WheelNotch = 120;

    /// <summary>The status bar's formats, parsed once.</summary>
    private static readonly CompositeFormat PositionFormat = CompositeFormat.Parse(Strings.StatusPositionFormat);

    /// <summary>The zoom's format.</summary>
    private static readonly CompositeFormat ZoomFormat = CompositeFormat.Parse(Strings.StatusZoomFormat);

    /// <summary>The encoding's format.</summary>
    private static readonly CompositeFormat EncodingFormat = CompositeFormat.Parse(Strings.StatusEncodingFormat);

    /// <summary>Reads the editor's document for the status bar; made anew when the document changes.</summary>
    private DocumentReader reader;

    /// <summary>What the wheel turned with Ctrl held and did not zoom by yet, less than a notch.</summary>
    private int wheelRest;

    /// <summary>Makes the model of a window showing a text.</summary>
    /// <param name="document">The text; the editor releases its file when another takes its place.</param>
    /// <param name="measurer">The font the view lays the text out in first.</param>
    /// <param name="services">What it reaches the outside through.</param>
    /// <param name="limits">The sizes past which an edit is refused; null for the requirements'.</param>
    public WindowModel(TextDocument document, ITextMeasurer measurer, WindowServices services, EditorLimits? limits = null)
    {
        Services = services;
        Editor = new Editor(document, limits);
        View = new EditorView(Editor, measurer);
        reader = new DocumentReader(document);
        Editor.Changed += (_, _) => Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Raised once after each action that changed what the window shows: an edit, a move of the
    /// caret, the zoom, the status bar shown or hidden. The view reads the title, the status bar
    /// and the menus' states again.
    /// </summary>
    public event EventHandler? Changed;

    /// <summary>Raised when the window is to close: Exit and Ctrl+W. Closing, the window asks <see cref="RequestClose"/>.</summary>
    public event EventHandler? CloseRequested;

    /// <summary>The services.</summary>
    public WindowServices Services { get; }

    /// <summary>The text, the caret and the selection.</summary>
    public Editor Editor { get; }

    /// <summary>What is on the screen of it.</summary>
    public EditorView View { get; }

    /// <summary>The zoom, in percent, from <see cref="MinZoom"/> to <see cref="MaxZoom"/>; not saved (R-045).</summary>
    public int Zoom { get; private set; } = DefaultZoom;

    /// <summary>Whether the status bar shows (R-046); shown for a user with no settings.</summary>
    public bool IsStatusBarVisible { get; private set; } = true;

    /// <summary>Whether Word Wrap is on; off until stage 14 of the plan builds it (R-043).</summary>
    public bool IsWordWrapOn { get; private set; }

    /// <summary>The window's title (R-004).</summary>
    public string Title => TitleFormatter.Format(HasChanges, Editor.Document.Path);

    /// <summary>
    /// The texts of the status bar's parts (R-046): the caret's line, or <c>?</c> while the scan
    /// has not counted it (R-053), and its column in UTF-16 code units from 1.
    /// </summary>
    public StatusBarTexts StatusBar
    {
        get
        {
            TextDocument document = Editor.Document;
            if (!ReferenceEquals(reader.Document, document))
            {
                reader = new DocumentReader(document);
            }

            string line = reader.TryGetLineNumber(Editor.Caret, out long number)
                ? number.ToString(CultureInfo.InvariantCulture)
                : Strings.UnknownLine;
            string lineEnding = document.LineEnding switch
            {
                LineEnding.Lf => Strings.StatusLineEndingLf,
                LineEnding.Cr => Strings.StatusLineEndingCr,
                _ => Strings.StatusLineEndingCrlf,
            };
            return new StatusBarTexts(
                string.Empty,
                string.Format(CultureInfo.InvariantCulture, PositionFormat, line, View.CaretColumn),
                string.Format(CultureInfo.InvariantCulture, ZoomFormat, Zoom),
                lineEnding,
                string.Format(CultureInfo.InvariantCulture, EncodingFormat, document.Encoding.DisplayName()));
        }
    }

    /// <summary>
    /// Whether a command of the menu bar or of an accelerator is enabled, as Notepad's
    /// (<c>docs/notepad-reference.md</c>, "Enabled and checked", R-011).
    /// </summary>
    /// <param name="command">The command.</param>
    /// <returns>True when it would do something now.</returns>
    public bool CanExecute(CommandId command) => command switch
    {
        CommandId.Undo => Editor.CanUndo,
        CommandId.Cut or CommandId.Copy or CommandId.Delete or CommandId.SearchWithBing => Editor.HasSelection,
        CommandId.Paste => Services.Clipboard.HasText,
        CommandId.Find or CommandId.FindNext or CommandId.FindPrevious => Editor.Document.Length > 0,
        CommandId.GoTo => !IsWordWrapOn,
        _ => true,
    };

    /// <summary>
    /// Whether an item of the text area's context menu is enabled (R-012): as the Edit menu's, but
    /// Select All is grey while the whole text is selected, as Windows' edit control has it.
    /// </summary>
    /// <param name="command">The item's command.</param>
    /// <returns>True when it is enabled.</returns>
    public bool CanExecuteFromContextMenu(CommandId command) =>
        command == CommandId.SelectAll
            ? Editor.SelectionStart != 0 || Editor.SelectionEnd != Editor.Document.Length
            : CanExecute(command);

    /// <summary>Whether a command's item carries a check mark: Word Wrap and Status Bar, while on.</summary>
    /// <param name="command">The command.</param>
    /// <returns>True when checked.</returns>
    public bool IsChecked(CommandId command) => command switch
    {
        CommandId.WordWrap => IsWordWrapOn,
        CommandId.StatusBar => IsStatusBarVisible,
        _ => false,
    };

    /// <summary>
    /// Does what a menu item does; a command that is not enabled does nothing, as Notepad's
    /// accelerators do then, and so does a command whose stage of the plan has not come, and any
    /// command while a flow of the files is under way.
    /// </summary>
    /// <param name="command">The command.</param>
    public void Execute(CommandId command)
    {
        if (inFlow || !CanExecute(command))
        {
            return;
        }

        EditResult result = EditResult.Done;
        switch (command)
        {
            case CommandId.New: InFlow(New); return;
            case CommandId.Open: InFlow(Open); return;
            case CommandId.Save: InFlow(Save); return;
            case CommandId.SaveAs: InFlow(SaveAs); return;
            case CommandId.NewWindow: Services.Shell.StartNewWindow(); return;
            case CommandId.Exit: CloseRequested?.Invoke(this, EventArgs.Empty); return;
            case CommandId.Undo: result = Editor.Undo(); break;
            case CommandId.Cut: result = Editor.Cut(Services.Clipboard); break;
            case CommandId.Copy: Report(Editor.Copy(Services.Clipboard)); return;
            case CommandId.Paste: result = Editor.Paste(Services.Clipboard); break;
            case CommandId.Delete: result = Editor.DeleteForward(); break;
            case CommandId.SearchWithBing: Services.Shell.OpenUrl(BingSearch.AddressFor(SelectionStart())); return;

            // Notepad's Select All does not scroll.
            case CommandId.SelectAll: Editor.SelectAll(); return;
            case CommandId.TimeDate: result = Editor.TypeText(TimeDateFormatter.Format(Services.Clock.Now, Services.Culture)); break;
            case CommandId.ZoomIn: SetZoom(Zoom + ZoomStep); return;
            case CommandId.ZoomOut: SetZoom(Zoom - ZoomStep); return;
            case CommandId.RestoreDefaultZoom: SetZoom(DefaultZoom); return;
            case CommandId.StatusBar:
                IsStatusBarVisible = !IsStatusBarVisible;
                Changed?.Invoke(this, EventArgs.Empty);
                return;
            default: return;
        }

        View.EnsureCaretVisible();
        Report(result);
    }

    /// <summary>Does what a key does when it is an accelerator (R-010).</summary>
    /// <param name="virtualKey">The key's virtual key.</param>
    /// <param name="modifiers">The keys held with it.</param>
    /// <returns>Whether the key is an accelerator, enabled or not: then nothing else is to see it, as in Notepad.</returns>
    public bool PressKey(int virtualKey, KeyModifiers modifiers)
    {
        if (Accelerators.Find(virtualKey, modifiers) is not { } command)
        {
            return false;
        }

        Execute(command);
        return true;
    }

    /// <summary>Zooms by a turn of the wheel with Ctrl held, a step a whole notch, toward the user out (R-045).</summary>
    /// <param name="delta">The turn; a notch away from the user is 120.</param>
    public void ZoomByWheel(int delta)
    {
        wheelRest += delta;
        int notches = wheelRest / WheelNotch;
        wheelRest -= notches * WheelNotch;
        if (notches != 0)
        {
            SetZoom(Zoom + (notches * ZoomStep));
        }
    }

    /// <summary>Sets the zoom within its limits, and says so when it changed.</summary>
    /// <param name="percent">The zoom asked for.</param>
    private void SetZoom(int percent)
    {
        int zoom = Math.Clamp(percent, MinZoom, MaxZoom);
        if (zoom != Zoom)
        {
            Zoom = zoom;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// The selection's first <see cref="BingSearch.MaxChars"/> code units, all Search with Bing reads
    /// of it, and one more when a surrogate pair straddles the last: the reader never splits a pair,
    /// and <see cref="BingSearch.AddressFor"/> cuts it as Notepad does.
    /// </summary>
    /// <returns>The text.</returns>
    private string SelectionStart()
    {
        DocumentReader selection = new(Editor.Document);
        Span<char> chars = stackalloc char[BingSearch.MaxChars + 1];
        int count = 0;
        long at = Editor.SelectionStart;
        while (count < BingSearch.MaxChars && at < Editor.SelectionEnd)
        {
            int n = selection.ReadChars(at, Editor.SelectionEnd, chars[count..], out at);
            if (n == 0)
            {
                break;
            }

            count += n;
        }

        return new string(chars[..count]);
    }
}

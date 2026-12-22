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

using NotepadDark10.Core.Editing;
using NotepadDark10.Core.Text;

namespace NotepadDark10.Core.Shell;

/// <content>The flows of New, Open, Save, Save As and closing the window, and what they show when a file fails.</content>
public sealed partial class WindowModel
{
    /// <summary>A text or a file of more than this many bytes is opened and saved by the runner, with the window live: 16 MiB.</summary>
    internal const long BackgroundLimit = 16L << 20;

    /// <summary>Whether a flow is under way: its dialogs and the runner take the window's messages, so that another could be asked for.</summary>
    private bool inFlow;

    /// <summary>Whether <see cref="ReportReadError"/> shows its message.</summary>
    private bool showsReadError;

    /// <summary>Raised when <see cref="IsBusy"/> changes.</summary>
    public event EventHandler? BusyChanged;

    /// <summary>Whether a large file is being opened or saved: the window repaints and scrolls, and takes no command and no input.</summary>
    public bool IsBusy { get; private set; }

    /// <summary>Whether there are changes to save (R-026): an empty text that was never saved has none (R-077).</summary>
    public bool HasChanges => Editor.IsModified && (Editor.Document.Path is not null || Editor.Document.Length > 0);

    /// <summary>
    /// Whether the window may close (R-026): asks to save the changes, and saves them. While another
    /// flow is under way it may not.
    /// </summary>
    /// <returns>False when it is to stay.</returns>
    public bool RequestClose() => InFlow(ConfirmDiscard);

    /// <summary>
    /// Whether Windows may end the session (R-026): asks as <see cref="RequestClose"/>. With no
    /// changes a dialog or a box that shows does not hold it, only a large file being opened or saved.
    /// </summary>
    /// <returns>False to hold the session.</returns>
    public bool RequestSessionEnd() => (!IsBusy && !HasChanges) || RequestClose();

    /// <summary>Tells the user that an edit was refused, with string 7 (R-052, R-054).</summary>
    /// <param name="result">What the edit did; nothing shows unless it was over a limit.</param>
    public void Report(EditResult result)
    {
        if (result == EditResult.TooLarge)
        {
            Services.MessageBoxes.Show(Messages.NotEnoughMemory());
        }
    }

    /// <summary>Tells the user that the file shown could not be read (R-078); once, when more reads fail while the message shows.</summary>
    /// <param name="error">What was thrown.</param>
    /// <returns>Whether it was an error of a file; any other is not this method's to hide.</returns>
    public bool ReportReadError(Exception error)
    {
        if (error is not (IOException or UnauthorizedAccessException))
        {
            return false;
        }

        if (!showsReadError)
        {
            showsReadError = true;
            try
            {
                string path = Editor.Document.Path ?? Strings.Untitled;
                Services.MessageBoxes.Show(Messages.WindowsError(FileOpener.Win32Error(error), Messages.CannotOpen(path)));
            }
            finally
            {
                showsReadError = false;
            }
        }

        return true;
    }

    /// <summary>File > New (R-020).</summary>
    /// <returns>Whether the window shows a new text.</returns>
    private bool New()
    {
        if (!ConfirmDiscard())
        {
            return false;
        }

        Show(TextDocument.CreateEmpty(Editor.Document.AnsiCodePage));
        return true;
    }

    /// <summary>File > Open (R-022).</summary>
    /// <returns>Whether the window shows the file chosen.</returns>
    private bool Open() =>
        ConfirmDiscard() && Services.Files.Dialogs.ShowOpen() is { } choice && OpenFile(choice.Path, choice.Encoding);

    /// <summary>File > Save (R-025): a text never saved goes through Save As.</summary>
    /// <returns>Whether it was saved.</returns>
    private bool Save() =>
        Editor.Document.Path is { } path ? SaveTo(path, Editor.Document.Encoding, isChosen: false) : SaveAs();

    /// <summary>File > Save As (R-025).</summary>
    /// <returns>Whether it was saved.</returns>
    private bool SaveAs()
    {
        TextDocument document = Editor.Document;
        SaveAsRequest request = new(Path.GetFileName(document.Path) ?? Strings.NewFileName, document.Encoding);
        return Services.Files.Dialogs.ShowSaveAs(request) is { } choice && SaveTo(choice.Path, choice.Encoding, isChosen: true);
    }

    /// <summary>Asks to save the changes, if there are any, before they are lost (R-026).</summary>
    /// <returns>Whether to go on: saved, given up, or nothing to save.</returns>
    private bool ConfirmDiscard() =>
        !HasChanges || Services.Files.SavePrompt.Ask(Editor.Document.Path ?? Strings.Untitled) switch
        {
            SaveAnswer.Save => Save(),
            SaveAnswer.DontSave => true,
            _ => false,
        };

    /// <summary>Shows a file in place of the text, or the message that says why not, the text left as it was (R-030).</summary>
    /// <param name="path">The file.</param>
    /// <param name="encoding">The encoding to read it in; null for Auto-Detect.</param>
    /// <returns>Whether it shows.</returns>
    private bool OpenFile(string path, TextEncodingKind? encoding)
    {
        if (!TryWork(LengthOf(path), () => FileOpener.Open(path, encoding, Services.Files.Open), out OpenResult? result))
        {
            return false;
        }

        if (result.Document is { } document)
        {
            Show(document);
            return true;
        }

        Services.MessageBoxes.Show(result.Error switch
        {
            OpenError.TooLarge => Messages.FileTooLarge(path),
            OpenError.AccessDenied => Messages.NoPermission(path),
            _ => Messages.WindowsError(result.Win32Error, Messages.CannotOpen(path)),
        });
        return false;
    }

    /// <summary>
    /// Saves the text to a file. One that cannot be written opens Save As when the user chose no
    /// name, and else shows why, as in Notepad (R-030); so does a full disk whatever was chosen
    /// (ADR 0055).
    /// </summary>
    /// <param name="path">The file.</param>
    /// <param name="encoding">The encoding to write.</param>
    /// <param name="isChosen">Whether the user has just chosen the file in Save As.</param>
    /// <returns>Whether it was saved.</returns>
    private bool SaveTo(string path, TextEncodingKind encoding, bool isChosen)
    {
        TextDocument document = Editor.Document;
        if (encoding == TextEncodingKind.Ansi)
        {
            // Before string 27: in Notepad the file saved to is there by the time that asks.
            if (!isChosen && !DocumentSaver.CanWrite(path))
            {
                return SaveAs();
            }

            if (!ConfirmLosses(document, path))
            {
                return false;
            }
        }

        // Nothing moves the caret from here until the save is taken on.
        View.ForgetWaitingMoves();
        SaveRequest request = Editor.PrepareSave(path, encoding) with { ViewTop = View.TopOffset };
        if (!TryWork(document.Length, () => DocumentSaver.Save(request, Services.Files.Save), out SaveResult? result))
        {
            return false;
        }

        Editor.CompleteSave(request, result);
        if (result.Error == SaveError.None)
        {
            return true;
        }

        if (!isChosen && result.Error is not (SaveError.TooLarge or SaveError.DiskFull))
        {
            return SaveAs();
        }

        Services.MessageBoxes.Show(result.Error switch
        {
            SaveError.TooLarge => Messages.NotEnoughMemory(),
            SaveError.AccessDenied => Messages.NoPermission(path),
            _ => Messages.WindowsError(result.Win32Error, Messages.CannotCreate(path)),
        });
        return false;
    }

    /// <summary>Asks string 27 before a text is saved in ANSI, when it has characters ANSI cannot hold (R-025).</summary>
    /// <param name="document">The text.</param>
    /// <param name="path">The file it is saved to.</param>
    /// <returns>Whether to save it; false also when it could not be looked through, which is told.</returns>
    private bool ConfirmLosses(TextDocument document, string path)
    {
        try
        {
            return TryWork(document.Length, () => DocumentSaver.HasCharactersAnsiCannotHold(document), out bool loses)
                && (!loses || Services.MessageBoxes.Show(Messages.LosesUnicode(path)) == MessageButton.Ok);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            ReportReadError(e);
            return false;
        }
    }

    /// <summary>Puts another text in the window, the view at its start.</summary>
    /// <param name="document">The text.</param>
    private void Show(TextDocument document)
    {
        Editor.Load(document);
        View.EnsureCaretVisible();
    }

    /// <summary>Runs a flow unless one is under way.</summary>
    /// <param name="flow">The flow.</param>
    /// <returns>What it gave; false when it was not run.</returns>
    private bool InFlow(Func<bool> flow)
    {
        if (inFlow)
        {
            return false;
        }

        inFlow = true;
        try
        {
            return flow();
        }
        finally
        {
            inFlow = false;
        }
    }

    /// <summary>
    /// Does the work of opening or saving a file: here when it is small, so that what is typed
    /// meanwhile waits its turn, and on the runner when it is large. Memory that runs out is told
    /// with string 7.
    /// </summary>
    /// <typeparam name="T">What the work gives.</typeparam>
    /// <param name="size">The bytes it goes through, about.</param>
    /// <param name="work">The work, which touches nothing of this thread's.</param>
    /// <param name="result">Its result.</param>
    /// <returns>False when memory ran out.</returns>
    private bool TryWork<T>(long size, Func<T> work, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out T? result)
    {
        bool isLarge = size > BackgroundLimit;
        if (isLarge)
        {
            SetBusy(true);
        }

        try
        {
            result = (isLarge ? Services.Files.Runner.Run(work) : work())!;
            return true;
        }
        catch (OutOfMemoryException)
        {
            result = default;
        }
        finally
        {
            if (isLarge)
            {
                SetBusy(false);
            }
        }

        Services.MessageBoxes.Show(Messages.NotEnoughMemory());
        return false;
    }

    /// <summary>Sets <see cref="IsBusy"/> and says so.</summary>
    /// <param name="busy">The new value.</param>
    private void SetBusy(bool busy)
    {
        IsBusy = busy;
        BusyChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>A file's size.</summary>
    /// <param name="path">The file.</param>
    /// <returns>Its bytes; 0 when Windows does not say, which opening it then tells.</returns>
    private static long LengthOf(string path)
    {
        try
        {
            return new FileInfo(path).Length;
        }
        catch (Exception e) when (FileOpener.IsFileError(e))
        {
            return 0;
        }
    }
}

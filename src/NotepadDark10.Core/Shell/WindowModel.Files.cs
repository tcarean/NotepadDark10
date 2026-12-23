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

using Microsoft.Win32.SafeHandles;
using NotepadDark10.Core.Editing;
using NotepadDark10.Core.Text;

namespace NotepadDark10.Core.Shell;

/// <content>The flows of New, Open, Save, Save As and closing the window, and what they show when a file fails.</content>
public sealed partial class WindowModel
{
    /// <summary>A text or a file of more than this many bytes is opened and saved by the runner, with the window live: 16 MiB.</summary>
    internal const long BackgroundLimit = 16L << 20;

    /// <summary>ERROR_FILE_NOT_FOUND: the file is missing and its folder is not; a missing folder has a code of its own.</summary>
    private const int FileNotFound = 2;

    /// <summary>What a file starts with that gets the time and date at its end as it opens (R-081).</summary>
    private const string LogMark = ".LOG";

    /// <summary>Whether a flow is under way: its dialogs and the runner take the window's messages, so that another could be asked for.</summary>
    private bool inFlow;

    /// <summary>Whether the work that makes <see cref="IsBusy"/> true is given up when the program shuts down: a file being opened.</summary>
    private bool givesUp;

    /// <summary>Whether <see cref="ReportReadError"/> shows its message.</summary>
    private bool showsReadError;

    /// <summary>The path of the file the window shows as the command line had it, when Save As offers its name by it; null once another file or a save took its place.</summary>
    private string? typedPath;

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
    /// changes a dialog, a box or a file being opened does not hold it, only a large file being saved,
    /// which is not to be cut short.
    /// </summary>
    /// <returns>False to hold the session.</returns>
    public bool RequestSessionEnd() => (!HasChanges && (!IsBusy || givesUp)) || RequestClose();

    /// <summary>Whether a file dropped on the window would be taken: not while a flow is under way.</summary>
    public bool TakesFiles => !inFlow;

    /// <summary>Opens a file dropped on the window, as Open with Auto-Detect does (R-024).</summary>
    /// <param name="path">The file.</param>
    /// <returns>Whether the window shows it.</returns>
    public bool OpenPath(string path) => InFlow(() => ConfirmDiscard() && OpenFile(path, encoding: null));

    /// <summary>
    /// Opens the file the program was started with (R-023, R-072), once the window shows: what
    /// Notepad asks about it, it asks over its window. Cancel in string 2 closes the window.
    /// </summary>
    /// <param name="request">What the command line asks for; anything but a file to open does nothing.</param>
    public void StartWith(StartRequest request)
    {
        bool goesOn = true;
        if (request.Action == StartAction.Open)
        {
            InFlow(() => goesOn = OpenAtStart(request));
        }

        // After the flow, during which the window would not close.
        if (!goesOn)
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }
    }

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
        string? path = typedPath ?? document.Path;
        SavedFile? file = path is not null && NamesFolder(path) ? new(DocumentSaver.Ordinary(path), Path.GetFileName(document.Path)!) : null;
        SaveAsRequest request = new(NameToOffer(path), document.Encoding, file);
        return Services.Files.Dialogs.ShowSaveAs(request) is { } choice && SaveTo(choice.Path, choice.Encoding, isChosen: true);
    }

    /// <summary>
    /// The name Save As offers when Windows does not find the file by its path (R-025): the file's
    /// when it is gone, and none, as Notepad, by a path Windows would write otherwise, as one with
    /// <c>/</c> or <c>..</c>. A path that names no folder is offered whole.
    /// </summary>
    /// <param name="path">The file's path; null for a text never saved.</param>
    /// <returns>The name; empty for none.</returns>
    private static string NameToOffer(string? path) =>
        path is null ? Strings.NewFileName
        : !NamesFolder(path) ? path
        : Path.GetFullPath(path) == path ? Path.GetFileName(path)
        : string.Empty;

    /// <summary>Whether Windows sees a folder in a path (<c>PathIsFileSpec</c>): by <c>\</c> or <c>:</c>, and not by <c>/</c>.</summary>
    /// <param name="path">The path.</param>
    /// <returns>False for <c>a.txt</c> and <c>sub/a.txt</c>.</returns>
    private static bool NamesFolder(string path) => path.AsSpan().ContainsAny('\\', ':');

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
    private bool OpenFile(string path, TextEncodingKind? encoding) =>
        ReadFile(path, encoding) is { } result && ShowOrTell(path, result);

    /// <summary>Reads a file, on the runner when it is large.</summary>
    /// <param name="path">The file.</param>
    /// <param name="encoding">The encoding to read it in; null for Auto-Detect.</param>
    /// <returns>Its text, named as the disk has it, or why there is none; null when memory ran out, which was told, or when the program shuts down.</returns>
    private OpenResult? ReadFile(string path, TextEncodingKind? encoding) =>
        TryWork(LengthOf(path), () => FileOpener.Open(NameOnDisk(path), encoding, Services.Files.Open), out OpenResult? result, mayGiveUp: true)
            ? result
            : null;

    /// <summary>
    /// A path with the file's name as the disk has it, which the title shows (R-004): typed on the
    /// command line, or dropped by a program other than Explorer, it can be in other letters.
    /// </summary>
    /// <param name="path">The path to open.</param>
    /// <returns>The file's full path; the path as given when there is no such file.</returns>
    private static string NameOnDisk(string path) => File.Exists(path) ? DocumentSaver.AsOnDisk(Path.GetFullPath(path)) : path;

    /// <summary>Shows what <see cref="ReadFile"/> read, or the message that says why it did not.</summary>
    /// <param name="path">The file.</param>
    /// <param name="result">What it gave.</param>
    /// <returns>Whether the file shows.</returns>
    private bool ShowOrTell(string path, OpenResult result)
    {
        if (result.Document is { } document)
        {
            Show(document);
            Services.Shell.AddToRecentFiles(Path.GetFullPath(path));
            AddTimeAndDateToLog(staysInPlace: false);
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
    /// Puts the time and date at the end of a text that starts with <c>.LOG</c>, as an edit of the
    /// user's, each side of them CR LF whatever the text's line end is, as in Notepad (R-081): of a file
    /// just opened, and of a text that a save read anew.
    /// </summary>
    /// <param name="staysInPlace">Whether the selection and the view stay where they are, as after a save, rather than go to the end.</param>
    private void AddTimeAndDateToLog(bool staysInPlace)
    {
        Span<char> first = stackalloc char[LogMark.Length];
        int read = new DocumentReader(Editor.Document).ReadChars(0, first, out _);
        if (!first[..read].SequenceEqual(LogMark))
        {
            return;
        }

        (long anchor, long caret) = (Editor.Anchor, Editor.Caret);
        Editor.MoveToEnd(extend: false);
        EditResult result = Editor.TypeText("\r\n" + TimeDateFormatter.Format(Services.Clock.Now, Services.Culture) + "\r\n");
        if (staysInPlace)
        {
            Editor.MoveTo(anchor, extend: false);
            Editor.MoveTo(caret, extend: true);
        }
        else
        {
            View.EnsureCaretVisible();
        }

        Report(result);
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
        bool loses = false;
        if (encoding == TextEncodingKind.Ansi)
        {
            // Whether the file can be written comes before string 27: in Notepad the file saved to is
            // there by the time that asks. The runner finds out for a large text, as a share that
            // does not answer takes half a minute.
            if (!TryWork(document.Length, LookThrough, out (bool Loses, bool Refused) found))
            {
                return false;
            }

            if (found.Refused)
            {
                return SaveAs();
            }

            loses = found.Loses;
            if (loses && Services.MessageBoxes.Show(Messages.LosesUnicode(path)) != MessageButton.Ok)
            {
                return false;
            }
        }

        // Nothing moves the caret from here until the save is taken on.
        View.ForgetWaitingMoves();
        SaveRequest request = Editor.PrepareSave(path, encoding) with { ViewTop = View.TopOffset, LosesCharacters = loses };
        if (!TryWork(document.Length, () => DocumentSaver.Save(request, Services.Files.Save), out SaveResult? result))
        {
            return false;
        }

        Editor.CompleteSave(request, result);
        if (result.Error == SaveError.None)
        {
            typedPath = isChosen ? null : typedPath;
            if (loses)
            {
                AddTimeAndDateToLog(staysInPlace: true);
            }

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

        (bool Loses, bool Refused) LookThrough()
        {
            bool cannotHold = DocumentSaver.HasCharactersAnsiCannotHold(document);
            return (cannotHold, cannotHold && !isChosen && !DocumentSaver.CanWrite(document, path, Services.Files.Save));
        }
    }

    /// <summary>Puts another text in the window, the view at its start.</summary>
    /// <param name="document">The text.</param>
    private void Show(TextDocument document)
    {
        typedPath = null;
        Editor.Load(document);
        View.EnsureCaretVisible();
    }

    /// <summary>Opens the file of the command line; one that is not there, in a folder that is, is offered to be made with string 2 (R-023).</summary>
    /// <param name="request">The file and its encoding.</param>
    /// <returns>False after Cancel in string 2, which ends the program.</returns>
    private bool OpenAtStart(StartRequest request)
    {
        string path = PathAtStart(request);
        OpenResult? result = ReadFile(path, request.Encoding);
        if (result?.Win32Error == FileNotFound)
        {
            MessageButton answer = Services.MessageBoxes.Show(Messages.CreateNewFile(path));
            if (answer != MessageButton.Yes || !MakeEmptyFile(path))
            {
                return answer != MessageButton.Cancel;
            }

            result = ReadFile(path, request.Encoding);
        }

        if (result is not null && ShowOrTell(path, result))
        {
            typedPath = path;
        }

        return true;
    }

    /// <summary>The path to open at the start, as Notepad has it: made whole when it names a folder and stood without quotes, a <c>.txt</c> added to a name without an extension that is not there.</summary>
    /// <param name="request">What the command line asks for.</param>
    /// <returns>The path.</returns>
    private static string PathAtStart(StartRequest request)
    {
        string path = !request.IsQuoted && NamesFolder(request.Path) ? Path.GetFullPath(request.Path) : request.Path;
        return HasExtension(path) || File.Exists(path) || (Directory.Exists(path) && !Path.EndsInDirectorySeparator(path)) ? path : path + Strings.TextExtension;
    }

    /// <summary>Whether Windows sees an extension in a path (<c>PathFindExtension</c>): a dot after the last backslash and the last space, even at the end.</summary>
    /// <param name="path">The path.</param>
    /// <returns>True for <c>a.b</c> and <c>a.</c>, false for <c>a.b c</c>.</returns>
    private static bool HasExtension(string path) => path.LastIndexOf('.') > path.AsSpan().LastIndexOfAny('\\', ' ');

    /// <summary>Makes the file string 2 offers. Notepad says nothing when Windows does not let it.</summary>
    /// <param name="path">The file.</param>
    /// <returns>Whether it is there now.</returns>
    private static bool MakeEmptyFile(string path)
    {
        try
        {
            File.OpenHandle(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.ReadWrite).Dispose();
            return true;
        }
        catch (Exception e) when (FileOpener.IsFileError(e))
        {
            return false;
        }
    }

    /// <summary>Runs a flow unless one is under way. A file that can no longer be read in the middle of it is told (R-078).</summary>
    /// <param name="flow">The flow.</param>
    /// <returns>What it gave; false when it was not run, or met such a file.</returns>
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
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Not left to the dispatcher, as a key's is: WPF closes a window whose closing throws, and
            // lets the session end, the changes lost.
            ReportReadError(e);
            return false;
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
    /// <param name="mayGiveUp">Whether it is given up, without a word, when the program shuts down meanwhile.</param>
    /// <returns>False when memory ran out, or the work was given up.</returns>
    private bool TryWork<T>(
        long size, Func<T> work, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out T? result, bool mayGiveUp = false)
    {
        bool isLarge = size > BackgroundLimit;
        if (isLarge)
        {
            givesUp = mayGiveUp;
            SetBusy(true);
        }

        try
        {
            result = (isLarge ? Services.Files.Runner.Run(work, mayGiveUp) : work())!;
            return true;
        }
        catch (OutOfMemoryException)
        {
            result = default;
        }
        catch (OperationCanceledException) when (mayGiveUp)
        {
            result = default;
            return false;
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

    /// <summary>
    /// A file's size, without opening it, which can have to wait for another computer or a virus
    /// scanner. Only a symbolic link is opened, as <see cref="FileInfo"/> gives the link's own size, 0.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <returns>Its bytes; 0 when Windows does not say, which opening it then tells.</returns>
    private static long LengthOf(string path)
    {
        try
        {
            FileInfo info = new(path);
            if (!info.Attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                return info.Length;
            }

            using SafeFileHandle file = File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return RandomAccess.GetLength(file);
        }
        catch (Exception e) when (FileOpener.IsFileError(e))
        {
            return 0;
        }
    }
}

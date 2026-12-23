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

using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Cryptography;
using Microsoft.Win32.SafeHandles;
using NotepadDark10.Core.Text;

namespace NotepadDark10.Core.Editing;

/// <summary>
/// Saves a text: writes the whole of it to a new file in the original's folder, then puts that
/// file in the original's place, so that a save that fails at any point leaves the original as it
/// was (R-031). It runs on any thread. <c>docs/design/editing.md</c> gives the order and what each
/// failure leaves.
/// </summary>
public static class DocumentSaver
{
    /// <summary>How many times the new file is put in place before another program's hold on either file counts.</summary>
    private const int Tries = 10;

    /// <summary>The wait between two of them, in milliseconds.</summary>
    private const int WaitBetweenTries = 200;

    /// <summary>The longest name of a file on NTFS.</summary>
    private const int LongestName = 255;

    /// <summary>The characters decoded at a time.</summary>
    private const int Block = 1 << 20;

    /// <summary>ERROR_SHARING_VIOLATION: another program holds one of the files.</summary>
    private const int SharingViolation = 32;

    /// <summary>ERROR_UNABLE_TO_REMOVE_REPLACED: the same, met later by ReplaceFile; both files keep their names.</summary>
    private const int UnableToRemoveReplaced = 1175;

    /// <summary>Whether saving a text in ANSI would lose characters, which string 27 asks about (R-025). The bytes of an ANSI file are kept whatever they are.</summary>
    /// <param name="document">The text.</param>
    /// <returns>True when a character is not in the code page.</returns>
    public static bool HasCharactersAnsiCannotHold(TextDocument document)
    {
        TextCodec ansi = TextCodec.Ansi(document.AnsiCodePage);
        DocumentReader reader = new(document);
        char[] chars = new char[Block];
        char[] back = new char[Block];
        byte[] bytes = new byte[(long)Block * ansi.MaxBytesPerUtf16Unit];
        foreach ((Piece piece, long start) in document.Tree.PiecesFrom(0))
        {
            if (ReferenceEquals(document.Tree.Sources.Get(piece.Source).Codec, ansi))
            {
                continue;
            }

            long end = start + piece.Length;
            for (long at = start; at < end;)
            {
                int n = reader.ReadChars(at, end, chars, out long next);
                if (next == at)
                {
                    break;
                }

                at = next;
                ReadOnlySpan<char> text = chars.AsSpan(0, n);
                if (System.Text.Ascii.IsValid(text))
                {
                    continue;
                }

                int size = ansi.Encode(text, bytes);
                ansi.Decode(bytes.AsSpan(0, size), back, isEnd: true, out _, out int decoded);
                if (!text.SequenceEqual(back.AsSpan(0, decoded)))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Saves a text.</summary>
    /// <param name="request">The text, the file and the encoding.</param>
    /// <param name="options">Windows' raw write of permissions, and the sizes to go by.</param>
    /// <param name="progress">Told the bytes written so far, on this thread; null for none.</param>
    /// <returns>The text as it goes on after the save, or why nothing was saved.</returns>
    public static SaveResult Save(SaveRequest request, SaveOptions options, IProgress<long>? progress = null)
    {
        FileByteSource? held = request.Document.File?.Held;
        string? temporary = null;
        bool whole = false;
        bool replaces = false;
        bool loosened = false;
        string target = string.Empty;
        try
        {
            string path = Path.GetFullPath(request.Path);
            target = CheckTarget(path, out replaces);
            if (!EncodedSize.Fits(request.Document, request.Encoding, options.MaxFileBytes))
            {
                return new SaveResult(null, SaveError.TooLarge, 0, null);
            }

            EncodedTextWriter writer = WriteNewFile(request, target, replaces, options, progress, ref temporary, out FilePermissions? permissions);
            whole = true;
            if (replaces && held is not null)
            {
                held.AllowReplace();
                loosened = true;
            }

            FileIdentity identity = new(writer.Written, PutInPlace(temporary!, target, replaces, permissions, options));
            temporary = null;
            return ReadFrom(request, path, target, identity, writer, options)
                ?? new SaveResult(request.Document.SavedTo(path, request.Encoding, identity), SaveError.None, 0, null)
                {
                    Caret = request.Caret,
                    Anchor = request.Anchor,
                    ViewTop = request.ViewTop,
                    Undo = request.Undo,
                };
        }
        catch (Exception e)
        {
            if (loosened)
            {
                held!.ForbidReplace();
            }

            // Should Windows have lost the original, the new file, once whole, is the only copy of the text.
            if (temporary is not null && (!whole || !replaces || File.Exists(target)))
            {
                DeleteQuietly(temporary);
            }

            if (!FileOpener.IsFileError(e))
            {
                throw;
            }

            return Failure(e);
        }
    }

    /// <summary>
    /// Whether a text could be saved to its file (R-030), found without writing a byte of it: the file
    /// is checked as <see cref="Save"/> checks it, the new file is made beside it with its permissions
    /// and taken away again, and another program's hold is waited for as long as a save waits.
    /// </summary>
    /// <param name="document">The text.</param>
    /// <param name="path">The file's path.</param>
    /// <param name="options">Windows' raw write of permissions and the hook of the tests.</param>
    /// <returns>
    /// False when the save would be refused the file. True for a full disk, which is no reason to
    /// choose another name (ADR 0055), when the text itself holds the file, which hides whether
    /// another program does too, and for what only the writing or the replace can meet.
    /// </returns>
    internal static bool CanWrite(TextDocument document, string path, SaveOptions options)
    {
        try
        {
            string target = CheckTarget(Path.GetFullPath(path), out bool replaces);

            // Deleted by Windows as it is closed, whoever else opened it meanwhile and also where the
            // user may delete nothing: a file deleted by its name could be left behind (R-073).
            string? made = null;
            MakeNewFile(target, replaces, options, FileOptions.DeleteOnClose, ref made, out _).Dispose();
            return !replaces || document.File?.Held is not null || !OperatingSystem.IsWindows() || IsLetGo(target);
        }
        catch (Exception e) when (FileOpener.IsFileError(e))
        {
            return Failure(e).Error == SaveError.DiskFull;
        }
    }

    /// <summary>Waits for other programs to let a file be deleted, as long as <see cref="PutInPlace"/> does.</summary>
    /// <param name="file">The file.</param>
    /// <returns>False when one still holds it.</returns>
    [SupportedOSPlatform("windows")]
    private static bool IsLetGo(string file)
    {
        for (int attempt = 1; !CheckDeletable(file); attempt++)
        {
            if (attempt == Tries)
            {
                return false;
            }

            Thread.Sleep(WaitBetweenTries);
        }

        return true;
    }

    /// <summary>Checks, before anything is written, that the folder is there and that the user may write and replace the file.</summary>
    /// <param name="path">The file's full path.</param>
    /// <param name="exists">Whether there is such a file to replace.</param>
    /// <returns>The path to write: what a symbolic link leads to, else the path itself; its name as it is on the disk.</returns>
    /// <exception cref="IOException">The folder is missing, or another program holds the file.</exception>
    /// <exception cref="UnauthorizedAccessException">The file is read-only, the user may not write or delete it, or the path names a folder or a stream of a file.</exception>
    private static string CheckTarget(string path, out bool exists)
    {
        exists = File.Exists(path);
        if (Path.GetFileName(path).Contains(':', StringComparison.Ordinal))
        {
            throw new UnauthorizedAccessException("ReplaceFile takes no stream of a file.");
        }

        if (!exists)
        {
            if (Directory.Exists(path))
            {
                throw new UnauthorizedAccessException("The path names a folder.");
            }

            return Directory.Exists(Path.GetDirectoryName(path))
                ? path
                : throw new DirectoryNotFoundException("The folder does not exist.");
        }

        // Asked of a link alone: the framework lists the folder for it, which the user may be denied.
        string target = File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint) ? FollowLink(path) : path;

        // ReplaceFile asks for the right to delete the file, not to write it: without this, a file
        // the user may not write would be replaced all the same.
        using SafeFileHandle writable = File.OpenHandle(target, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite | FileShare.Delete);
        if (OperatingSystem.IsWindows())
        {
            // A hold, also the text's own on its file, is the replace's to deal with.
            CheckDeletable(target);
        }

        return AsOnDisk(target);
    }

    /// <summary>
    /// The file a symbolic link leads to at last. The framework is asked by the link's extended
    /// path, since it then leaves the prefix on what it finds; it takes the same 4 characters off
    /// any other, and <c>\\?\UNC\server\share</c> would be left a relative path.
    /// </summary>
    /// <param name="path">A full path.</param>
    /// <returns>The file's full path; the path itself when it is no link, as a file kept in the cloud.</returns>
    private static string FollowLink(string path) =>
        File.ResolveLinkTarget(Extended(path), returnFinalTarget: true) is { } file ? Ordinary(file.FullName) : path;

    /// <summary>A full path with the prefix that has Windows take it as it is.</summary>
    /// <param name="path">A full path.</param>
    /// <returns>The path; as given when it has that prefix or a device's.</returns>
    internal static string Extended(string path) =>
        path.StartsWith(@"\\?\", StringComparison.Ordinal) || path.StartsWith(@"\\.\", StringComparison.Ordinal) ? path
        : path.StartsWith(@"\\", StringComparison.Ordinal) ? string.Concat(@"\\?\UNC\", path.AsSpan(2))
        : @"\\?\" + path;

    /// <summary>A path without the prefix of <see cref="Extended"/>.</summary>
    /// <param name="path">A full path.</param>
    /// <returns>The path on its drive or its server; as given when it has neither, as a volume's.</returns>
    internal static string Ordinary(string path) =>
        path.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase) ? string.Concat(@"\\", path.AsSpan(8))
        : path.StartsWith(@"\\?\", StringComparison.Ordinal) && path.AsSpan(5).StartsWith(@":\") ? path[4..]
        : path;

    /// <summary>
    /// Checks that the user may delete a file, which ReplaceFile asks for. Without the right the
    /// whole text would be written first, to a new file that, with the same permissions, could not
    /// be deleted either.
    /// </summary>
    /// <param name="file">The file.</param>
    /// <returns>False when the user has the right but a program, this one included, holds the file without sharing deletes.</returns>
    /// <exception cref="UnauthorizedAccessException">The user may not delete it.</exception>
    [SupportedOSPlatform("windows")]
    private static bool CheckDeletable(string file)
    {
        try
        {
            new FileInfo(file).Create(
                FileMode.Open, FileSystemRights.Delete, FileShare.ReadWrite | FileShare.Delete, bufferSize: 1, FileOptions.None, null).Dispose();
            return true;
        }
        catch (IOException e) when (FileOpener.Win32Error(e) == SharingViolation)
        {
            // Windows looks at the right first.
            return false;
        }
    }

    /// <summary>A file's path with its name as the disk has it: ReplaceFile gives the new file the name it is called by, letter case included.</summary>
    /// <param name="file">The file's full path.</param>
    /// <returns>The path; as given when the folder may not be listed, or lists no such name, as for a short name or a stream of a file.</returns>
    internal static string AsOnDisk(string file)
    {
        string name = Path.GetFileName(file);
        EnumerationOptions every = new() { AttributesToSkip = 0, IgnoreInaccessible = false, MatchCasing = MatchCasing.CaseInsensitive };
        string? other = null;
        try
        {
            foreach (string found in Directory.EnumerateFiles(Path.GetDirectoryName(file)!, name, every))
            {
                if (Path.GetFileName(found) == name)
                {
                    return file;
                }

                other = found;
            }
        }
        catch (Exception e) when (FileOpener.IsFileError(e))
        {
            // Also for a stream of a file, whose a:note the framework takes for a path on a drive.
            return file;
        }

        return other ?? file;
    }

    /// <summary>Makes the new file of a save, empty, beside the target and with its permissions.</summary>
    /// <param name="target">The file it is for.</param>
    /// <param name="replaces">Whether there is a target to replace.</param>
    /// <param name="options">Windows' raw write of permissions and the hook of the tests.</param>
    /// <param name="use">What becomes of it: <see cref="FileOptions.DeleteOnClose"/> for one only tried.</param>
    /// <param name="temporary">The new file's path, from the moment it exists.</param>
    /// <param name="permissions">The target's permissions; null without a target, or when it has none to keep.</param>
    /// <returns>The file, open for writing; the caller closes it.</returns>
    /// <exception cref="UnauthorizedAccessException">The folder takes no new file, or the new file would let in users the target does not.</exception>
    private static FileStream MakeNewFile(
        string target, bool replaces, SaveOptions options, FileOptions use, ref string? temporary, out FilePermissions? permissions)
    {
        options.Before?.Invoke(SaveStage.Create);
        string name = Path.GetFileName(target);
        string suffix = $".{RandomNumberGenerator.GetHexString(8, lowercase: true)}.tmp";
        string path = Path.Combine(
            Path.GetDirectoryName(target)!, string.Concat(name.AsSpan(0, Math.Min(name.Length, LongestName - suffix.Length)), suffix));
        FileStream stream = new(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, bufferSize: 0, use);
        temporary = path;
        try
        {
            permissions = replaces && OperatingSystem.IsWindows() ? FilePermissions.Give(options.Permissions, target, path) : null;
            return stream;
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }

    /// <summary>Writes the text to a new file beside the target and flushes it to the disk.</summary>
    /// <param name="request">The text and its encoding.</param>
    /// <param name="target">The file it is for.</param>
    /// <param name="replaces">Whether there is a target to replace, whose permissions it gets before a byte is written.</param>
    /// <param name="options">Windows' raw write of permissions and the hook of the tests.</param>
    /// <param name="progress">Told the bytes written so far.</param>
    /// <param name="temporary">The new file's path, from the moment it exists.</param>
    /// <param name="permissions">The target's permissions; null without a target, or when it has none to keep.</param>
    /// <returns>The writer, which says what it wrote and where the places of the request lie in it.</returns>
    /// <exception cref="UnauthorizedAccessException">The new file would let in users the target does not.</exception>
    private static EncodedTextWriter WriteNewFile(
        SaveRequest request,
        string target,
        bool replaces,
        SaveOptions options,
        IProgress<long>? progress,
        ref string? temporary,
        out FilePermissions? permissions)
    {
        TextDocument document = request.Document;
        using FileStream stream = MakeNewFile(target, replaces, options, FileOptions.None, ref temporary, out permissions);

        options.Before?.Invoke(SaveStage.Size);
        if (EncodedSize.IsExact(document, request.Encoding))
        {
            stream.SetLength(request.Encoding.Mark().Length + EncodedSize.OfSummary(document, document.Tree.Summary, request.Encoding));
        }

        UndoStep? undo = request.Undo;
        long[] places = [request.Caret, request.Anchor, undo?.Start ?? 0, undo is null ? 0 : undo.Start + undo.InsertedLength, request.ViewTop];
        EncodedTextWriter writer = new(document, request.Encoding, stream, places, written =>
        {
            progress?.Report(written);
            options.Before?.Invoke(SaveStage.Write);
        });
        writer.Write();
        stream.SetLength(writer.Written);

        options.Before?.Invoke(SaveStage.Flush);
        stream.Flush(flushToDisk: true);
        return writer;
    }

    /// <summary>
    /// Puts the new file in the target's place, which keeps the target's attributes, permissions
    /// and creation time, or moves it to the target's name when there is none. A hold of another
    /// program on either file, as a virus scanner's, is waited for a moment.
    /// </summary>
    /// <param name="temporary">The new file.</param>
    /// <param name="target">The target.</param>
    /// <param name="replaces">Whether there was a target when the save began.</param>
    /// <param name="permissions">The target's permissions; null when there are none to keep.</param>
    /// <param name="options">The hook of the tests.</param>
    /// <returns>When the file now in place was last written, which tells another program's write from this save's.</returns>
    private static DateTime PutInPlace(string temporary, string target, bool replaces, FilePermissions? permissions, SaveOptions options)
    {
        DateTime written = File.GetLastWriteTimeUtc(temporary);
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                // Each try reads the permissions again: they can change while one waits.
                KeepingPermissions(() =>
                {
                    options.Before?.Invoke(SaveStage.Replace);
                    if (replaces && File.Exists(target))
                    {
                        bool mayChange = permissions is null || !OperatingSystem.IsWindows() || permissions.MayChange;
                        File.Replace(temporary, target, destinationBackupFileName: null, ignoreMetadataErrors: !mayChange);
                    }
                    else
                    {
                        File.Move(temporary, target);
                    }

                    // ReplaceFile copies the target's named streams, as a download's
                    // Zone.Identifier, which counts as a write; so can one that failed before a move.
                    written = LastWritten(target) ?? written;
                });
                return written;
            }
            catch (IOException) when (replaces && !File.Exists(target) && File.Exists(temporary))
            {
                // ReplaceFile can fail with the original gone and the new file under its own name.
                KeepingPermissions(() => File.Move(temporary, target));
                return LastWritten(target) ?? written;
            }
            catch (IOException e) when (attempt < Tries && FileOpener.Win32Error(e) is SharingViolation or UnableToRemoveReplaced)
            {
                Thread.Sleep(WaitBetweenTries);
            }
        }

        void KeepingPermissions(Action put)
        {
            if (permissions is not null && OperatingSystem.IsWindows())
            {
                permissions.Keep(put);
            }
            else
            {
                put();
            }
        }
    }

    /// <summary>When a file was last written.</summary>
    /// <param name="file">The file.</param>
    /// <returns>
    /// The time, in the year 1601 for a file that is gone; null when Windows refuses to say: the file
    /// is saved by then, and that must not fail.
    /// </returns>
    private static DateTime? LastWritten(string file)
    {
        try
        {
            return File.GetLastWriteTimeUtc(file);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// The text read anew from the saved file, when the text read from a held file or the saved
    /// one is over the limit to be read whole (R-059): one piece, the places of the request
    /// carried over, and the undo step when what it would put back is small enough to copy. So is a
    /// text that lost characters, to show what was saved, without its undo step (R-025).
    /// </summary>
    /// <param name="request">What was saved.</param>
    /// <param name="path">The path the user gave.</param>
    /// <param name="target">The file written.</param>
    /// <param name="identity">The file as it was written.</param>
    /// <param name="writer">Where the places of the request lie in it.</param>
    /// <param name="options">The sizes.</param>
    /// <returns>
    /// The text; null when it goes on over the bytes it has: nothing asks for more, the saved file
    /// cannot be opened and is not made anew (<see cref="OpenSaved"/>), memory runs out, or only those
    /// bytes keep the undo step exact.
    /// </returns>
    private static SaveResult? ReadFrom(
        SaveRequest request, string path, string target, FileIdentity identity, EncodedTextWriter writer, SaveOptions options)
    {
        TextDocument before = request.Document;
        if (!request.LosesCharacters && before.File?.Held is null && identity.Length <= options.ReadWholeLimit)
        {
            return null;
        }

        FileText? file = null;
        try
        {
            file = OpenSaved(request, target, identity, options);
            if (file is null)
            {
                return null;
            }

            TextDocument after = TextDocument.FromFile(file, path, before.AnsiCodePage, identity, before.SettledLineEnding);
            DocumentReader reader = new(after);
            long caret = reader.CharacterStart(writer.Positions[0]);
            long anchor = reader.CharacterStart(writer.Positions[1]);
            UndoStep? undo = null;
            if (!request.LosesCharacters && request.Undo is { } step && step.Removed.Length <= options.MaxUndoCopy)
            {
                // Two invalid halves an edit brought together are one character in the file, and the
                // step begins or ends inside it.
                (long start, _, string head, _) = Around(reader, writer.Positions[2], writer.InsidePair[2]);
                (_, long end, _, string tail) = Around(reader, writer.Positions[3], writer.InsidePair[3]);
                if (head.Length + tail.Length > 0 && before.File?.Held?.IsReplaced() != false)
                {
                    // The old bytes are in memory or nobody else's any more: the step stays exact there.
                    file.Dispose();
                    return null;
                }

                options.Before?.Invoke(SaveStage.CopyUndo);
                undo = new UndoStep(start, end - start, CopyInto(after, head, before.WithTree(step.Removed), tail));
            }

            // The editor reads there anew when it takes the text on, and finds a file cut short since.
            file.Held?.ForgetBlocks();

            if (identity.Length < options.SynchronousScanLimit)
            {
                file.Scan(long.MaxValue);
            }
            else
            {
                file.StartScan();
            }

            return new SaveResult(after, SaveError.None, 0, null)
            {
                Caret = caret,
                Anchor = anchor,
                ViewTop = reader.CharacterStart(writer.Positions[4]),
                Undo = undo,
            };
        }
        catch (Exception e)
        {
            // Whatever is thrown, nothing else would let the saved file go.
            file?.Dispose();
            if (!FileOpener.IsFileError(e) && e is not OutOfMemoryException)
            {
                throw;
            }

            // The text is saved; only its source stays the old one.
            return null;
        }
    }

    /// <summary>
    /// The saved file, opened again. A text that lost characters must show as it was saved (R-025): when
    /// another program holds the file or has written it since, its bytes are made anew from the text.
    /// </summary>
    /// <param name="request">What was saved.</param>
    /// <param name="target">The file written.</param>
    /// <param name="identity">The file as it was written.</param>
    /// <param name="options">The limit to be read whole, over which no bytes are made anew.</param>
    /// <returns>The file, its scan not started; null when another program wrote it since and its bytes are not made anew.</returns>
    /// <exception cref="IOException">The file cannot be opened.</exception>
    /// <exception cref="UnauthorizedAccessException">The user may write the file and not read it.</exception>
    private static FileText? OpenSaved(SaveRequest request, string target, FileIdentity identity, SaveOptions options)
    {
        int ansiCodePage = request.Document.AnsiCodePage;
        bool canMakeAnew = request.LosesCharacters && identity.Length <= options.ReadWholeLimit;
        try
        {
            options.Before?.Invoke(SaveStage.Reopen);
            FileText? file = Reopen(target, identity, request.Encoding, ansiCodePage, options);
            if (file is not null || !canMakeAnew)
            {
                return file;
            }
        }
        catch (Exception e) when (canMakeAnew && FileOpener.IsFileError(e))
        {
            // The file is saved all the same.
        }

        byte[] all = new byte[identity.Length];
        using MemoryStream stream = new(all);
        new EncodedTextWriter(request.Document, request.Encoding, stream, [], wrote: null).Write();
        return new FileText(new MemoryByteSource(all), TextCodec.For(request.Encoding, ansiCodePage), request.Encoding, request.Encoding.Mark().Length);
    }

    /// <summary>Opens the saved file as R-059 says: read whole and released, or held when it is large.</summary>
    /// <param name="target">The file.</param>
    /// <param name="identity">The file as it was written.</param>
    /// <param name="encoding">The encoding it was written in.</param>
    /// <param name="ansiCodePage">The Windows ANSI code page.</param>
    /// <param name="options">The limit to be read whole.</param>
    /// <returns>The file, its scan not started; null when another program wrote it since.</returns>
    private static FileText? Reopen(string target, FileIdentity identity, TextEncodingKind encoding, int ansiCodePage, SaveOptions options)
    {
        SafeFileHandle handle = File.OpenHandle(target, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        FileByteSource source = new(handle, identity.Length, target);
        try
        {
            if (new FileIdentity(RandomAccess.GetLength(handle), File.GetLastWriteTimeUtc(handle)) != identity)
            {
                source.Dispose();
                return null;
            }

            IByteSource bytes = source;
            if (identity.Length <= options.ReadWholeLimit)
            {
                byte[] all = new byte[identity.Length];
                source.Read(0, all);
                source.Dispose();
                bytes = new MemoryByteSource(all);
            }

            return new FileText(bytes, TextCodec.For(encoding, ansiCodePage), encoding, encoding.Mark().Length);
        }
        catch
        {
            source.Dispose();
            throw;
        }
    }

    /// <summary>The character a place of the saved text is inside, and its two halves as they were before they met.</summary>
    /// <param name="reader">The saved text.</param>
    /// <param name="place">The place.</param>
    /// <param name="insidePair">Whether it stands for the middle of the surrogate pair that starts there.</param>
    /// <returns>Where the character starts and ends, and the text of its halves; the place twice and no text when it is between two characters.</returns>
    private static (long Start, long End, string Head, string Tail) Around(DocumentReader reader, long place, bool insidePair)
    {
        Span<char> chars = stackalloc char[4];
        if (insidePair)
        {
            reader.ReadChars(place, chars[..2], out long after);
            return (place, after, chars[..1].ToString(), chars[1..2].ToString());
        }

        long start = reader.CharacterStart(place);
        long end = reader.CharacterEnd(place);
        string head = chars[..reader.ReadChars(start, place, chars, out _)].ToString();
        return (start, end, head, chars[..reader.ReadChars(place, end, chars, out _)].ToString());
    }

    /// <summary>Copies a text into the add buffer of another.</summary>
    /// <param name="to">The text whose add buffer takes it.</param>
    /// <param name="head">What goes before it.</param>
    /// <param name="from">The text copied.</param>
    /// <param name="tail">What goes after it.</param>
    /// <returns>Its pieces there.</returns>
    private static PieceTree CopyInto(TextDocument to, string head, TextDocument from, string tail)
    {
        DocumentReader reader = new(from);
        char[] chars = new char[(int)Math.Min(Block, from.Length + 1)];
        long start = to.Added.Length;
        to.Added.Append(head);
        for (long at = 0; at < from.Length;)
        {
            int n = reader.ReadChars(at, chars, out long next);
            if (next == at)
            {
                break;
            }

            to.Added.Append(chars.AsSpan(0, n));
            at = next;
        }

        to.Added.Append(tail);
        return PieceTree.FromPieces(to.Tree.Sources, [new Piece(PieceSource.Added, start, to.Added.Length - start)]);
    }

    /// <summary>Deletes the new file of a save that failed; a file that cannot be deleted stays.</summary>
    /// <param name="path">The file.</param>
    private static void DeleteQuietly(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // What made the save fail is what the user is told.
        }
    }

    /// <summary>The result of a save that failed.</summary>
    /// <param name="e">What was thrown.</param>
    /// <returns>The error, with Windows' code when the exception carries one.</returns>
    private static SaveResult Failure(Exception e)
    {
        int win32 = FileOpener.Win32Error(e);
        SaveError error = e switch
        {
            FileNotFoundException or DirectoryNotFoundException => SaveError.NotFound,
            UnauthorizedAccessException => SaveError.AccessDenied,
            IOException when win32 is SharingViolation or 33 or UnableToRemoveReplaced => SaveError.InUse,
            IOException when win32 is 39 or 112 => SaveError.DiskFull,
            _ => SaveError.Failed,
        };
        return new SaveResult(null, error, win32, e.Message);
    }
}

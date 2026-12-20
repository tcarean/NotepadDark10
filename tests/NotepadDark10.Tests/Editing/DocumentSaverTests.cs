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
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using NotepadDark10.Core.Editing;
using NotepadDark10.Core.Text;
using Xunit;

namespace NotepadDark10.Tests.Editing;

/// <summary>
/// <see cref="DocumentSaver"/> on real files in a scratch folder under %TEMP%: the bytes each
/// encoding gives, what a save keeps of the original, what each failure leaves, and the text that
/// is read anew from the saved file. A held file here is one over a small limit, so that no test
/// writes 256 MiB.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed partial class DocumentSaverTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "NotepadDark10.Tests", Guid.NewGuid().ToString("N"));

    /// <summary>Opens a file of more than 8 bytes held, as R-059 says of one over 256 MiB.</summary>
    private static readonly FileOpenOptions Held = new(1252, new NeverUnicode()) { ReadWholeLimit = 8 };

    /// <summary>Opens a file whole.</summary>
    private static readonly FileOpenOptions Whole = new(1252, new NeverUnicode());

    /// <summary>The sizes of the requirements.</summary>
    private static readonly SaveOptions Defaults = new(new WindowsPermissions());

    /// <summary>Holds a saved file of more than 8 bytes.</summary>
    private static readonly SaveOptions HeldSave = Defaults with { ReadWholeLimit = 8 };

    /// <summary>Makes the scratch folder.</summary>
    public DocumentSaverTests() => Directory.CreateDirectory(folder);

    /// <summary>Removes the scratch folder and whatever the tests left in it.</summary>
    public void Dispose()
    {
        foreach (string file in Directory.GetFiles(folder))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        Directory.Delete(folder, recursive: true);
    }

    /// <summary>An <see cref="ITextUnicodeTest"/> that always answers no.</summary>
    private sealed class NeverUnicode : ITextUnicodeTest
    {
        public bool IsTextUnicode(ReadOnlySpan<byte> bytes, out int flags)
        {
            flags = 0;
            return false;
        }
    }

    private string At(string name) => Path.Combine(folder, name);

    private string Write(string name, byte[] bytes)
    {
        File.WriteAllBytes(At(name), bytes);
        return At(name);
    }

    private string Write(string name, string text) => Write(name, Encoding.UTF8.GetBytes(text));

    private string[] Names() => [.. Directory.GetFiles(folder).Select(f => Path.GetFileName(f)).Order()];

    private static Editor Open(string path, FileOpenOptions options) => new(FileOpener.Open(path, null, options).Document!);

    private static SaveResult Save(SaveRequest request, SaveOptions? options = null, IProgress<long>? progress = null) =>
        DocumentSaver.Save(request, options ?? Defaults, progress);

    private static SaveResult Save(Editor editor, string path, SaveOptions? options = null, TextEncodingKind? encoding = null)
    {
        SaveRequest request = editor.PrepareSave(path, encoding ?? editor.Document.Encoding);
        SaveResult result = Save(request, options);
        editor.CompleteSave(request, result);
        return result;
    }

    private static TextDocument Untitled(string text) => TextDocument.CreateEmpty(1252).Replace(0, 0, text);

    [Theory]
    [InlineData(TextEncodingKind.Utf8, "61C3A90D0AF09F9880")]
    [InlineData(TextEncodingKind.Utf8Bom, "EFBBBF61C3A90D0AF09F9880")]
    [InlineData(TextEncodingKind.Utf16LE, "FFFE6100E9000D000A003DD800DE")]
    [InlineData(TextEncodingKind.Utf16BE, "FEFF006100E9000D000AD83DDE00")]
    [InlineData(TextEncodingKind.Ansi, "61E90D0A3F3F")]
    public void EachEncoding_WritesItsMarkAndItsBytes(TextEncodingKind encoding, string hex)
    {
        string path = At("new.txt");
        SaveResult result = Save(new SaveRequest(Untitled("a\u00E9\r\n\U0001F600"), path, encoding));
        Assert.Equal((SaveError.None, encoding, path), (result.Error, result.Document!.Encoding, result.Document.Path));
        Assert.Equal(hex, Convert.ToHexString(File.ReadAllBytes(path)));
        Assert.Equal(["new.txt"], Names());
    }

    /// <summary>Every encoding to every other, the text typed into a file of the first.</summary>
    [Theory]
    [InlineData(TextEncodingKind.Utf8, TextEncodingKind.Utf16LE)]
    [InlineData(TextEncodingKind.Utf8Bom, TextEncodingKind.Utf16BE)]
    [InlineData(TextEncodingKind.Utf16LE, TextEncodingKind.Utf8)]
    [InlineData(TextEncodingKind.Utf16LE, TextEncodingKind.Utf16BE)]
    [InlineData(TextEncodingKind.Utf16BE, TextEncodingKind.Utf8Bom)]
    [InlineData(TextEncodingKind.Utf8, TextEncodingKind.Utf8Bom)]
    public void ASaveInAnotherEncoding_HoldsTheSameText(TextEncodingKind from, TextEncodingKind to)
    {
        string source = At("source.txt");
        Assert.Equal(SaveError.None, Save(new SaveRequest(Untitled("one \u4E2D\r\ntwo \U0001F600"), source, from)).Error);
        Editor editor = Open(source, Whole);
        Assert.Equal(from, editor.Document.Encoding);
        editor.MoveWordRight(extend: false);
        editor.TypeText("\u0219x ");
        Assert.Equal(SaveError.None, Save(editor, At("other.txt"), encoding: to).Error);
        using TextDocument read = FileOpener.Open(At("other.txt"), null, Whole).Document!;
        Assert.Equal((to, "one \u0219x \u4E2D\r\ntwo \U0001F600"), (read.Encoding, Docs.Text(read)));
    }

    [Fact]
    public void R025_AnUntitledTextInUtf8_WritesSixBytesAndNoMark_AndAnsiCannotHoldIt()
    {
        TextDocument text = Untitled("\u0103\u00EE\u0219");
        Assert.Equal(SaveError.None, Save(new SaveRequest(text, At("ro.txt"), TextEncodingKind.Utf8)).Error);
        Assert.Equal("C483C3AEC899", Convert.ToHexString(File.ReadAllBytes(At("ro.txt"))));
        Assert.True(DocumentSaver.HasCharactersAnsiCannotHold(text));
    }

    [Fact]
    public void AnsiHolds_WhatItsCodePageHas()
    {
        Assert.False(DocumentSaver.HasCharactersAnsiCannotHold(Untitled("plain")));
        Assert.False(DocumentSaver.HasCharactersAnsiCannotHold(Untitled("\u00EE\u20AC\u2026")));
        Assert.False(DocumentSaver.HasCharactersAnsiCannotHold(TextDocument.CreateEmpty(1252)));
        Assert.False(DocumentSaver.HasCharactersAnsiCannotHold(Docs.FromUtf8("a\u00E9")));
        Assert.True(DocumentSaver.HasCharactersAnsiCannotHold(Docs.FromUtf8(new string('a', 200_000) + "\u4E2D")));
    }

    [Fact]
    public void AnAnsiFilesOwnBytes_AreNeverWhatAnsiCannotHold()
    {
        TextDocument file = Docs.FromBytes([0x61, 0x81, 0x8D, 0xE9], TextEncodingKind.Ansi);
        Assert.False(DocumentSaver.HasCharactersAnsiCannotHold(file));
        Assert.True(DocumentSaver.HasCharactersAnsiCannotHold(file.Replace(1, 0, "\u0219")));
    }

    [Fact]
    public void R028_InvalidBytes_AreWrittenBackAsTheyWere()
    {
        byte[] bytes = [0x61, 0xFF, 0xC3, 0xC3, 0x62, 0xE2, 0x82, 0x0A, 0xED, 0xA0, 0x80];
        string path = Write("bad.txt", bytes);
        Editor editor = new(FileOpener.Open(path, TextEncodingKind.Utf8, Whole).Document!);
        editor.TypeText("x");
        Assert.Equal(SaveError.None, Save(editor, path).Error);
        Assert.Equal([0x78, .. bytes], File.ReadAllBytes(path));
    }

    [Fact]
    public void R074_ANulByte_IsWrittenBackAsItWas()
    {
        string path = Write("zero.txt", "hello\0world");
        Editor editor = Open(path, Whole);
        editor.MoveToEnd(extend: false);
        editor.TypeText("x");
        Save(editor, path);
        Assert.Equal("hello\0worldx"u8.ToArray(), File.ReadAllBytes(path));
    }

    [Fact]
    public void R029_LineEndsInTheFile_AreWrittenBackAsTheyWere()
    {
        string path = Write("mixed.txt", "a\nb\r\nc\rd");
        Editor editor = Open(path, Whole);
        editor.MoveToEnd(extend: false);
        editor.InsertLineBreak();
        Save(editor, path);
        Assert.Equal("a\nb\r\nc\rd\n"u8.ToArray(), File.ReadAllBytes(path));
    }

    [Fact]
    public void TheOddLastByteOfAUtf16File_StaysLast_AndIsDroppedBeforeTypedText()
    {
        byte[] odd = [0xFF, 0xFE, 0x61, 0x00, 0x62];
        string path = Write("odd.txt", odd);
        Editor editor = Open(path, Whole);
        editor.TypeText("x");
        Save(editor, path);
        Assert.Equal("FFFE7800610062", Convert.ToHexString(File.ReadAllBytes(path)));
        editor.MoveToEnd(extend: false);
        editor.TypeText("y");
        Save(editor, path);
        Assert.Equal("FFFE780061007900", Convert.ToHexString(File.ReadAllBytes(path)));
    }

    [Fact]
    public void ASurrogatePairInTwoPieces_IsWrittenAsOneCharacter()
    {
        TextDocument text = Untitled("\uD83Dz").Replace(1, 0, "\uDE00");
        Save(new SaveRequest(text, At("pair.txt"), TextEncodingKind.Utf8));
        Assert.Equal("F09F98807A", Convert.ToHexString(File.ReadAllBytes(At("pair.txt"))));
        Save(new SaveRequest(Untitled("a\uD83D"), At("lone.txt"), TextEncodingKind.Utf8));
        Assert.Equal("61EFBFBD", Convert.ToHexString(File.ReadAllBytes(At("lone.txt"))));
    }

    [Fact]
    public void ATextOfManyBlocks_IsWrittenWhole()
    {
        string text = string.Concat(Enumerable.Range(0, 300_000).Select(i => $"{i} \u00E9\U0001F600\r\n"));
        Save(new SaveRequest(Docs.FromUtf8(text), At("long16.txt"), TextEncodingKind.Utf16LE));
        Assert.True(text == File.ReadAllText(At("long16.txt")));
        long last = 0;
        Save(new SaveRequest(Docs.FromUtf8(text), At("long8.txt"), TextEncodingKind.Utf8), null, new Inline(n => last = n));
        Assert.True(text == File.ReadAllText(At("long8.txt")));
        Assert.Equal(new FileInfo(At("long8.txt")).Length, last);
    }

    /// <summary>A Replace All leaves a piece for every match and one for the text between: they are not a write each.</summary>
    [Fact]
    public void ATextOfManySmallPieces_IsWrittenInBlocks()
    {
        string lines = string.Concat(Enumerable.Repeat("one needle\n", 5_000));
        TextDocument document = Docs.FromUtf8(lines);
        long omega = document.Added.Append("omega");
        List<Piece> pieces = [];
        for (int at = 0; at < lines.Length; at += 11)
        {
            pieces.Add(new Piece(PieceSource.File, at, 4));
            pieces.Add(new Piece(PieceSource.Added, omega, 5));
            pieces.Add(new Piece(PieceSource.File, at + 10, 1));
        }

        TextDocument replaced = document.WithTree(PieceTree.FromPieces(document.Tree.Sources, pieces));
        foreach (TextEncodingKind encoding in new[] { TextEncodingKind.Utf8, TextEncodingKind.Utf16LE })
        {
            List<long> reports = [];
            Assert.Equal(SaveError.None, Save(new SaveRequest(replaced, At("many.txt"), encoding), null, new Inline(reports.Add)).Error);
            Assert.True(lines.Replace("needle", "omega", StringComparison.Ordinal) == File.ReadAllText(At("many.txt")));
            Assert.Equal([new FileInfo(At("many.txt")).Length], reports);
        }
    }

    /// <summary>Progress reported on the caller's thread.</summary>
    private sealed class Inline(Action<long> report) : IProgress<long>
    {
        public void Report(long value) => report(value);
    }

    [Fact]
    public void R031_TheSavedFile_KeepsTheOriginalsAttributesPermissionsAndCreationTime()
    {
        string path = Write("kept.txt", "old");
        DateTime created = new(2001, 2, 3, 4, 5, 6, DateTimeKind.Utc);
        File.SetCreationTimeUtc(path, created);
        File.SetAttributes(path, FileAttributes.Hidden | FileAttributes.Archive);
        Icacls(path, "/grant", "*S-1-5-32-546:(R)");
        string permissions = Icacls(path);
        Editor editor = Open(path, Whole);
        editor.TypeText("x");
        Assert.Equal(SaveError.None, Save(editor, path).Error);
        Assert.Equal("xold", File.ReadAllText(path));
        Assert.Equal((created, FileAttributes.Hidden | FileAttributes.Archive), (File.GetCreationTimeUtc(path), File.GetAttributes(path)));
        Assert.Equal(permissions, Icacls(path));
    }

    /// <summary>Who may not read the original may not read the new file either, before it takes the original's place.</summary>
    [Fact]
    public void TheNewFile_HasTheOriginalsPermissions_FromTheMomentItIsMade()
    {
        string path = Write("private.txt", "old");
        Icacls(folder, "/grant", "*S-1-5-32-546:(OI)(CI)(R)");
        Icacls(path, "/inheritance:r", "/grant", $"{Environment.UserDomainName}\\{Environment.UserName}:(F)");
        string permissions = Icacls(path);
        string made = string.Empty;
        SaveOptions options = Defaults with
        {
            Before = stage =>
            {
                if (stage == SaveStage.Size)
                {
                    made = Icacls(Directory.GetFiles(folder, "*.tmp").Single());
                }
            },
        };
        Assert.Equal(SaveError.None, Save(new SaveRequest(Untitled("new"), path, TextEncodingKind.Utf8), options).Error);
        Assert.Equal(Entries(permissions), Entries(made));
        Assert.Equal(permissions, Icacls(path));
        Assert.Equal("new", File.ReadAllText(path));
    }

    /// <summary>The entries a file takes from its folder stay the folder's, so that a later change there reaches the file.</summary>
    [Fact]
    public void R031_AnOrdinaryFile_GoesOnInheritingItsFoldersPermissions()
    {
        string path = Write("plain.txt", "the old text");
        string permissions = Icacls(path);
        Assert.Contains("(I)", permissions, StringComparison.Ordinal);
        foreach (FileOpenOptions open in new[] { Whole, Held })
        {
            Editor editor = Open(path, open);
            editor.TypeText("x");
            Assert.Equal(SaveError.None, Save(editor, path, open == Held ? HeldSave : null).Error);
            Assert.Equal(permissions, Icacls(path));
            editor.Document.Dispose();
        }

        Icacls(folder, "/grant", "*S-1-5-32-546:(OI)(CI)(R)");
        Assert.Contains(Entries(Icacls(path)), e => e.EndsWith(":(I)(R)", StringComparison.Ordinal));
    }

    /// <summary>Makes a file in a folder that only the user may read and moves it to one that guests may read too; its path there.</summary>
    private string MovedFromAPrivateFolder()
    {
        string home = At("home");
        Directory.CreateDirectory(home);
        Icacls(home, "/inheritance:r", "/grant", $"{Me}:(OI)(CI)(F)");
        Icacls(folder, "/grant", "*S-1-5-32-546:(OI)(CI)(R)");
        File.WriteAllText(Path.Combine(home, "moved.txt"), "the old text");
        File.Move(Path.Combine(home, "moved.txt"), At("moved.txt"));
        return At("moved.txt");
    }

    /// <summary>ReplaceFile gives the new text what the folder hands down, before anything can be set back, unless the original is closed to it by then; a save that fails opens it again.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void R031_AMovedFile_IsClosedToItsFolder_WhileItIsReplacedAlone(bool fails)
    {
        string path = MovedFromAPrivateFolder();
        string permissions = Icacls(path);
        bool closed = false;
        SaveOptions options = Defaults with
        {
            Before = stage =>
            {
                if (stage == SaveStage.Replace)
                {
                    closed = new FileInfo(path).GetAccessControl().AreAccessRulesProtected;
                    if (fails)
                    {
                        throw new IOException("full", unchecked((int)0x80070070));
                    }
                }
            },
        };
        SaveError error = Save(new SaveRequest(Untitled("new"), path, TextEncodingKind.Utf8), options).Error;
        Assert.Equal(fails ? SaveError.DiskFull : SaveError.None, error);
        Assert.True(closed);
        Assert.Equal(permissions, Icacls(path));
        Assert.False(new FileInfo(path).GetAccessControl().AreAccessRulesProtected);
        Assert.Equal(fails ? "the old text" : "new", File.ReadAllText(path));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void R031_AFileThatWindowsLosesHalfway_KeepsItsPermissions(bool moved)
    {
        string path = moved ? MovedFromAPrivateFolder() : Write("plain.txt", "the old text");
        string permissions = Icacls(path);
        bool failed = false;
        SaveOptions options = Defaults with
        {
            Before = stage =>
            {
                if (stage == SaveStage.Replace && !failed)
                {
                    // Error 1176 after ReplaceFile gave the new file the folder's entries.
                    failed = true;
                    if (moved)
                    {
                        Icacls(Directory.GetFiles(folder, "*.tmp").Single(), "/reset");
                    }

                    File.Delete(path);
                    throw new IOException("Unable to move the replacement file.", unchecked((int)0x80070498));
                }
            },
        };
        Assert.Equal(SaveError.None, Save(new SaveRequest(Untitled("new"), path, TextEncodingKind.Utf8), options).Error);
        Assert.Equal("new", File.ReadAllText(path));
        Assert.Equal(permissions, Icacls(path));
    }

    /// <summary>Another program deletes the original while its new text is written.</summary>
    [Fact]
    public void R031_AnOrdinaryFileDeletedMeanwhile_ComesBackInheritingAsItDid()
    {
        string path = Write("plain.txt", "the old text");
        string permissions = Icacls(path);
        SaveOptions options = Defaults with
        {
            Before = stage =>
            {
                if (stage == SaveStage.Flush)
                {
                    File.Delete(path);
                }
            },
        };
        Assert.Equal(SaveError.None, Save(new SaveRequest(Untitled("new"), path, TextEncodingKind.Utf8), options).Error);
        Assert.Equal("new", File.ReadAllText(path));
        Assert.Equal(permissions, Icacls(path));
    }

    /// <summary>A folder can give each file's maker an entry of their own, so a file another user made inherits others than the one saving would get.</summary>
    [Fact]
    public void R031_AFileAnotherUserMade_GoesOnInheriting()
    {
        string path = Write("theirs.txt", "the old text");
        SetSddl(path, Sddl(path) + "(A;ID;FR;;;BG)");
        string permissions = Icacls(path);
        Assert.Contains(Entries(permissions), e => e.EndsWith(":(I)(R)", StringComparison.Ordinal));
        Assert.Equal(SaveError.None, Save(new SaveRequest(Untitled("new"), path, TextEncodingKind.Utf8)).Error);
        Assert.Equal(permissions, Icacls(path));
        Icacls(folder, "/grant", "*S-1-5-32-545:(OI)(CI)(R)");
        Assert.Contains(Entries(Icacls(path)), e => e.Contains("Users:(I)(R)", StringComparison.Ordinal));
    }

    /// <summary>The access list of a file as text.</summary>
    private static string Sddl(string path) => new FileInfo(path).GetAccessControl().GetSecurityDescriptorSddlForm(AccessControlSections.Access);

    /// <summary>Gives a file an access list exactly, which icacls does not: it takes what a file inherits anew.</summary>
    private static void SetSddl(string path, string sddl)
    {
        RawSecurityDescriptor list = new(sddl);
        byte[] descriptor = new byte[list.BinaryLength];
        list.GetBinaryForm(descriptor, 0);
        using FileStream file = new FileInfo(path).Create(
            FileMode.Open, FileSystemRights.ChangePermissions, FileShare.ReadWrite | FileShare.Delete, 1, FileOptions.None, null);
        Assert.True(new WindowsPermissions().Write(file.SafeFileHandle, descriptor));
    }

    /// <summary>A hard link goes on showing the old text (R-031), under the permissions it had.</summary>
    [Fact]
    public void R031_AHardLinkInAnotherFolder_KeepsItsPermissions()
    {
        string moved = MovedFromAPrivateFolder();
        string link = Path.Combine(At("home"), "link.txt");
        Assert.True(CreateHardLinkW(link, moved, 0));
        string permissions = Icacls(link);
        Assert.Equal(SaveError.None, Save(new SaveRequest(Untitled("new"), moved, TextEncodingKind.Utf8)).Error);
        Assert.Equal(("new", "the old text"), (File.ReadAllText(moved), File.ReadAllText(link)));
        Assert.Equal(permissions, Icacls(link));
        Assert.False(new FileInfo(link).GetAccessControl().AreAccessRulesProtected);
    }

    /// <summary>OWNER RIGHTS takes from a file's maker the right to change its permissions, as a share that grants no more than Change does.</summary>
    [Fact]
    public void AFileWhosePermissionsTheUserMayNotChange_IsSaved()
    {
        string inner = At("inner");
        Directory.CreateDirectory(inner);
        Icacls(inner, "/inheritance:r", "/grant", $"{Me}:(F)", $"{Me}:(OI)(CI)(IO)(M)", "*S-1-3-4:(OI)(CI)(IO)(M)");
        string path = Path.Combine(inner, "notes.txt");
        File.WriteAllText(path, "old");
        string permissions = Icacls(path);
        Assert.Equal(SaveError.None, Save(new SaveRequest(Untitled("new"), path, TextEncodingKind.Utf8)).Error);
        Assert.Equal("new", File.ReadAllText(path));
        Assert.Equal(permissions, Icacls(path));
        Assert.Equal([path], Directory.GetFiles(inner));
    }

    /// <summary>The new file would have the folder's permissions for good, and they let guests in: the file is refused, so that Save As opens.</summary>
    [Fact]
    public void R031_AStricterFileWhosePermissionsTheUserMayNotChange_IsDenied()
    {
        string inner = At("inner");
        Directory.CreateDirectory(inner);
        Icacls(inner, "/inheritance:r", "/grant", $"{Me}:(F)", $"{Me}:(OI)(CI)(IO)(M)", "*S-1-3-4:(OI)(CI)(IO)(M)", "*S-1-5-32-546:(OI)(CI)(IO)(R)");
        string path = Path.Combine(inner, "salaries.txt");
        File.WriteAllText(path, "old");
        File.Delete(path);
        File.WriteAllText(At("salaries.txt"), "old");
        SetSddl(At("salaries.txt"), $"D:P(A;;0x1301bf;;;OW)(A;;0x1301bf;;;{MySid})");
        File.Move(At("salaries.txt"), path);
        string permissions = Icacls(path);
        List<SaveStage> stages = [];
        Assert.Equal(
            SaveError.AccessDenied,
            Save(new SaveRequest(Untitled("new"), path, TextEncodingKind.Utf8), Defaults with { Before = stages.Add }).Error);
        Assert.Equal([SaveStage.Create], stages);
        Assert.Equal(("old", permissions), (File.ReadAllText(path), Icacls(path)));
        Assert.Equal([path], Directory.GetFiles(inner));
    }

    /// <summary>Permissions of a new file against those of the original, which the new file cannot be given.</summary>
    [Theory]
    [InlineData("D:(A;ID;0x1301bf;;;BU)", "D:(A;;0x1301bf;;;BU)", false)]
    [InlineData("D:(A;ID;0x1301bf;;;BU)(A;ID;FR;;;BG)", "D:(A;;0x1301bf;;;BU)", true)]
    [InlineData("D:(A;ID;0x1301bf;;;BU)", "D:(A;;FR;;;BU)", true)]
    [InlineData("D:(A;ID;FR;;;BU)", "D:(A;;0x1301bf;;;BU)(A;;FR;;;BG)", false)]
    [InlineData("D:(A;ID;0x1301bf;;;BU)", "D:(A;;0x1301bf;;;WD)", false)]
    [InlineData("D:(A;ID;FA;;;BU)", "D:(A;;0x1301bf;;;WD)", true)]
    [InlineData("D:(XA;ID;FR;;;BU;(Member_of {SID(BA)}))", "D:(XA;;FR;;;BU;(Member_of {SID(BA)}))", false)]
    [InlineData("D:(XA;ID;FR;;;BU;(Member_of {SID(BA)}))", "D:(XA;;FR;;;BU;(Member_of {SID(BG)}))", true)]
    [InlineData("O:S-1-5-21-1-2-3-1001D:(A;ID;FA;;;S-1-5-21-1-2-3-1001)(A;ID;FR;;;BU)", "D:(A;;FA;;;S-1-5-21-1-2-3-1002)(A;;FR;;;BU)", false)]
    [InlineData("O:S-1-5-21-1-2-3-1001D:(A;ID;FA;;;S-1-5-21-1-2-3-1003)(A;ID;FR;;;BU)", "D:(A;;FA;;;S-1-5-21-1-2-3-1002)(A;;FR;;;BU)", true)]
    [InlineData("O:BAD:(A;ID;FA;;;BA)", "D:(A;;FR;;;BU)", true)]
    [InlineData("D:(A;ID;FR;;;WD)", "D:(D;;FR;;;BG)(A;;FR;;;WD)", true)]
    [InlineData("D:(D;ID;FR;;;BG)(A;ID;FR;;;WD)", "D:(D;;FR;;;BG)(A;;FR;;;WD)", false)]
    [InlineData("D:(A;ID;FR;;;WD)(D;ID;FR;;;BG)", "D:(D;;FR;;;BG)(A;;FR;;;WD)", true)]
    [InlineData("D:(A;ID;FR;;;WD)(D;ID;FR;;;BG)", "D:(A;;FR;;;WD)(D;;FR;;;BG)", false)]
    public void ANewFilesPermissions_LetInMoreThanTheOriginals(string made, string original, bool more) =>
        Assert.Equal(more, FilePermissions.LetsInMore(new RawSecurityDescriptor(made), new RawSecurityDescriptor(original)));

    /// <summary>Somebody else takes access away while the text is written, and the user may not give the new file less: it is refused, not saved with what the original had before.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void R031_AccessTakenAwayThatTheNewFileWouldKeep_IsDenied(bool byTheFolder)
    {
        string inner = At("inner");
        Directory.CreateDirectory(inner);
        if (byTheFolder)
        {
            Icacls(inner, "/inheritance:r", "/grant", $"{Me}:(F)", $"{Me}:(OI)(CI)(IO)(M)", "*S-1-3-4:(OI)(CI)(IO)(M)", "*S-1-5-32-546:(OI)(CI)(IO)(R)");
        }

        // The one who may change the permissions, whatever they become.
        File.WriteAllText(At("shared.txt"), "old");
        using FileStream administrator = new FileInfo(At("shared.txt")).Create(
            FileMode.Open, FileSystemRights.ChangePermissions, FileShare.ReadWrite | FileShare.Delete, 1, FileOptions.None, null);
        string without = $"D:P(A;;0x1301bf;;;OW)(A;;0x1301bf;;;{MySid})";
        Set(without + "(A;;FR;;;BG)");
        string path = Path.Combine(inner, "shared.txt");
        File.Move(At("shared.txt"), path);
        SaveOptions options = Defaults with
        {
            Before = stage =>
            {
                if (stage == SaveStage.Flush)
                {
                    Set(without);
                }
            },
        };
        Assert.Equal(SaveError.AccessDenied, Save(new SaveRequest(Untitled("new"), path, TextEncodingKind.Utf8), options).Error);
        Assert.Equal("old", File.ReadAllText(path));
        Assert.DoesNotContain(Entries(Icacls(path)), e => e.Contains("Guests", StringComparison.Ordinal));
        Assert.Equal([path], Directory.GetFiles(inner));

        void Set(string sddl)
        {
            RawSecurityDescriptor list = new(sddl);
            byte[] descriptor = new byte[list.BinaryLength];
            list.GetBinaryForm(descriptor, 0);
            Assert.True(new WindowsPermissions().Write(administrator.SafeFileHandle, descriptor));
        }
    }

    /// <summary>The user as Windows numbers them.</summary>
    private static string MySid => WindowsIdentity.GetCurrent().User!.Value;

    /// <summary>With the original's own OWNER RIGHTS the user may no more change the new file than the original.</summary>
    [Fact]
    public void R031_AFileThatKeepsItsMakerFromChangingItsPermissions_IsSavedWithThem()
    {
        string path = Write("fixed.txt", "old");
        SetSddl(path, $"D:P(A;;0x1301bf;;;OW)(A;;0x1301bf;;;{MySid})");
        string permissions = Icacls(path);
        Assert.Equal(SaveError.None, Save(new SaveRequest(Untitled("new"), path, TextEncodingKind.Utf8)).Error);
        Assert.Equal(("new", permissions), (File.ReadAllText(path), Icacls(path)));
        Assert.Equal(["fixed.txt"], Names());
    }

    /// <summary>A replace that another program holds up is tried for a while, and the permissions can change in it too.</summary>
    [Fact]
    public void R031_AccessTakenAwayBetweenTwoTries_StaysTakenAway()
    {
        string path = Write("held.txt", "old");
        string mine = Sddl(path);
        SetSddl(path, mine + "(A;;FR;;;BG)");
        FileStream? hold = null;
        int tries = 0;
        SaveOptions options = Defaults with
        {
            Before = stage =>
            {
                if (stage == SaveStage.Replace && ++tries == 1)
                {
                    hold = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    SetSddl(path, mine);
                }
                else
                {
                    hold?.Dispose();
                }
            },
        };
        Assert.Equal(SaveError.None, Save(new SaveRequest(Untitled("new"), path, TextEncodingKind.Utf8), options).Error);
        Assert.Equal(2, tries);
        Assert.Equal("new", File.ReadAllText(path));
        Assert.DoesNotContain(Entries(Icacls(path)), e => e.Contains("Guests", StringComparison.Ordinal));
    }

    /// <summary>Access taken away while the new text is written does not come back.</summary>
    [Fact]
    public void R031_AccessTakenAwayDuringTheSave_StaysTakenAway()
    {
        string path = MovedFromAPrivateFolder();
        string mine = Sddl(path);
        SetSddl(path, mine + "(A;;FR;;;BG)");
        Assert.Contains(Entries(Icacls(path)), e => e.Contains("Guests", StringComparison.Ordinal));
        SaveOptions options = Defaults with
        {
            Before = stage =>
            {
                if (stage == SaveStage.Flush)
                {
                    SetSddl(path, mine);
                }
            },
        };
        Assert.Equal(SaveError.None, Save(new SaveRequest(Untitled("new"), path, TextEncodingKind.Utf8), options).Error);
        Assert.DoesNotContain(Entries(Icacls(path)), e => e.Contains("Guests", StringComparison.Ordinal));
    }

    /// <summary>A file moved within a disk keeps what it inherited where it was; ReplaceFile alone would give it what its new folder hands down.</summary>
    [Fact]
    public void R031_AFileMovedFromAPrivateFolder_StaysAsPrivateAfterASave()
    {
        string home = At("home");
        Directory.CreateDirectory(home);
        Icacls(home, "/inheritance:r", "/grant", $"{Me}:(OI)(CI)(F)");
        Icacls(folder, "/grant", "*S-1-5-32-546:(OI)(CI)(R)");
        foreach (FileOpenOptions open in new[] { Whole, Held })
        {
            File.WriteAllText(Path.Combine(home, "moved.txt"), "the old text");
            string path = At("moved.txt");
            File.Move(Path.Combine(home, "moved.txt"), path, overwrite: true);
            string permissions = Icacls(path);
            Editor editor = Open(path, open);
            editor.TypeText("x");
            Assert.Equal(SaveError.None, Save(editor, path, open == Held ? HeldSave : null).Error);
            Assert.Equal(permissions, Icacls(path));
            editor.Document.Dispose();
        }
    }

    /// <summary>The user the tests run as.</summary>
    private static string Me => $"{Environment.UserDomainName}\\{Environment.UserName}";

    /// <summary>ReplaceFile needs the right to delete the original, and so would the removal of a new file made with its permissions.</summary>
    [Fact]
    public void AFileTheUserMayWriteButNotDelete_IsDeniedBeforeANewFileIsMade()
    {
        string inner = At("inner");
        Directory.CreateDirectory(inner);
        Icacls(inner, "/inheritance:r", "/grant", $"{Me}:(OI)(CI)(M)");
        string path = Path.Combine(inner, "notes.txt");
        File.WriteAllText(path, "old");
        Icacls(path, "/inheritance:r", "/grant", $"{Me}:(R,W)");
        try
        {
            List<SaveStage> stages = [];
            SaveOptions options = Defaults with { Before = stages.Add };
            Assert.Equal((SaveError.AccessDenied, 5), Error(Save(new SaveRequest(Untitled("new"), path, TextEncodingKind.Utf8), options)));
            Assert.Empty(stages);

            // So it is when the text holds the file itself.
            File.WriteAllText(path, "the old text");
            Editor editor = Open(path, Held);
            editor.TypeText("x");
            Assert.Equal((SaveError.AccessDenied, 5), Error(Save(editor, path, options)));
            Assert.Empty(stages);
            editor.Document.Dispose();
            File.WriteAllText(path, "old");
            Assert.Equal("old", File.ReadAllText(path));
            Assert.Equal([path], Directory.GetFiles(inner));
        }
        finally
        {
            foreach (string file in Directory.GetFiles(inner))
            {
                Icacls(file, "/grant", $"{Me}:(F)");
            }
        }
    }

    [Theory]
    [InlineData("README.md", "readme.md")]
    [InlineData("notes.txt", "NOTES.TXT")]
    public void ASave_KeepsTheNameAsItIsOnTheDisk(string name, string opened)
    {
        File.SetAttributes(Write(name, "old"), FileAttributes.Hidden);
        Editor editor = Open(At(opened), Whole);
        editor.TypeText("x");
        Assert.Equal(SaveError.None, Save(editor, At(opened)).Error);
        Assert.Equal([name], Names());
        Assert.Equal("xold", File.ReadAllText(At(name)));
    }

    /// <summary>What a link leads to is asked for, and comes back, as an extended path, since the framework spoils a network one otherwise.</summary>
    [Theory]
    [InlineData(@"C:\Notes\todo.txt", @"\\?\C:\Notes\todo.txt")]
    [InlineData(@"\\server\share\todo.txt", @"\\?\UNC\server\share\todo.txt")]
    public void TheExtendedPathOfALink_AndBack(string ordinary, string extended)
    {
        Assert.Equal((extended, extended), (DocumentSaver.Extended(ordinary), DocumentSaver.Extended(extended)));
        Assert.Equal((ordinary, ordinary), (DocumentSaver.Ordinary(extended), DocumentSaver.Ordinary(ordinary)));
    }

    /// <summary>A path that has no shorter form stays as it is.</summary>
    [Theory]
    [InlineData(@"\\?\Volume{0b1e7d9c-0000-0000-0000-100000000000}\todo.txt")]
    [InlineData(@"\\.\C:\Notes\todo.txt")]
    public void AVolumesOrADevicesPath_StaysAsItIs(string path) =>
        Assert.Equal((path, path), (DocumentSaver.Extended(path), DocumentSaver.Ordinary(path)));

    /// <summary>ReplaceFile takes no stream of a file.</summary>
    [Fact]
    public void AStreamOfAFile_IsDeniedBeforeAnythingIsWritten()
    {
        string path = Write("host.txt", "host");
        File.WriteAllText(path + ":note", "old");
        List<SaveStage> stages = [];
        SaveOptions options = Defaults with { Before = stages.Add };
        Assert.Equal(SaveError.AccessDenied, Save(new SaveRequest(Untitled("new"), path + ":note", TextEncodingKind.Utf8), options).Error);
        Assert.Empty(stages);
        Assert.Equal(("host", "old"), (File.ReadAllText(path), File.ReadAllText(path + ":note")));
    }

    /// <summary>The entries icacls prints, without the spaces that line them up under the path.</summary>
    private static string[] Entries(string icacls) =>
        [.. icacls.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)];

    /// <summary>The name cannot be read from such a folder, nor need it be: the file is replaced under the name given.</summary>
    [Fact]
    public void AFileInAFolderTheUserMayNotList_IsSaved()
    {
        string inner = At("unlisted");
        Directory.CreateDirectory(inner);
        string path = Path.Combine(inner, "notes.txt");
        File.WriteAllText(path, "old");
        Icacls(inner, "/deny", $"{Me}:(RD)");
        try
        {
            Assert.Throws<UnauthorizedAccessException>(() => Directory.GetFiles(inner));
            Assert.Equal(SaveError.None, Save(new SaveRequest(Untitled("new"), path, TextEncodingKind.Utf8)).Error);
        }
        finally
        {
            Icacls(inner, "/remove:d", Me);
        }

        Assert.Equal("new", File.ReadAllText(path));
        Assert.Equal([path], Directory.GetFiles(inner));
    }

    [Fact]
    public void R031_AHardLinkToTheOriginal_GoesOnShowingTheOldText()
    {
        string path = Write("linked.txt", "old");
        Assert.True(CreateHardLinkW(At("link.txt"), path, 0));
        Editor editor = Open(path, Whole);
        editor.TypeText("x");
        Assert.Equal(SaveError.None, Save(editor, path).Error);
        Assert.Equal(("xold", "old"), (File.ReadAllText(path), File.ReadAllText(At("link.txt"))));
    }

    [Fact]
    public void AReadOnlyFile_IsRefused_AndTheTextKeepsItsChanges()
    {
        string path = Write("ro.txt", "old");
        File.SetAttributes(path, FileAttributes.ReadOnly);
        Editor editor = Open(path, Whole);
        editor.TypeText("x");
        Assert.Equal(SaveError.AccessDenied, Save(editor, path).Error);
        Assert.True(editor.IsModified);
        Assert.Equal(("old", FileAttributes.ReadOnly), (File.ReadAllText(path), File.GetAttributes(path)));
        Assert.Equal(["ro.txt"], Names());
    }

    [Fact]
    public void AFileAnotherProgramHolds_IsInUse()
    {
        string path = Write("held.txt", "old");
        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.Equal((SaveError.InUse, 32), Error(Save(new SaveRequest(Untitled("new"), path, TextEncodingKind.Utf8))));
        }

        using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        {
            Assert.Equal((SaveError.InUse, 32), Error(Save(new SaveRequest(Untitled("new"), path, TextEncodingKind.Utf8))));
        }

        Assert.Equal("old", File.ReadAllText(path));
        Assert.Equal(["held.txt"], Names());
    }

    [Fact]
    public void AFileHeldForAMoment_IsSavedOnceItIsLetGo()
    {
        string path = Write("scanned.txt", "old");
        FileStream? scanner = null;
        SaveOptions options = Defaults with
        {
            Before = stage =>
            {
                if (stage == SaveStage.Replace)
                {
                    // Held at the first try, as a virus scanner may; gone at the second.
                    FileStream? first = scanner;
                    scanner = first is null ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite) : first;
                    first?.Dispose();
                }
            },
        };
        Assert.Equal(SaveError.None, Save(new SaveRequest(Untitled("new"), path, TextEncodingKind.Utf8), options).Error);
        Assert.Equal("new", File.ReadAllText(path));
    }

    [Fact]
    public void AMissingFolder_IsNotFound_AndAFolderAsTheFile_IsDenied()
    {
        Assert.Equal(SaveError.NotFound, Save(new SaveRequest(Untitled("a"), At(Path.Combine("none", "a.txt")), TextEncodingKind.Utf8)).Error);
        Directory.CreateDirectory(At("folder"));
        Assert.Equal(SaveError.AccessDenied, Save(new SaveRequest(Untitled("a"), At("folder"), TextEncodingKind.Utf8)).Error);
        Assert.Empty(Names());
    }

    [Fact]
    public void AFolderTheUserMayNotWrite_IsDenied()
    {
        string denied = At("denied");
        Directory.CreateDirectory(denied);
        string me = $"{Environment.UserDomainName}\\{Environment.UserName}";
        Icacls(denied, "/deny", $"{me}:(WD,AD)");
        try
        {
            Assert.Equal(SaveError.AccessDenied, Save(new SaveRequest(Untitled("a"), Path.Combine(denied, "a.txt"), TextEncodingKind.Utf8)).Error);
        }
        finally
        {
            Icacls(denied, "/remove:d", me);
        }

        Assert.Empty(Directory.GetFiles(denied));
    }

    /// <summary>The file itself can be written, as Notepad does (ADR 0050).</summary>
    [Fact]
    public void AFileInAFolderThatTakesNoNewOnes_IsDenied()
    {
        string inner = At("full");
        Directory.CreateDirectory(inner);
        string path = Path.Combine(inner, "hosts");
        File.WriteAllText(path, "old");
        Icacls(inner, "/deny", $"{Me}:(WD,AD)");
        try
        {
            Editor editor = Open(path, Whole);
            editor.TypeText("x");
            Assert.Equal((SaveError.AccessDenied, 5), Error(Save(editor, path)));
            Assert.True(editor.IsModified);
            File.WriteAllText(path, "written in place");
        }
        finally
        {
            Icacls(inner, "/remove:d", Me);
        }

        Assert.Equal("written in place", File.ReadAllText(path));
        Assert.Equal([path], Directory.GetFiles(inner));
    }

    /// <summary>A failure at each stage, by the stage's name: the original stays as it was and no new file is left.</summary>
    [Theory]
    [InlineData("Create")]
    [InlineData("Size")]
    [InlineData("Write")]
    [InlineData("Flush")]
    [InlineData("Replace")]
    public void R031_ASaveThatFailsAtAnyPoint_LeavesTheOriginalAsItWas(string name)
    {
        string path = Write("kept.txt", "the old text");
        DateTime created = new(2001, 2, 3, 4, 5, 6, DateTimeKind.Utc);
        File.SetCreationTimeUtc(path, created);
        File.SetAttributes(path, FileAttributes.Hidden);
        DateTime written = File.GetLastWriteTimeUtc(path);
        SaveStage failing = Enum.Parse<SaveStage>(name);
        SaveOptions options = HeldSave with
        {
            Before = stage =>
            {
                if (stage == failing)
                {
                    throw new IOException("There is not enough space on the disk.", unchecked((int)0x80070070));
                }
            },
        };
        foreach (FileOpenOptions open in new[] { Whole, Held })
        {
            Editor editor = Open(path, open);
            editor.TypeText("x");
            Assert.Equal((SaveError.DiskFull, 112), Error(Save(editor, path, options)));
            Assert.True(editor.IsModified);
            Assert.Equal("xthe old text", Docs.Text(editor.Document));
            if (open == Held)
            {
                Assert.Throws<IOException>(() => File.Delete(path));
            }

            editor.Document.Dispose();
            Assert.Equal("the old text", File.ReadAllText(path));
            Assert.Equal((created, written, FileAttributes.Hidden), (File.GetCreationTimeUtc(path), File.GetLastWriteTimeUtc(path), File.GetAttributes(path)));
            Assert.Equal(["kept.txt"], Names());
        }
    }

    /// <summary>A text of 5 bytes in UTF-8, saved in encodings that make it 5, 8 and 12 bytes with their marks.</summary>
    [Theory]
    [InlineData(TextEncodingKind.Utf8, 5)]
    [InlineData(TextEncodingKind.Utf8Bom, 8)]
    [InlineData(TextEncodingKind.Utf16LE, 12)]
    public void R052_ASavePastTheLimit_WritesNothing(TextEncodingKind encoding, long size)
    {
        string path = Write("kept.txt", "old");
        Editor editor = new(Docs.FromUtf8("1234"));
        editor.TypeText("x");
        List<SaveStage> stages = [];
        SaveOptions options = Defaults with { MaxFileBytes = size - 1, Before = stages.Add };
        Assert.Equal((SaveError.TooLarge, 0), Error(Save(editor, path, options, encoding)));
        Assert.Empty(stages);
        Assert.True(editor.IsModified);
        Assert.Equal((TextEncodingKind.Utf8, "x1234"), (editor.Document.Encoding, Docs.Text(editor.Document)));
        Assert.Equal("old", File.ReadAllText(path));
        Assert.Equal(["kept.txt"], Names());

        Assert.Equal(SaveError.None, Save(editor, path, Defaults with { MaxFileBytes = size }, encoding).Error);
        Assert.Equal(size, new FileInfo(path).Length);
    }

    [Fact]
    public void R031_ADiskWithoutRoom_IsFoundBeforeAByteIsWritten()
    {
        // One piece of 1 MiB, repeated until the text is 1 GiB larger than the free space; never read.
        long free = new DriveInfo(Path.GetPathRoot(folder)!).AvailableFreeSpace;
        TextDocument megabyte = Docs.FromBytes(new byte[1 << 20], TextEncodingKind.Utf8);
        Piece piece = new(PieceSource.File, 0, 1 << 20);
        PieceTree tree = PieceTree.FromPieces(megabyte.Tree.Sources, [.. Enumerable.Repeat(piece, (int)(free >> 20) + 1024)]);
        bool wrote = false;
        SaveOptions options = Defaults with { MaxFileBytes = long.MaxValue, Before = stage => wrote |= stage == SaveStage.Write };
        string path = Write("kept.txt", "old");
        Assert.Equal((SaveError.DiskFull, 112), Error(Save(new SaveRequest(megabyte.WithTree(tree), path, TextEncodingKind.Utf8), options)));
        Assert.False(wrote);
        Assert.Equal("old", File.ReadAllText(path));
        Assert.Equal(["kept.txt"], Names());
    }

    [Fact]
    public void WhenWindowsLosesTheOriginalHalfway_TheNewFileTakesItsName()
    {
        string path = Write("lost.txt", "old");
        bool failed = false;
        SaveOptions options = Defaults with
        {
            Before = stage =>
            {
                if (stage == SaveStage.Replace && !failed)
                {
                    // ReplaceFile's error 1176: the original is gone, the new file keeps its own name.
                    failed = true;
                    File.Delete(path);
                    throw new IOException("Unable to move the replacement file.", unchecked((int)0x80070498));
                }
            },
        };
        Assert.Equal(SaveError.None, Save(new SaveRequest(Untitled("new"), path, TextEncodingKind.Utf8), options).Error);
        Assert.Equal("new", File.ReadAllText(path));
        Assert.Equal(["lost.txt"], Names());
    }

    /// <summary>Half a text is no copy worth keeping, even with the original gone.</summary>
    [Fact]
    public void WhenTheOriginalGoesWhileTheTextIsWritten_AHalfWrittenFileIsDeleted()
    {
        string path = Write("gone.txt", "old");
        SaveOptions options = Defaults with
        {
            Before = stage =>
            {
                if (stage == SaveStage.Write)
                {
                    File.Delete(path);
                    throw new IOException("There is not enough space on the disk.", unchecked((int)0x80070070));
                }
            },
        };
        Assert.Equal((SaveError.DiskFull, 112), Error(Save(new SaveRequest(Untitled("new"), path, TextEncodingKind.Utf8), options)));
        Assert.Empty(Names());
    }

    [Fact]
    public void AFileWithTheLongestName_IsSaved()
    {
        string name = new string('n', 251) + ".txt";
        Assert.Equal(SaveError.None, Save(new SaveRequest(Untitled("a"), At(name), TextEncodingKind.Utf8)).Error);
        Assert.Equal([name], Names());
    }

    [Fact]
    public void R032_AfterASave_TypingGoesOnInTheSameEdit_AndUndoRemovesItAll()
    {
        string path = Write("run.txt", "");
        Editor editor = Open(path, Whole);
        editor.TypeText("a");
        editor.TypeText("b");
        Save(editor, path);
        Assert.False(editor.IsModified);
        editor.TypeText("c");
        editor.TypeText("d");
        Assert.True(editor.IsModified);
        editor.Undo();
        Assert.Equal(0, editor.Document.Length);
    }

    [Fact]
    public void AFileReadWhole_IsReadFromMemoryAfterTheSave_AndItsFileIsFree()
    {
        string path = Write("whole.txt", "alpha beta");
        Editor editor = Open(path, Whole);
        editor.MoveTo(5, extend: false);
        editor.TypeText("x");
        PieceTree tree = editor.Document.Tree;
        SaveResult result = Save(editor, path);
        Assert.Same(tree, editor.Document.Tree);
        Assert.Equal((6, 6), (editor.Anchor, editor.Caret));
        Assert.Equal(new FileIdentity(11, File.GetLastWriteTimeUtc(path)), result.Document!.Identity);
        File.Delete(path);
    }

    [Fact]
    public void AHeldFileSavedOverItself_IsReadFromTheNewFile_AndHeldUntilDispose()
    {
        string path = Write("big.txt", "alpha beta\r\ngamma");
        Editor editor = Open(path, Held);
        editor.MoveTo(6, extend: false);
        editor.MoveTo(10, extend: true);
        editor.TypeText("\u00E9\u4E2D");
        editor.MoveLeft(extend: true);
        Assert.Equal(SaveError.None, Save(editor, path, HeldSave).Error);
        Assert.Equal("alpha \u00E9\u4E2D\r\ngamma", File.ReadAllText(path));
        Assert.Equal("alpha \u00E9\u4E2D\r\ngamma", Docs.Text(editor.Document));
        Assert.Equal((1, 18), (editor.Document.Tree.PieceCount, editor.Document.Length));
        Assert.Equal((11, 8), (editor.Anchor, editor.Caret));
        Assert.Throws<IOException>(() => File.Delete(path));
        editor.Document.Dispose();
        File.Delete(path);
        Assert.Empty(Names());
    }

    /// <summary>
    /// Two invalid halves that an edit brings together are one character of the saved file, with the
    /// caret and the edit's place inside it: no place there is, so the text goes on over its old bytes.
    /// </summary>
    [Theory]
    [InlineData(TextEncodingKind.Utf8, "63616620C362A92069732E", 5, "63616620C3A92069732E")]
    [InlineData(TextEncodingKind.Utf16LE, "FFFE610062003DD8780000DE63006400", 6, "FFFE610062003DD800DE63006400")]
    public void R032_HalvesOfACharacterBroughtTogether_LeaveTheTextWhole_AfterASave(
        TextEncodingKind encoding, string hex, long between, string saved)
    {
        string path = Write("halves.txt", Convert.FromHexString(hex));
        Editor editor = new(FileOpener.Open(path, encoding, Held).Document!);
        string text = Docs.Text(editor.Document);
        editor.MoveTo(between, extend: false);
        editor.DeleteForward();
        Assert.Equal(SaveError.None, Save(editor, path, HeldSave).Error);
        Assert.Equal(saved, Convert.ToHexString(File.ReadAllBytes(path)));
        Assert.Equal(editor.Caret, new DocumentReader(editor.Document).CharacterStart(editor.Caret));
        editor.Undo();
        FakeClipboard clipboard = new();
        editor.SelectAll();
        Assert.Equal(EditResult.Done, editor.Copy(clipboard));
        Assert.Equal((text, text), (Docs.Text(editor.Document), clipboard.Held));
        Assert.Equal(SaveError.None, Save(editor, path, HeldSave).Error);
        Assert.Equal(hex, Convert.ToHexString(File.ReadAllBytes(path)));
        editor.Document.Dispose();
        File.Delete(path);
    }

    /// <summary>
    /// Under another name the old bytes are a file others may change: the text is read from the new
    /// one, and Undo puts the whole character back in its two halves. In another encoding the halves
    /// of a surrogate pair are joined by the save itself.
    /// </summary>
    [Theory]
    [InlineData(TextEncodingKind.Utf8, TextEncodingKind.Utf8, "63616620C362A92069732E", 5, true)]
    [InlineData(TextEncodingKind.Utf8, TextEncodingKind.Utf8, "63616620F09F6298802069732E", 6, true)]
    [InlineData(TextEncodingKind.Utf16LE, TextEncodingKind.Utf16LE, "FFFE610062003DD8780000DE63006400", 6, true)]
    [InlineData(TextEncodingKind.Utf16LE, TextEncodingKind.Utf16BE, "FFFE610062003DD8780000DE63006400", 6, true)]
    [InlineData(TextEncodingKind.Utf16LE, TextEncodingKind.Utf8, "FFFE610062003DD8780000DE63006400", 6, true)]
    [InlineData(TextEncodingKind.Utf16LE, TextEncodingKind.Utf16BE, "FFFE610062003DD8780000DE63006400", 6, false)]
    [InlineData(TextEncodingKind.Utf16LE, TextEncodingKind.Utf8, "FFFE610062003DD8780000DE63006400", 6, false)]
    public void R032_HalvesOfACharacterBroughtTogether_ComeApartAtAnUndo_AfterASaveAs(
        TextEncodingKind from, TextEncodingKind to, string hex, long between, bool underAnotherName)
    {
        string path = Write("halves.txt", Convert.FromHexString(hex));
        string other = underAnotherName ? At("other.txt") : path;
        Editor editor = new(FileOpener.Open(path, from, Held).Document!);
        string text = Docs.Text(editor.Document);
        editor.MoveTo(between, extend: false);
        editor.DeleteForward();
        Assert.Equal(SaveError.None, Save(editor, other, HeldSave with { ReadWholeLimit = 4 }, to).Error);
        string saved = Docs.Text(editor.Document);
        Assert.Equal(editor.Caret, new DocumentReader(editor.Document).CharacterStart(editor.Caret));
        if (underAnotherName)
        {
            // The window shows the new file: that one is held, and the old one let go (R-059).
            Assert.Equal(1, editor.Document.Tree.PieceCount);
            Assert.Throws<IOException>(() => File.Delete(other));
            File.Delete(path);
        }

        editor.Undo();
        FakeClipboard clipboard = new();
        Assert.Equal(text, Docs.Text(editor.Document));
        editor.SelectAll();
        Assert.Equal(EditResult.Done, editor.Copy(clipboard));
        Assert.Equal(text, clipboard.Held);
        editor.Undo();
        Assert.Equal(saved, Docs.Text(editor.Document));
        editor.Document.Dispose();
        File.Delete(other);
    }

    /// <summary>A replace that fails can have written the original's streams to the new file already.</summary>
    [Fact]
    public void R059_AFileMovedInPlaceAfterAFailedReplace_IsHeldAfterTheSave()
    {
        string path = Write("download.txt", "alpha beta\r\ngamma");
        Editor editor = Open(path, Held);
        editor.TypeText("x");
        int tries = 0;
        SaveOptions options = HeldSave with
        {
            Before = stage =>
            {
                if (stage == SaveStage.Replace && ++tries == 1)
                {
                    Thread.Sleep(50);
                    File.WriteAllText(Directory.GetFiles(folder, "*.tmp").Single() + ":Zone.Identifier", "ZoneId=3");
                    throw new IOException("Unable to remove the file to be replaced.", unchecked((int)0x80070497));
                }
                else if (stage == SaveStage.Replace)
                {
                    File.Delete(path);
                }
            },
        };
        Assert.Equal(SaveError.None, Save(editor, path, options).Error);
        Assert.Equal((2, 1), (tries, editor.Document.Tree.PieceCount));
        Assert.Throws<IOException>(() => File.Delete(path));
        editor.Document.Dispose();
        File.Delete(path);
    }

    /// <summary>ReplaceFile copies the original's named streams, as a download's Zone.Identifier, to the new file: that is no other program's write.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void R059_AFileWithANamedStream_IsTheOneWrittenAfterTheSave(bool held)
    {
        string path = Write("download.txt", "alpha beta\r\ngamma");
        File.WriteAllText(path + ":Zone.Identifier", "[ZoneTransfer]\r\nZoneId=3");
        Editor editor = Open(path, held ? Held : Whole);
        editor.TypeText("x");
        SaveOptions options = (held ? HeldSave : Defaults) with
        {
            Before = stage =>
            {
                if (stage == SaveStage.Replace)
                {
                    // Longer than a tick of Windows' clock, so that the two writes have two times.
                    Thread.Sleep(50);
                }
            },
        };
        SaveResult result = Save(editor, path, options);
        Assert.Equal(new FileIdentity(18, File.GetLastWriteTimeUtc(path)), result.Document!.Identity);
        Assert.Equal("[ZoneTransfer]\r\nZoneId=3", File.ReadAllText(path + ":Zone.Identifier"));
        Assert.Equal("xalpha beta\r\ngamma", Docs.Text(editor.Document));
        if (held)
        {
            Assert.Equal(1, editor.Document.Tree.PieceCount);
            Assert.Throws<IOException>(() => File.Delete(path));
        }

        editor.Document.Dispose();
        File.Delete(path);
    }

    [Fact]
    public void R032_AHeldFilesSave_KeepsTheEditToUndo_AndTypingGoesOnInIt()
    {
        string path = Write("big.txt", "alpha beta\r\ngamma");
        Editor editor = Open(path, Held);
        editor.MoveTo(6, extend: false);
        editor.MoveTo(10, extend: true);
        editor.TypeText("x\u00E9");
        Save(editor, path, HeldSave);
        editor.TypeText("y");
        Assert.Equal("alpha x\u00E9y\r\ngamma", Docs.Text(editor.Document));
        editor.Undo();
        Assert.Equal("alpha beta\r\ngamma", Docs.Text(editor.Document));
        Assert.Equal((6, 10), (editor.Anchor, editor.Caret));
        editor.Undo();
        Assert.Equal("alpha x\u00E9y\r\ngamma", Docs.Text(editor.Document));
        Assert.Equal(SaveError.None, Save(editor, path, HeldSave).Error);
        Assert.Equal("alpha x\u00E9y\r\ngamma", File.ReadAllText(path));
        editor.Document.Dispose();
    }

    [Fact]
    public void AHeldFilesSave_DropsAnEditTooLargeToKeep()
    {
        string path = Write("big.txt", "alpha beta\r\ngamma");
        Editor editor = Open(path, Held);
        editor.MoveTo(5, extend: true);
        editor.DeleteForward();
        Save(editor, path, HeldSave with { MaxUndoCopy = 4 });
        Assert.False(editor.CanUndo);
        Assert.Equal(" beta\r\ngamma", Docs.Text(editor.Document));
        editor.Document.Dispose();
    }

    [Fact]
    public void AHeldFileSavedInAnotherEncodingUnderAnotherName_LetsTheOldOneGo()
    {
        string path = Write("big.txt", "a\u00E9\u4E2D\U0001F600 beta");
        Editor editor = Open(path, Held);
        editor.MoveToEnd(extend: false);
        editor.TypeText("!");
        editor.MoveTo(3, extend: false);
        editor.MoveTo(10, extend: true);
        Assert.Equal(SaveError.None, Save(editor, At("new.txt"), HeldSave, TextEncodingKind.Utf16BE).Error);
        Assert.Equal((TextEncodingKind.Utf16BE, At("new.txt")), (editor.Document.Encoding, editor.Document.Path));
        Assert.Equal("a\u00E9\u4E2D\U0001F600 beta!", Docs.Text(editor.Document));
        Assert.Equal((4, 10), (editor.Anchor, editor.Caret));
        File.Delete(path);
        Assert.Throws<IOException>(() => File.Delete(At("new.txt")));
        editor.Undo();
        Assert.Equal("a\u00E9\u4E2D\U0001F600 beta", Docs.Text(editor.Document));
        editor.Document.Dispose();
    }

    [Theory]
    [InlineData(TextEncodingKind.Utf16BE, 6)]
    [InlineData(TextEncodingKind.Utf8Bom, 5)]
    public void ACaretAfterALoneHighSurrogate_StaysAfterItInAnotherEncoding(TextEncodingKind encoding, long caret)
    {
        string path = Write("big.txt", "alpha beta");
        Editor editor = Open(path, Held);
        editor.TypeText("xy\uD83D");
        Assert.Equal(SaveError.None, Save(editor, path, HeldSave, encoding).Error);
        Assert.Equal(caret, editor.Caret);
        editor.Undo();
        Assert.Equal("alpha beta", Docs.Text(editor.Document));
        editor.Document.Dispose();
    }

    /// <summary>Another program may write to a held file (R-059), so also cut it short: the edit fails, and nothing of it is kept.</summary>
    [Fact]
    public void AnEditThatCannotReadTheText_ChangesNothing()
    {
        string path = Write("log.txt", new string('a', 3_000_000));
        Editor editor = Open(path, Held);
        editor.MoveTo(1_000_000, extend: false);
        editor.MoveTo(1_500_000, extend: true);
        TextDocument before = editor.Document;
        using (FileStream other = new(path, FileMode.Open, FileAccess.Write, FileShare.ReadWrite))
        {
            other.SetLength(100_000);
        }

        bool raised = false;
        editor.Changed += (_, _) => raised = true;
        Assert.Throws<EndOfStreamException>(() => editor.DeleteForward());
        Assert.Same(before, editor.Document);
        Assert.Equal((1_000_000, 1_500_000), (editor.Anchor, editor.Caret));
        Assert.Equal((false, false, false), (editor.IsModified, editor.CanUndo, raised));
        editor.Document.Dispose();
    }

    /// <summary>The editor keeps the text it had, so nobody else lets the saved file go.</summary>
    [Fact]
    public void ASavedFileCutShortBeforeTheEditorTakesItOn_IsLetGo()
    {
        string path = Write("log.txt", new string('a', 3_000_000));
        Editor editor = Open(path, Held);
        editor.TypeText("x");
        editor.MoveTo(1_500_000, extend: false);
        TextDocument before = editor.Document;
        SaveRequest request = editor.PrepareSave(path, TextEncodingKind.Utf8);
        SaveResult result = Save(request, HeldSave);
        using (FileStream other = new(path, FileMode.Open, FileAccess.Write, FileShare.ReadWrite))
        {
            other.SetLength(100_000);
        }

        Assert.Throws<EndOfStreamException>(() => editor.CompleteSave(request, result));
        Assert.Same(before, editor.Document);
        Assert.True(editor.IsModified);
        File.Delete(path);
        editor.Document.Dispose();
    }

    /// <summary>What listens to the editor can fail after the editor took the saved text on: it keeps that one, and lets the old one go.</summary>
    [Fact]
    public void WhenAListenerFailsAfterASave_TheEditorHasTheSavedText_AndSavesAgain()
    {
        string path = Write("big.txt", "alpha beta");
        string other = At("other.txt");
        Editor editor = Open(path, Held);
        editor.TypeText("x");
        EventHandler<EditorChangedEventArgs> failing = (_, _) => throw new InvalidOperationException("a listener");
        editor.Changed += failing;
        Assert.Throws<InvalidOperationException>(() => Save(editor, other, HeldSave));
        editor.Changed -= failing;
        Assert.Equal((other, false), (editor.Document.Path, editor.IsModified));
        Assert.Equal("xalpha beta", Docs.Text(editor.Document));
        File.Delete(path);
        editor.TypeText("y");
        Assert.Equal(SaveError.None, Save(editor, other, HeldSave).Error);
        Assert.Equal("xyalpha beta", File.ReadAllText(other));
        editor.Document.Dispose();
    }

    /// <summary>What listens can also edit at once: the saved file is the one read from then on.</summary>
    [Fact]
    public void WhenAListenerEditsAfterASave_TheTextGoesOnOverTheSavedFile()
    {
        string path = Write("big.txt", "alpha beta");
        string other = At("other.txt");
        Editor editor = Open(path, Held);
        editor.TypeText("x");
        bool typed = false;
        editor.Changed += (_, e) =>
        {
            if (e.Changes.HasFlag(EditorChanges.Modified) && !editor.IsModified && !typed)
            {
                typed = true;
                editor.TypeText("y");
            }
        };
        Assert.Equal(SaveError.None, Save(editor, other, HeldSave).Error);
        Assert.Equal("xyalpha beta", Docs.Text(editor.Document));
        File.Delete(path);
        Assert.Throws<IOException>(() => File.Delete(other));
        Assert.Equal(SaveError.None, Save(editor, other, HeldSave).Error);
        Assert.Equal("xyalpha beta", File.ReadAllText(other));
        editor.Document.Dispose();
    }

    [Fact]
    public void WhenAListenerLoadsAnotherTextAfterASave_BothFilesAreLetGo()
    {
        string path = Write("big.txt", "alpha beta");
        string other = At("other.txt");
        Editor editor = Open(path, Held);
        editor.TypeText("x");
        bool loaded = false;
        editor.Changed += (_, _) =>
        {
            if (!loaded)
            {
                loaded = true;
                editor.Load(Untitled("another"));
            }
        };
        Assert.Equal(SaveError.None, Save(editor, other, HeldSave).Error);
        Assert.Equal("another", Docs.Text(editor.Document));
        File.Delete(path);
        File.Delete(other);
    }

    [Fact]
    public void ASaveTakenOnTwice_LeavesTheTextReadable()
    {
        string path = Write("big.txt", "alpha beta");
        Editor editor = Open(path, Held);
        editor.TypeText("x");
        SaveRequest request = editor.PrepareSave(path, TextEncodingKind.Utf8);
        SaveResult result = Save(request, HeldSave);
        editor.CompleteSave(request, result);
        Assert.Throws<InvalidOperationException>(() => editor.CompleteSave(request, result));
        editor.Document.File!.Held!.ForgetBlocks();
        Assert.Equal("xalpha beta", Docs.Text(editor.Document));
        editor.Document.Dispose();
    }

    [Fact]
    public void AnEditDuringTheSaveOfAHeldFile_LetsTheSavedFileGo()
    {
        string path = Write("big.txt", "alpha beta");
        Editor editor = Open(path, Held);
        editor.TypeText("x");
        SaveRequest request = editor.PrepareSave(path, TextEncodingKind.Utf8);
        SaveResult result = Save(request, HeldSave);
        editor.TypeText("y");
        Assert.Throws<InvalidOperationException>(() => editor.CompleteSave(request, result));
        Assert.Equal(SaveError.None, Save(editor, path, HeldSave).Error);
        Assert.Equal("xyalpha beta", File.ReadAllText(path));
        editor.Document.Dispose();
    }

    [Fact]
    public void AHeldFileSavedSmall_IsReadWholeAndReleased()
    {
        string path = Write("big.txt", "alpha beta\r\ngamma");
        Editor editor = Open(path, Held);
        editor.MoveTo(12, extend: true);
        editor.DeleteForward();
        Save(editor, path, HeldSave);
        File.Delete(path);
        Assert.Equal("gamma", Docs.Text(editor.Document));
    }

    [Fact]
    public void AWholeTextSavedLarge_IsHeldAfterwards()
    {
        string path = At("new.txt");
        Editor editor = new(Untitled("0123456789"));
        Save(editor, path, HeldSave);
        Assert.Throws<IOException>(() => File.Delete(path));
        Assert.Equal("0123456789", Docs.Text(editor.Document));
        editor.Document.Dispose();
    }

    [Fact]
    public void R029_ASave_DoesNotChangeTheTextsLineEnd()
    {
        string path = Write("big.txt", "a\nbbbbbbbb\r\nc");
        Editor editor = Open(path, Held);
        editor.MoveTo(2, extend: true);
        editor.DeleteForward();
        Save(editor, path, HeldSave);
        Assert.Equal(LineEnding.Lf, editor.Document.LineEnding);
        editor.InsertLineBreak();
        Assert.Equal("\nbbbbbbbb\r\nc", Docs.Text(editor.Document));
        editor.Document.Dispose();
    }

    [Fact]
    public void WhenTheSavedFileCannotBeOpenedAgain_TheTextGoesOnFromTheOldBytes_AndSavesAgain()
    {
        string path = Write("big.txt", "alpha beta\r\ngamma");
        Editor editor = Open(path, Held);
        editor.TypeText("x");
        SaveOptions options = HeldSave with
        {
            Before = stage =>
            {
                if (stage == SaveStage.Reopen)
                {
                    throw new IOException("busy", unchecked((int)0x80070020));
                }
            },
        };
        Assert.Equal(SaveError.None, Save(editor, path, options).Error);
        Assert.False(editor.IsModified);
        Assert.Equal("xalpha beta\r\ngamma", File.ReadAllText(path));
        Assert.Equal("xalpha beta\r\ngamma", Docs.Text(editor.Document));
        editor.TypeText("y");
        Assert.Equal(SaveError.None, Save(editor, path, HeldSave).Error);
        Assert.Equal("xyalpha beta\r\ngamma", File.ReadAllText(path));
        Assert.Equal("xyalpha beta\r\ngamma", Docs.Text(editor.Document));
        editor.Document.Dispose();
        File.Delete(path);
    }

    /// <summary>After a save whose file was not opened again, the path names another file than the one the text reads.</summary>
    [Theory]
    [InlineData("Replace")]
    [InlineData("Reopen")]
    public void WhenTwoSavesInARowGoWrong_TheTextStillReadsItsOwnBytes(string second)
    {
        string path = Write("big.txt", "alpha beta\r\ngamma");
        Editor editor = Open(path, Held);
        editor.TypeText("x");
        Assert.Equal(SaveError.None, Save(editor, path, FailingAt(SaveStage.Reopen, () => new IOException("busy", unchecked((int)0x80070020)))).Error);
        editor.TypeText("y");
        SaveStage failing = Enum.Parse<SaveStage>(second);
        Save(editor, path, FailingAt(failing, () => new IOException("full", unchecked((int)0x80070070))));

        // A block the source keeps would hide other bytes under the path: read past what it keeps.
        Assert.Equal("xyalpha beta\r\ngamma", Docs.Text(editor.Document));
        Assert.Equal("alpha beta\r\ngamma"u8.ToArray(), ReadPastTheCache(editor.Document.File!.Held!));
        editor.TypeText("z");
        Assert.Equal(SaveError.None, Save(editor, path, HeldSave).Error);
        Assert.Equal("xyzalpha beta\r\ngamma", File.ReadAllText(path));
        editor.Document.Dispose();
    }

    /// <summary>The bytes a held file gives now: through its handle, not from the blocks it keeps.</summary>
    private static byte[] ReadPastTheCache(FileByteSource source)
    {
        source.ForgetBlocks();
        byte[] bytes = new byte[source.Length];
        source.Read(0, bytes);
        return bytes;
    }

    /// <summary>A save of held files that fails at one stage.</summary>
    private static SaveOptions FailingAt(SaveStage failing, Func<Exception> error) => HeldSave with
    {
        Before = stage =>
        {
            if (stage == failing)
            {
                throw error();
            }
        },
    };

    /// <summary>The file is saved by then: the text goes on over its old bytes, and nothing holds the new file.</summary>
    [Theory]
    [InlineData("Reopen")]
    [InlineData("CopyUndo")]
    public void WhenMemoryRunsOutAfterTheReplace_TheTextIsSavedAllTheSame(string name)
    {
        string path = Write("big.txt", "alpha beta\r\ngamma");
        Editor editor = Open(path, Held);
        editor.DeleteWordForward();
        SaveResult result = Save(editor, path, FailingAt(Enum.Parse<SaveStage>(name), () => new InsufficientMemoryException()));
        Assert.Equal(SaveError.None, result.Error);
        Assert.False(editor.IsModified);
        Assert.Equal("beta\r\ngamma", File.ReadAllText(path));
        Assert.Equal("beta\r\ngamma", Docs.Text(editor.Document));
        File.Delete(path);
        editor.Undo();
        Assert.Equal("alpha beta\r\ngamma", Docs.Text(editor.Document));
        editor.Document.Dispose();
    }

    [Fact]
    public void R059_AnotherTextInTheWindow_LetsTheHeldFileGo()
    {
        string path = Write("big.txt", "alpha beta\r\ngamma");
        Editor editor = Open(path, Held);
        editor.Load(TextDocument.CreateEmpty(1252));
        File.Delete(path);
        Assert.Empty(Names());
    }

    [Fact]
    public void R059_WhenAListenerFailsAtAnotherText_TheHeldFileIsLetGo()
    {
        string path = Write("big.txt", "alpha beta\r\ngamma");
        Editor editor = Open(path, Held);
        editor.Changed += (_, _) => throw new InvalidOperationException("The listener failed.");
        TextDocument other = TextDocument.CreateEmpty(1252);
        Assert.Throws<InvalidOperationException>(() => editor.Load(other));
        Assert.Same(other, editor.Document);
        File.Delete(path);
        Assert.Empty(Names());
    }

    [Fact]
    public void AnEditDuringASave_IsRefusedAtItsEnd()
    {
        Editor editor = new(Untitled("a"));
        SaveRequest request = editor.PrepareSave(At("a.txt"), TextEncodingKind.Utf8);
        SaveResult result = Save(request);
        editor.TypeText("b");
        Assert.Throws<InvalidOperationException>(() => editor.CompleteSave(request, result));
    }

    /// <summary>Random edits of a held file, saved over itself now and then, against a string.</summary>
    [Theory]
    [InlineData(TextEncodingKind.Utf8)]
    [InlineData(TextEncodingKind.Utf16LE)]
    public void RandomEditsAndSavesOfAHeldFile_MatchANaiveString(TextEncodingKind encoding)
    {
        string path = At("random.txt");
        Random random = new(5);
        string naive = string.Concat(Enumerable.Repeat("ab\u00E9\u4E2D \U0001F600\n", 200));
        Save(new SaveRequest(Untitled(naive), path, encoding));
        Editor editor = new(FileOpener.Open(path, encoding, Held).Document!);
        for (int t = 0; t < 400; t++)
        {
            int at = random.Next(naive.Length);
            at -= char.IsLowSurrogate(naive[at]) ? 1 : 0;
            Assert.Equal(1, editor.Document.Tree.FindUtf16(at, out long position));
            editor.MoveTo(position, extend: false);
            if (random.Next(2) == 0)
            {
                string text = random.Next(2) == 0 ? "z" : "\U0001F601\u0219";
                editor.TypeText(text);
                naive = naive.Insert(at, text);
            }
            else
            {
                editor.DeleteForward();
                naive = naive.Remove(at, char.IsHighSurrogate(naive[at]) ? 2 : 1);
            }

            if (t % 20 == 0)
            {
                Assert.Equal(SaveError.None, Save(editor, path, HeldSave).Error);
                Assert.True(naive == File.ReadAllText(path, encoding == TextEncodingKind.Utf8 ? Encoding.UTF8 : Encoding.Unicode), $"step {t}: the files differ");
                editor.Undo();
                editor.Undo();
            }

            Assert.True(naive == Docs.Text(editor.Document), $"step {t}: the texts differ");
        }

        editor.Document.Dispose();
    }

    private static (SaveError Error, int Win32) Error(SaveResult result)
    {
        Assert.Null(result.Document);
        return (result.Error, result.Win32Error);
    }

    /// <summary>Runs icacls on a path and gives what it prints, the path itself left out.</summary>
    private static string Icacls(string path, params string[] arguments)
    {
        using Process icacls = Process.Start(new ProcessStartInfo("icacls", [path, .. arguments])
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            CreateNoWindow = true,
        })!;
        string output = icacls.StandardOutput.ReadToEnd();
        icacls.WaitForExit();
        Assert.Equal(0, icacls.ExitCode);
        return output.Replace(path, string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>kernel32's CreateHardLink: another name for a file.</summary>
    /// <param name="link">The new name.</param>
    /// <param name="existing">The file.</param>
    /// <param name="security">0.</param>
    /// <returns>Whether it was made.</returns>
    [LibraryImport("kernel32.dll", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CreateHardLinkW(string link, string existing, nint security);
}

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
using System.Security.Principal;

namespace NotepadDark10.Core.Editing;

/// <summary>
/// The permissions of a file across its replacement by a new one (R-031): the new file has them
/// while it is written, and the file has them afterwards, each entry as it was, inherited ones too.
/// ReplaceFile alone takes what a file inherits anew from its folder, which is not what a file
/// moved there from another folder had, nor one another user made.
/// <c>docs/design/editing.md</c> gives the order of a save.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed class FilePermissions
{
    /// <summary>Windows' raw write.</summary>
    private readonly IFilePermissions windows;

    /// <summary>The file replaced.</summary>
    private readonly string original;

    /// <summary>The new file.</summary>
    private readonly string made;

    /// <summary>Its permissions, last read.</summary>
    private RawSecurityDescriptor had;

    /// <summary>Whether it inherits others than its folder hands down now, which ReplaceFile would let in.</summary>
    private readonly bool inheritsOthers;

    /// <summary>Takes what <see cref="Give"/> found.</summary>
    /// <param name="windows">Windows' raw write.</param>
    /// <param name="original">The file replaced.</param>
    /// <param name="made">The new file.</param>
    /// <param name="had">The original's permissions.</param>
    /// <param name="inheritsOthers">Whether it inherits others than its folder hands down now.</param>
    /// <param name="mayChange">Whether the user may change the new file's permissions.</param>
    private FilePermissions(IFilePermissions windows, string original, string made, RawSecurityDescriptor had, bool inheritsOthers, bool mayChange)
    {
        this.windows = windows;
        this.original = original;
        this.made = made;
        this.had = had;
        this.inheritsOthers = inheritsOthers;
        MayChange = mayChange;
    }

    /// <summary>
    /// Whether the user may change the new file's permissions, now that it has the original's: those
    /// can forbid it, and so can some network folders. ReplaceFile then has to be told to go on
    /// without, and leaves the new file those it has.
    /// </summary>
    public bool MayChange { get; }

    /// <summary>
    /// Gives a new file, made with the folder's permissions and still empty and held, those of the
    /// file it is to replace, so that nobody reads in it what that file would not show them.
    /// </summary>
    /// <param name="windows">Windows' raw write.</param>
    /// <param name="original">The file to replace.</param>
    /// <param name="made">The new file.</param>
    /// <returns>What <see cref="Keep"/> goes by; null when the original's permissions cannot be read, as on a disk that keeps none.</returns>
    /// <exception cref="UnauthorizedAccessException">The user may not change the new file's permissions, and the folder's let in users the original's do not.</exception>
    public static FilePermissions? Give(IFilePermissions windows, string original, string made)
    {
        RawSecurityDescriptor? folders = Read(made);
        if (Read(original) is not { } had)
        {
            return null;
        }

        bool given = Write(windows, made, had);
        if (!given && (folders is null || LetsInMore(folders, had)))
        {
            throw new UnauthorizedAccessException("The new file would let in users the original does not.");
        }

        bool inheritsOthers = !IsClosed(had) && (folders is null || !Inherited(had).SetEquals(Inherited(folders)));
        using FileStream? again = given ? Open(made) : null;
        return new FilePermissions(windows, original, made, had, inheritsOthers, mayChange: again is not null);
    }

    /// <summary>Puts the new file in the original's place, and gives what is then there the permissions the original had.</summary>
    /// <param name="put">Puts it there, or throws.</param>
    /// <exception cref="UnauthorizedAccessException">The original's have become stricter than the new file's, which the user may not change.</exception>
    public void Keep(Action put)
    {
        // They may have changed while the text was written.
        RawSecurityDescriptor? current = Read(original);
        had = current ?? had;
        if (current is not null && !MayChange && (Read(made) is not { } has || LetsInMore(has, had)))
        {
            throw new UnauthorizedAccessException("The new file would let in users the original no longer does.");
        }

        // Closed to the folder while it is replaced, or the new text would show for a moment to
        // whom the folder lets in. The old file is opened again through its handle whatever comes:
        // the replace can fail, and the file can go on under another name, a hard link.
        using FileStream? old = inheritsOthers ? Open(original) : null;
        if (old is not null)
        {
            RawSecurityDescriptor closed = new(Bytes(had), 0);
            closed.SetFlags(closed.ControlFlags | ControlFlags.DiscretionaryAclProtected);
            windows.Write(old.SafeFileHandle, Bytes(closed));
        }

        try
        {
            put();
        }
        finally
        {
            if (old is not null)
            {
                windows.Write(old.SafeFileHandle, Bytes(had));
            }
        }

        if (Read(original) is not { } now || IsClosed(now) != IsClosed(had) || !Entries(now).SequenceEqual(Entries(had)))
        {
            Write(windows, original, had);
        }
    }

    /// <summary>Reads a file's permissions and owner, marked so that writing them keeps the note that Windows has passed the folder's on.</summary>
    /// <param name="file">The file.</param>
    /// <returns>The permissions; null when there is no such file, it may not be read, or its disk keeps none, as FAT.</returns>
    private static RawSecurityDescriptor? Read(string file)
    {
        try
        {
            RawSecurityDescriptor read = new(new FileInfo(file).GetAccessControl(AccessControlSections.Access | AccessControlSections.Owner).GetSecurityDescriptorBinaryForm(), 0);
            if (read.ControlFlags.HasFlag(ControlFlags.DiscretionaryAclAutoInherited))
            {
                read.SetFlags(read.ControlFlags | ControlFlags.DiscretionaryAclAutoInheritRequired);
            }

            return read;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException or InvalidOperationException)
        {
            return null;
        }
    }

    /// <summary>Writes a file's permissions.</summary>
    /// <param name="windows">Windows' raw write.</param>
    /// <param name="file">The file.</param>
    /// <param name="permissions">The permissions.</param>
    /// <returns>False when the user may not change them.</returns>
    private static bool Write(IFilePermissions windows, string file, RawSecurityDescriptor permissions)
    {
        using FileStream? opened = Open(file);
        return opened is not null && windows.Write(opened.SafeFileHandle, Bytes(permissions));
    }

    /// <summary>Opens a file to change its permissions, which no other program's hold on it forbids.</summary>
    /// <param name="file">The file.</param>
    /// <returns>The file; null when it is not there or the user may not change them.</returns>
    private static FileStream? Open(string file)
    {
        try
        {
            return new FileInfo(file).Create(
                FileMode.Open, FileSystemRights.ChangePermissions, FileShare.ReadWrite | FileShare.Delete, bufferSize: 1, FileOptions.None, null);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// Whether a new file's permissions let in users that the original's do not, the user who saves
    /// aside: that one wrote the text. Of the groups only Everyone is followed, and a denial counts
    /// only before every grant, as Windows goes by the order: a doubt counts as yes.
    /// </summary>
    /// <param name="made">The new file's, with its owner.</param>
    /// <param name="original">The original's.</param>
    /// <returns>True when they grant somebody more, or leave out a denial.</returns>
    internal static bool LetsInMore(RawSecurityDescriptor made, RawSecurityDescriptor original)
    {
        if (original.DiscretionaryAcl is null)
        {
            // No list lets everybody in.
            return false;
        }

        if (made.DiscretionaryAcl is null)
        {
            return true;
        }

        GenericAce[] gives = [.. made.DiscretionaryAcl.Cast<GenericAce>()];
        GenericAce[] gave = [.. original.DiscretionaryAcl.Cast<GenericAce>()];
        if (gives.Select(TextAlone).SequenceEqual(gave.Select(TextAlone)))
        {
            return false;
        }

        IEnumerable<string> denials = gives.TakeWhile(IsDenial).Select(TextAlone);
        if (gave.Where(IsDenial).Select(TextAlone).Except(denials).Any())
        {
            return true;
        }

        // A server outside the user's domain has an account of its own for them, which owns what
        // they make there. An owner that is a group, as the administrators', is not the user alone.
        using WindowsIdentity me = WindowsIdentity.GetCurrent();
        SecurityIdentifier? maker = made.Owner is { } owner && owner.IsAccountSid() ? owner : null;
        SecurityIdentifier ownerRights = new(WellKnownSidType.WinCreatorOwnerRightsSid, null);
        SecurityIdentifier everyone = new(WellKnownSidType.WorldSid, null);
        HashSet<string> same = [.. gave.Select(TextAlone)];
        CommonAce[] granted = [.. gave.OfType<CommonAce>().Where(e => !IsDenial(e) && !e.IsCallback)];
        return gives.Where(e => !IsDenial(e) && !same.Contains(TextAlone(e))).Any(GrantsMore);

        bool GrantsMore(GenericAce entry)
        {
            if (entry is not CommonAce grant)
            {
                return true;
            }

            SecurityIdentifier who = grant.SecurityIdentifier;
            return who != me.User && who != maker && who != ownerRights
                && (grant.AccessMask & ~granted.Where(g => g.SecurityIdentifier == who || g.SecurityIdentifier == everyone)
                    .Aggregate(0, (mask, g) => mask | g.AccessMask)) != 0;
        }
    }

    /// <summary>Whether an entry denies something.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>False for a grant.</returns>
    private static bool IsDenial(GenericAce entry) => entry is QualifiedAce { AceQualifier: AceQualifier.AccessDenied };

    /// <summary>Whether a file takes nothing from its folder.</summary>
    /// <param name="permissions">Its permissions.</param>
    /// <returns>True when inheritance is off.</returns>
    private static bool IsClosed(RawSecurityDescriptor permissions) => permissions.ControlFlags.HasFlag(ControlFlags.DiscretionaryAclProtected);

    /// <summary>The entries a file inherits.</summary>
    /// <param name="permissions">Its permissions.</param>
    /// <returns>Each as text.</returns>
    private static HashSet<string> Inherited(RawSecurityDescriptor permissions) =>
        [.. permissions.DiscretionaryAcl?.Cast<GenericAce>().Where(e => e.IsInherited).Select(Text) ?? []];

    /// <summary>The entries of permissions, in order.</summary>
    /// <param name="permissions">The permissions.</param>
    /// <returns>Each as text, whether it is inherited included.</returns>
    private static IEnumerable<string> Entries(RawSecurityDescriptor permissions) =>
        permissions.DiscretionaryAcl?.Cast<GenericAce>().Select(Text) ?? [];

    /// <summary>An entry as text to compare, whether it is inherited left aside.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>Its bytes in hexadecimal.</returns>
    private static string TextAlone(GenericAce entry)
    {
        GenericAce own = entry.Copy();
        own.AceFlags &= ~AceFlags.Inherited;
        return Text(own);
    }

    /// <summary>An entry as text to compare.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>Its bytes in hexadecimal.</returns>
    private static string Text(GenericAce entry)
    {
        byte[] bytes = new byte[entry.BinaryLength];
        entry.GetBinaryForm(bytes, 0);
        return Convert.ToHexString(bytes);
    }

    /// <summary>Permissions as Windows takes them.</summary>
    /// <param name="permissions">The permissions.</param>
    /// <returns>A self-relative descriptor.</returns>
    private static byte[] Bytes(RawSecurityDescriptor permissions)
    {
        byte[] bytes = new byte[permissions.BinaryLength];
        permissions.GetBinaryForm(bytes, 0);
        return bytes;
    }
}

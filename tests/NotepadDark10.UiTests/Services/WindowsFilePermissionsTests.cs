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

using System.IO;
using System.Security.AccessControl;
using NotepadDark10.App.Services;
using NotepadDark10.Core.Editing;
using NotepadDark10.Core.Text;
using Xunit;

namespace NotepadDark10.UiTests.Services;

/// <summary>
/// A save with the App's own write of permissions (R-031), on a real file; Core's tests hold the
/// cases. No window: it runs in the gate.
/// </summary>
public sealed class WindowsFilePermissionsTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "NotepadDark10.Tests", Guid.NewGuid().ToString("N"));

    public WindowsFilePermissionsTests() => Directory.CreateDirectory(folder);

    public void Dispose() => Directory.Delete(folder, recursive: true);

    private static string Sddl(string file) => new FileInfo(file).GetAccessControl().GetSecurityDescriptorSddlForm(AccessControlSections.Access);

    [Fact]
    public void R031_ASave_LeavesWhatAFileInheritedElsewhere_AsItWas()
    {
        string path = Path.Combine(folder, "theirs.txt");
        File.WriteAllText(path, "old");
        WindowsFilePermissions permissions = new();

        // An entry the folder does not hand down, marked as inherited.
        RawSecurityDescriptor elsewhere = new(Sddl(path) + "(A;ID;FR;;;BG)");
        byte[] descriptor = new byte[elsewhere.BinaryLength];
        elsewhere.GetBinaryForm(descriptor, 0);
        using (FileStream file = new FileInfo(path).Create(
            FileMode.Open, FileSystemRights.ChangePermissions, FileShare.ReadWrite | FileShare.Delete, 1, FileOptions.None, null))
        {
            Assert.True(permissions.Write(file.SafeFileHandle, descriptor));
        }

        string before = Sddl(path);
        Assert.Contains("(A;ID;FR;;;BG)", before, StringComparison.Ordinal);
        SaveRequest request = new(TextDocument.CreateEmpty(1252).Replace(0, 0, "new"), path, TextEncodingKind.Utf8);
        Assert.Equal(SaveError.None, DocumentSaver.Save(request, new SaveOptions(permissions)).Error);
        Assert.Equal("new", File.ReadAllText(path));
        Assert.Equal(before, Sddl(path));
    }
}

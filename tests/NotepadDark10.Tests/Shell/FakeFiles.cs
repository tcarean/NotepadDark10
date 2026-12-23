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
using NotepadDark10.Core.Editing;
using NotepadDark10.Core.Shell;
using NotepadDark10.Core.Text;
using NotepadDark10.Tests.Editing;

namespace NotepadDark10.Tests.Shell;

/// <summary>
/// The dialogs, the save prompt, the message boxes and the runner of a <see cref="WindowModel"/>
/// under test: each records what it was asked in <see cref="Log"/> and gives the answers the test
/// queued. One asked without an answer fails the test.
/// </summary>
internal sealed class FakeFiles : IFileDialogs, ISavePrompt, IMessageBoxes, IBackgroundRunner
{
    /// <summary>What was asked, in order: <c>prompt Untitled</c>, <c>open</c>, <c>save as ro.txt Utf8</c>, <c>message ...</c>, <c>background</c>.</summary>
    public List<string> Log { get; } = [];

    /// <summary>Every message shown.</summary>
    public List<Message> Messages { get; } = [];

    /// <summary>The save prompt's answers.</summary>
    public Queue<SaveAnswer> PromptAnswers { get; } = new();

    /// <summary>The Open dialog's; null for Cancel.</summary>
    public Queue<OpenChoice?> OpenAnswers { get; } = new();

    /// <summary>The Save As dialog's; null for Cancel.</summary>
    public Queue<SaveAsChoice?> SaveAsAnswers { get; } = new();

    /// <summary>The file each Save As dialog was given to offer the name of, in order.</summary>
    public List<SavedFile?> SaveAsFiles { get; } = [];

    /// <summary>The message boxes'; a box with one button needs none.</summary>
    public Queue<MessageButton> MessageAnswers { get; } = new();

    /// <summary>Done while the runner works, as the window's messages are taken then.</summary>
    public Action? Meanwhile { get; set; }

    /// <summary>Whether the program shuts down while the runner works.</summary>
    public bool ShutsDown { get; set; }

    /// <summary>Done while the Open dialog shows, as the window's messages are taken then too.</summary>
    public Action? WhileOpenShows { get; set; }

    /// <summary>How files are opened.</summary>
    public FileOpenOptions Open { get; set; } = new(1252, new NeverUnicode());

    /// <summary>How files are saved.</summary>
    public SaveOptions Save { get; set; } = new(new WindowsPermissions());

    /// <summary>The services of a model that uses these.</summary>
    public WindowServices Services(IClipboard clipboard, IShell shell, IClock clock) => new(
        clipboard, shell, clock, new CultureInfo("en-GB", useUserOverride: false), this, new FileServices(this, this, this, Open, Save));

    public OpenChoice? ShowOpen()
    {
        Log.Add("open");
        WhileOpenShows?.Invoke();
        return OpenAnswers.Dequeue();
    }

    public SaveAsChoice? ShowSaveAs(SaveAsRequest request)
    {
        Log.Add($"save as {request.Name} {request.Encoding}");
        SaveAsFiles.Add(request.File);
        return SaveAsAnswers.Dequeue();
    }

    public SaveAnswer Ask(string name)
    {
        Log.Add($"prompt {name}");
        return PromptAnswers.Dequeue();
    }

    public MessageButton Show(Message message)
    {
        Log.Add($"message {message.Text}");
        Messages.Add(message);
        return message.Buttons.Count == 1 ? message.Buttons[0] : MessageAnswers.Dequeue();
    }

    public T Run<T>(Func<T> work, bool mayGiveUp = false)
    {
        Log.Add("background");
        Meanwhile?.Invoke();
        return ShutsDown && mayGiveUp ? throw new OperationCanceledException() : work();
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
}

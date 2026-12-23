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

using NotepadDark10.Core.Text;

namespace NotepadDark10.Core.Shell;

/// <summary>What the program is started to do.</summary>
public enum StartAction
{
    /// <summary>Show an empty window.</summary>
    None,

    /// <summary>Open a file.</summary>
    Open,

    /// <summary>Print a file on the default printer, without a window (stage 18 of the plan).</summary>
    Print,

    /// <summary>Print a file on a printer named, without a window (stage 18 of the plan).</summary>
    PrintTo,
}

/// <summary>What the command line asks for (R-023, R-072).</summary>
/// <param name="Action">What to do.</param>
/// <param name="Path">The file's path as typed, its quotes taken off; empty when there is none.</param>
/// <param name="IsQuoted">Whether the path stood between quotes: then it is taken as it is, never made whole.</param>
/// <param name="Encoding">The encoding a switch gives; null for Auto-Detect.</param>
/// <param name="Printer">The printer of <see cref="StartAction.PrintTo"/>.</param>
public sealed record StartRequest(
    StartAction Action, string Path = "", bool IsQuoted = false, TextEncodingKind? Encoding = null, string Printer = "");

/// <summary>
/// Reads the command line as Notepad does (<c>docs/notepad-reference.md</c>, "Command line"): a
/// switch is its letters alone, whatever follows them, and what is not understood is a path.
/// </summary>
public static class CommandLine
{
    /// <summary>What a command line asks for.</summary>
    /// <param name="line">The whole line as Windows holds it, the program's own path first: a line put together again from arguments has lost its spaces.</param>
    /// <returns>The request.</returns>
    public static StartRequest Parse(string line)
    {
        ReadOnlySpan<char> rest = SkipSpaces(SkipProgram(line));
        TextEncodingKind? encoding = null;
        if (IsSwitch(rest, "/A") || IsSwitch(rest, "/W"))
        {
            encoding = IsSwitch(rest, "/A") ? TextEncodingKind.Ansi : TextEncodingKind.Utf16LE;
            rest = SkipSpaces(rest[2..]);
        }

        if ((IsSwitch(rest, "/PT") ? ReadPrintTo(rest[3..]) : IsSwitch(rest, "/P") ? ReadPrint(rest[2..]) : null) is { } print)
        {
            return print with { Encoding = encoding };
        }

        return rest.IsEmpty
            ? new StartRequest(StartAction.None)
            : new StartRequest(StartAction.Open, ReadPath(rest, out bool isQuoted, out _), isQuoted, encoding);
    }

    /// <summary>The request of <c>/p file</c>.</summary>
    /// <param name="after">What follows the switch.</param>
    /// <returns>The request; null when no file does.</returns>
    private static StartRequest? ReadPrint(ReadOnlySpan<char> after)
    {
        after = SkipSpaces(after);
        return after.IsEmpty ? null : new StartRequest(StartAction.Print, ReadPath(after, out bool isQuoted, out _), isQuoted);
    }

    /// <summary>
    /// The request of <c>/pt "file" "printer" "driver" "port"</c>. Notepad reads the printer alone,
    /// and only between quotes: without them the whole line is a path.
    /// </summary>
    /// <param name="after">What follows the switch.</param>
    /// <returns>The request; null when no file and printer do.</returns>
    private static StartRequest? ReadPrintTo(ReadOnlySpan<char> after)
    {
        string path = ReadPath(SkipSpaces(after), out bool isQuoted, out after);
        after = SkipSpaces(after);
        return after is ['"', ..]
            ? new StartRequest(StartAction.PrintTo, path, isQuoted, Printer: ReadPath(after, out _, out _))
            : null;
    }

    /// <summary>The line after the program's path, which ends at the first space or tab outside double quotes.</summary>
    /// <param name="line">The whole line.</param>
    /// <returns>The rest of it.</returns>
    private static ReadOnlySpan<char> SkipProgram(ReadOnlySpan<char> line)
    {
        bool inQuotes = false;
        int i = 0;
        for (; i < line.Length && (inQuotes || line[i] is not (' ' or '\t')); i++)
        {
            inQuotes ^= line[i] == '"';
        }

        return line[i..];
    }

    /// <summary>A text without the spaces and tabs it starts with.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The rest of it.</returns>
    private static ReadOnlySpan<char> SkipSpaces(ReadOnlySpan<char> text) => text.TrimStart(" \t");

    /// <summary>Whether a text starts with a switch, in either case.</summary>
    /// <param name="text">The text.</param>
    /// <param name="name">The switch.</param>
    /// <returns>True when it does, whatever follows.</returns>
    private static bool IsSwitch(ReadOnlySpan<char> text, string name) => text.StartsWith(name, StringComparison.OrdinalIgnoreCase);

    /// <summary>The path a text starts with: up to the closing quote when it opens one, <c>"</c> or <c>'</c>, else all of it.</summary>
    /// <param name="text">The text.</param>
    /// <param name="isQuoted">Whether it opens with a quote.</param>
    /// <param name="after">What follows the closing quote.</param>
    /// <returns>The path, without its quotes.</returns>
    private static string ReadPath(ReadOnlySpan<char> text, out bool isQuoted, out ReadOnlySpan<char> after)
    {
        after = [];
        isQuoted = text is ['"' or '\'', ..];
        if (!isQuoted)
        {
            return text.ToString();
        }

        ReadOnlySpan<char> inside = text[1..];
        int end = inside.IndexOf(text[0]);
        if (end < 0)
        {
            return inside.ToString();
        }

        after = inside[(end + 1)..];
        return inside[..end].ToString();
    }
}

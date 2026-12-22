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

namespace NotepadDark10.Core.Shell;

/// <summary>The text Time/Date types (R-039).</summary>
public static class TimeDateFormatter
{
    /// <summary>
    /// Formats a time as Notepad's Time/Date does: the region's short time, a space and its short
    /// date. Example: 18 December 2026 at 14:05 in en-GB gives <c>14:05 18/12/2026</c>.
    /// </summary>
    /// <param name="now">The time.</param>
    /// <param name="culture">The user's region.</param>
    /// <returns>The text.</returns>
    public static string Format(DateTime now, CultureInfo culture) =>
        now.ToString(culture.DateTimeFormat.ShortTimePattern, culture) + " " + now.ToString(culture.DateTimeFormat.ShortDatePattern, culture);
}

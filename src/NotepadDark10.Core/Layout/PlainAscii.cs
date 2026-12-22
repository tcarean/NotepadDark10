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

using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using NotepadDark10.Core.Text;

namespace NotepadDark10.Core.Layout;

/// <summary>
/// The printable ASCII characters but the grave accent, which combines (<see cref="CharClass.IsSimple"/>):
/// those <see cref="LineMeasurer"/> counts without measuring one by one. Its scans are written out
/// with vectors and compiled optimised at once: the first walk of a long line runs them thousands
/// of times, long before the JIT's later tier would take over, and the framework's own scans are
/// first run unoptimised.
/// </summary>
internal sealed class PlainAscii : ICodeUnitScan
{
    /// <summary>The one scan.</summary>
    public static readonly PlainAscii Instance = new();

    /// <summary>Makes the one scan.</summary>
    private PlainAscii()
    {
    }

    /// <summary>Whether a character is plain.</summary>
    /// <param name="c">The character.</param>
    /// <returns>True from the space to the tilde, but for the grave accent.</returns>
    public static bool Is(char c) => c is >= ' ' and <= '~' and not '`';

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public int IndexOfOther(ReadOnlySpan<byte> bytes)
    {
        int i = 0;
        if (Vector256.IsHardwareAccelerated)
        {
            ref byte start = ref MemoryMarshal.GetReference(bytes);
            Vector256<byte> space = Vector256.Create((byte)' ');
            Vector256<byte> span = Vector256.Create((byte)('~' - ' '));
            Vector256<byte> grave = Vector256.Create((byte)'`');
            for (; i <= bytes.Length - Vector256<byte>.Count; i += Vector256<byte>.Count)
            {
                Vector256<byte> v = Vector256.LoadUnsafe(ref start, (nuint)i);
                Vector256<byte> other = Vector256.GreaterThan(v - space, span) | Vector256.Equals(v, grave);
                if (other != Vector256<byte>.Zero)
                {
                    return i + BitOperations.TrailingZeroCount(other.ExtractMostSignificantBits());
                }
            }
        }

        for (; i < bytes.Length; i++)
        {
            if (!Is((char)bytes[i]))
            {
                return i;
            }
        }

        return -1;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public int IndexOfOther(ReadOnlySpan<char> units)
    {
        int i = 0;
        if (Vector256.IsHardwareAccelerated)
        {
            ref ushort start = ref MemoryMarshal.GetReference(MemoryMarshal.Cast<char, ushort>(units));
            Vector256<ushort> space = Vector256.Create((ushort)' ');
            Vector256<ushort> span = Vector256.Create((ushort)('~' - ' '));
            Vector256<ushort> grave = Vector256.Create((ushort)'`');
            for (; i <= units.Length - Vector256<ushort>.Count; i += Vector256<ushort>.Count)
            {
                Vector256<ushort> v = Vector256.LoadUnsafe(ref start, (nuint)i);
                Vector256<ushort> other = Vector256.GreaterThan(v - space, span) | Vector256.Equals(v, grave);
                if (other != Vector256<ushort>.Zero)
                {
                    return i + BitOperations.TrailingZeroCount(other.ExtractMostSignificantBits());
                }
            }
        }

        for (; i < units.Length; i++)
        {
            if (!Is(units[i]))
            {
                return i;
            }
        }

        return -1;
    }
}

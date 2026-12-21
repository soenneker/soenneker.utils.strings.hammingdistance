using System.Diagnostics.Contracts;
using System;
using System.Numerics;
using System.Runtime.Intrinsics;
using System.Runtime.InteropServices;

namespace Soenneker.Utils.Strings.HammingDistance;

/// <summary>
/// A utility library for comparing strings via the Hamming Distance algorithm
/// </summary>
public static class HammingDistanceStringUtil
{
    /// <summary>
    /// Calculates the similarity percentage between two strings via Hamming Distance.
    /// </summary>
    /// <param name="s1">The first string.</param>
    /// <param name="s2">The second string.</param>
    /// <returns>The similarity percentage between the two strings.</returns>
    [Pure]
    public static double CalculatePercentage(string s1, string s2)
    {
        double similarity = Calculate(s1, s2);
        double percentageMatch = similarity * 100;

        return percentageMatch;
    }

    /// <summary>
    /// Calculates the similarity score between two strings using the Hamming Distance.
    /// </summary>
    /// <param name="s1">The first string.</param>
    /// <param name="s2">The second string.</param>
    /// <returns>One minus the Hamming distance divided by the common string length, from 0 to 1.</returns>
    /// <exception cref="ArgumentException">Thrown when the strings have different lengths.</exception>
    [Pure]
    public static double Calculate(string s1, string s2)
    {
        if (s1.Length != s2.Length)
            throw new ArgumentException("Strings must be of equal length to calculate Hamming Distance.");

        if (s1.Length == 0 || ReferenceEquals(s1, s2))
            return 1.0;

        if (s1.Length < 8 || !Vector128.IsHardwareAccelerated)
        {
            int mismatches = 0;
            for (int j = 0; j < s1.Length; j++)
                if (s1[j] != s2[j])
                    mismatches++;

            return 1.0 - (double)mismatches / s1.Length;
        }

        ReadOnlySpan<ushort> left = MemoryMarshal.Cast<char, ushort>(s1.AsSpan());
        ReadOnlySpan<ushort> right = MemoryMarshal.Cast<char, ushort>(s2.AsSpan());
        ref ushort a = ref MemoryMarshal.GetReference(left);
        ref ushort b = ref MemoryMarshal.GetReference(right);
        int distance = 0;
        int i = 0;
        if (Vector512.IsHardwareAccelerated)
        {
            for (; i <= left.Length - 32; i += 32)
            {
                var equal = Vector512.Equals(Vector512.LoadUnsafe(ref a, (nuint)i), Vector512.LoadUnsafe(ref b, (nuint)i));
                distance += 32 - BitOperations.PopCount(equal.ExtractMostSignificantBits());
            }
        }

        if (Vector256.IsHardwareAccelerated)
        {
            for (; i <= left.Length - 16; i += 16)
            {
                var equal = Vector256.Equals(Vector256.LoadUnsafe(ref a, (nuint)i), Vector256.LoadUnsafe(ref b, (nuint)i));
                distance += 16 - BitOperations.PopCount(equal.ExtractMostSignificantBits());
            }
        }

        for (; i <= left.Length - 8; i += 8)
        {
            var equal = Vector128.Equals(Vector128.LoadUnsafe(ref a, (nuint)i), Vector128.LoadUnsafe(ref b, (nuint)i));
            distance += 8 - BitOperations.PopCount(equal.ExtractMostSignificantBits());
        }

        if (i != left.Length)
        {
            // The final vector overlaps earlier elements. Count only the unprocessed lanes.
            var equal = Vector128.Equals(Vector128.Create(left[^8..]), Vector128.Create(right[^8..]));
            int remaining = left.Length - i;
            distance += remaining - BitOperations.PopCount(equal.ExtractMostSignificantBits() >> (8 - remaining));
        }

        return 1.0 - (double)distance / s1.Length;
    }
}

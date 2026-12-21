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

        var distance = 0;

        int i = 0;
        if (Vector256.IsHardwareAccelerated)
        {
            for (; i <= s1.Length - Vector256<ushort>.Count; i += Vector256<ushort>.Count)
            {
                var first = Vector256.Create(MemoryMarshal.Cast<char, ushort>(s1.AsSpan(i)));
                var second = Vector256.Create(MemoryMarshal.Cast<char, ushort>(s2.AsSpan(i)));
                uint equal = Vector256.Equals(first, second).ExtractMostSignificantBits();
                distance += Vector256<ushort>.Count - BitOperations.PopCount(equal);
            }
        }

        if (Vector128.IsHardwareAccelerated)
        {
            for (; i <= s1.Length - Vector128<ushort>.Count; i += Vector128<ushort>.Count)
            {
                var first = Vector128.Create(MemoryMarshal.Cast<char, ushort>(s1.AsSpan(i)));
                var second = Vector128.Create(MemoryMarshal.Cast<char, ushort>(s2.AsSpan(i)));
                uint equal = Vector128.Equals(first, second).ExtractMostSignificantBits();
                distance += Vector128<ushort>.Count - BitOperations.PopCount(equal);
            }
        }

        for (; i < s1.Length; i++)
        {
            if (s1[i] != s2[i])
                distance++;
        }

        int maxLength = s1.Length;
        double similarity = 1.0 - (double)distance / maxLength;

        return similarity;
    }
}

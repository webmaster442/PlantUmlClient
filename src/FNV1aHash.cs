//-----------------------------------------------------------------------------
// (c) 2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

namespace PlantUmlClient;

internal sealed class FNV1aHash
{
    internal static ulong ComputeHash(string str)
    {
        ulong hash = 14695981039346656037UL;
        foreach (char c in str)
        {
            hash ^= c;
            hash *= 1099511628211UL;
        }
        return hash;
    }
}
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
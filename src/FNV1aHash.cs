//-----------------------------------------------------------------------------
// (c) 2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

namespace PlantUmlClient;

internal sealed class FNV1aHash
{
    private ulong _hash;

    public FNV1aHash()
    {
        _hash = 14695981039346656037UL;
    }

    public FNV1aHash Append(string str)
    {
        foreach (char c in str)
        {
            _hash ^= c;
            _hash *= 1099511628211UL;
        }
        return this;
    }

    public FNV1aHash Append(int value)
    {
        foreach (byte b in BitConverter.GetBytes(value))
        {
            _hash ^= b;
            _hash *= 1099511628211UL;
        }
        return this;
    }

    public override string ToString()
    {
        return _hash.ToString("X16");
    }
}
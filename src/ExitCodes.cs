//-----------------------------------------------------------------------------
// (c) 2026 Ruzsinszki Gábor
// This code is licensed under MIT license (see LICENSE for details)
//-----------------------------------------------------------------------------

namespace PlantUmlClient;

internal static class ExitCodes
{
    public const int Success = 0;
    public const int InvalidArguments = 1;
    public const int NoInput = 2;
    public const int EncodingError = 3;
    public const int HttpError = 4;
    public const int Crash = 99;
}
namespace Shared.Kernel.Persistence;

/// <summary>
/// Standard maximum lengths for string columns. Use these everywhere instead of magic numbers
/// so column sizing stays consistent across services. No string column should be unbounded.
/// </summary>
public static class StringLengths
{
    /// <summary>Currency codes, short enums-as-string, status codes.</summary>
    public const int Tiny = 16;

    /// <summary>Categories, slugs, SKUs, short labels.</summary>
    public const int Short = 64;

    /// <summary>Names, titles, emails — the default for unspecified strings.</summary>
    public const int Medium = 256;

    /// <summary>Summaries, addresses, single-line free text.</summary>
    public const int Long = 1024;

    /// <summary>Descriptions and multi-line free-form text.</summary>
    public const int VeryLong = 4000;
}

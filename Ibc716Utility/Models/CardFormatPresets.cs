namespace Ibc716Utility.Models;

/// <summary>
/// Wiegand bit-layout preset for Format #1 on the Input Options screen.
/// Derived from the card format catalog in `highpower-card-facility`.
/// All bit start positions are 1-based (matching IBC 716/718 convention).
/// </summary>
public sealed record CardFormatPreset(
    string Name,
    int TotalBits,
    int SiteStart,
    int SiteLen,
    int IdStart,
    int IdLen)
{
    public override string ToString() => Name;
}

public static class CardFormatPresets
{
    public static readonly CardFormatPreset DefaultNone =
        new("(None)", 26, 2, 8, 10, 16);

    public static IReadOnlyList<CardFormatPreset> All { get; } =
    [
        DefaultNone,
        new("HID 26 Bit H10301",                             26,  2,  8, 10, 16),
        new("HID 26 Bit 17 Bit ID (FC 1111111)",             26,  2,  7,  9, 17),
        new("HID 32 Bit ID",                                 32,  0,  0,  1, 32),
        new("HID 33 Bit DSX D10202",                         33,  2,  7,  9, 24),
        new("HID 34 Bit N10002",                             34,  2, 16, 18, 16),
        new("HID 35 Bit Corporate 1000 HXXXXX",              35,  3, 12, 15, 20),
        new("HID 36 Bit Keyscan C15001",                     36, 12,  8, 20, 16),
        new("HID 36 Bit Napco Gem / Alarm Lock N901157A",    36, 28,  8,  2, 26),
        new("HID 36 Bit Simplex S12906 (Even Parity)",       36,  2,  8, 12, 24),
        new("HID 37 Bit H10302 Long ID",                     37,  0,  0,  2, 35),
        new("HID 37 Bit H10304",                             37,  2, 16, 18, 19),
        new("HID 37 Bit I10304",                             37, 15,  6, 21, 16),
        new("HID 37 Bit Infographics / GE Topaz",            37, 14,  7, 21, 16),
        new("HID 37 Bit WG37 Ruckus / WeWork",               37,  2,  2,  4, 33),
        new("HID 37 Bit A10202",                             37,  6, 12, 18, 19),
        new("HID 48 Bit Corporate 1000 H2XXXXXX",            48,  3, 22, 25, 23),
        new("Highpower 37 Bit (HID)",                        37, 28, 10,  1, 25),
        new("Farpointe 26 Bit",                              26,  2,  8, 10, 16),
        new("Farpointe 30 Bit Rio Systems",                  30,  0,  0,  1, 30),
        new("Farpointe 50 Bit RBH",                          50,  2, 16, 18, 32),
        new("AWID 26 Bit",                                   26,  2,  8, 10, 16),
        new("AWID 34 Bit",                                   34,  2,  8, 10, 24),
        new("AWID 50 Bit RBH",                               50,  2, 16, 18, 32),
        new("Indala 26 Bit",                                 26,  2,  8, 10, 16),
        new("Guardall G-Prox-II 36 Bit",                     36,  2, 14, 16, 20),
        new("Ruckus Casi-Rusco 40 Bit",                      40,  1, 21, 22, 19),
    ];
}

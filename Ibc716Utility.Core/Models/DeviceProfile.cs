using System.Text.Json;

namespace Ibc716Utility.Models;

/// <summary>
/// Complete configuration profile for an IBC 716/718 converter.
/// Covers all 219 columns from the original `profiles` table in 716v199.mdb.
/// </summary>
public sealed class DeviceProfile
{
    public string ProfileName { get; set; } = "default";

    // --- Serial I/O General Settings (`serial` form) ---
    public int BaudRate { get; set; } = 9600;
    /// <summary>0 = 7 Even, 1 = 7 Odd, 2 = 8 None.</summary>
    public int Parity { get; set; } = 2;
    /// <summary>6-hex-char string: InputTerm(2) + OutTerm1(2) + OutTerm2(2), e.g. "0D0D00".</summary>
    public string InputTerminatorHex { get; set; } = "0D";
    public string OutputTerminator1Hex { get; set; } = "0D";
    public string OutputTerminator2Hex { get; set; } = "00";
    public bool SerialGoodBeep { get; set; } = true;
    public bool SerialMaskingOn { get; set; } = false;
    /// <summary>
    /// Hardware codes (S1G o, Manual p.28):
    /// 0 = No Conversion, 1 = Mag Emulation, 2 = Wand Emulation, 3 = Wiegand,
    /// 4 = Alpha Wiegand, 5 = Aba Wiegand, 6 = Serial (v1.8+), 7 = Bit Simulation (v1.99+).
    /// </summary>
    public int SerialConvType { get; set; } = 1;
    public bool IgnoreLinefeeds { get; set; } = false;

    // --- Serial Masking (`sermask` form: 3 masks x 5 rows) ---
    public MaskTable SerialMask1 { get; set; } = new();
    public MaskTable SerialMask2 { get; set; } = new();
    public MaskTable SerialMask3 { get; set; } = new();

    // --- Serial to Wiegand (`sertowie` form) ---
    public WiegandOutputSettings SerialToWiegand { get; set; } = new();

    // --- Serial to Mag (`sertomag` form) ---
    public MagOutputSettings SerialToMag { get; set; } = new();

    // --- Wiegand & Magstripe Input General (`wiesetup` form) ---
    /// <summary>
    /// Hardware codes (I1IG i, Manual p.34):
    /// 1 = Wiegand, 2 = Magstripe, 3 = Alpha Wiegand,
    /// 4 = Wieaba, 5 = Wiegand or Magstripe (default 5).
    /// </summary>
    public int Input1Type { get; set; } = 5;
    /// <summary>
    /// Hardware codes (I1IG o, Manual p.34):
    /// 1 = Mag Emulation, 2 = Wand Emulation, 3 = Serial (RS232),
    /// 4 = Serial Dump, 5 = Wiegand, 7 = Aba Wiegand (wieaba), 8 = Alpha Wiegand.
    /// </summary>
    public int Input1ConvType { get; set; } = 3;
    public bool Input1GoodBeep { get; set; } = true;
    public bool Input1MaskingOn { get; set; } = false;
    public bool Input1ParityCheck26 { get; set; } = false;
    public int DumpModeStyle { get; set; } = 0; // 0..6
    public bool ZeroSuppression { get; set; } = false; // v1.94+

    // --- Wiegand & Magstripe Input Options (`wiemaginput` form) ---
    public int Input1MagTrack { get; set; } = 2; // 1 or 2
    public bool Input1MagCStart { get; set; } = false;
    public bool Input1MagAlphaDelete { get; set; } = false;
    public bool Input1MagIncludeStartStop { get; set; } = false;
    public bool Input1MagIncludeLrc { get; set; } = false;
    public bool Input1MagDirectionIndicator { get; set; } = false;
    public int Input1MagLength { get; set; } = 0;
    public string Input1SepTranslateHex { get; set; } = "00";

    public WiegandInputFormat WieInputFormat1 { get; set; } = new()
    {
        SiteStart = 2, SiteLen = 8, SiteChars = 3,
        IdStart = 10, IdLen = 16, IdChars = 5,
        IssueStart = 0, IssueLen = 0, IssueChars = 0,
        TotalBits = 26
    };
    public WiegandInputFormat WieInputFormat2 { get; set; } = new();
    public WiegandInputFormat WieInputFormat3 { get; set; } = new();

    // --- Wiegand & Magstripe Input Masking (`wiemasking` form: 3 masks x 5 rows) ---
    public MaskTable Input1Mask1 { get; set; } = new();
    public MaskTable Input1Mask2 { get; set; } = new();
    public MaskTable Input1Mask3 { get; set; } = new();

    // --- Wiegand/Mag Input to Wiegand Output (`wietowie` form) ---
    public WiegandOutputSettings Input1ToWiegand { get; set; } = new();

    // --- Wiegand/Mag Input to Magstripe Output (`wiemagout` form) ---
    public MagOutputSettings Input1ToMag { get; set; } = new();

    // --- Serial Preprocessors (`preprocess` form) ---
    public bool HexPreproOn { get; set; } = false;
    public int HexTotalBits { get; set; } = 0;
    public int HexSiteStart { get; set; } = 0;
    public int HexSiteLen { get; set; } = 0;
    public int HexSiteChars { get; set; } = 0;
    public int HexIdStart { get; set; } = 0;
    public int HexIdLen { get; set; } = 0;
    public int HexIdChars { get; set; } = 0;
    public bool HexTrimLeadingZeros { get; set; } = false;
    public bool Amtech26EncPreproOn { get; set; } = false;
    public bool SerialAlphaSubOn { get; set; } = false;

    // --- Utilities: Beeper & Timing (`utilities` form) ---
    public int SpeakerFreq { get; set; } = 70;
    public int SpeakerTimeSerial { get; set; } = 2;
    public int SpeakerTimeInput1 { get; set; } = 2;
    public bool StartupBeepOn { get; set; } = true;
    public int MagInterval { get; set; } = 1;
    public int WieInterval { get; set; } = 1;
    /// <summary>0 = 50us (wire 1), 1 = 100us (wire 2, standard mag), 2 = 150us (wire 3).</summary>
    public int MagPulse { get; set; } = 1;
    /// <summary>0 = 50us (wire 1, standard wiegand), 1 = 100us (wire 2), 2 = 150us (wire 3).</summary>
    public int WiePulse { get; set; } = 0;

    public DeviceProfile Clone(string? newName = null)
    {
        var json = JsonSerializer.Serialize(this);
        var copy = JsonSerializer.Deserialize<DeviceProfile>(json)!;
        if (!string.IsNullOrWhiteSpace(newName))
            copy.ProfileName = newName;
        return copy;
    }

    public static DeviceProfile CreateDefault() => new();
}

public sealed class MaskRow
{
    public bool IsConstant { get; set; } = false;
    public int Start { get; set; } = 0;
    public int Length { get; set; } = 0;
    public string ConstantValueHex { get; set; } = "00";
}

public sealed class MaskTable
{
    public int InputLength { get; set; } = 0;
    public MaskRow[] Rows { get; set; } =
    [
        new(), new(), new(), new(), new()
    ];
}

public sealed class WiegandOutputSettings
{
    public bool ExtractSite { get; set; } = true;
    public bool ExtractId { get; set; } = true;
    public bool ExtractIssue { get; set; } = false;

    public int SiteStart { get; set; } = 1;
    public int IdStart { get; set; } = 4;
    public int IssueStart { get; set; } = 0;

    public int SiteLen { get; set; } = 3;
    public int IdLen { get; set; } = 5;
    public int IssueLen { get; set; } = 0;

    public int SiteBits { get; set; } = 8;
    public int IdBits { get; set; } = 16;
    public int IssueBits { get; set; } = 0;
    public int ConstBits { get; set; } = 0;

    public bool SiteLsb { get; set; } = false;
    public bool IdLsb { get; set; } = false;
    public bool IssueLsb { get; set; } = false;
    public bool ConstLsb { get; set; } = false;

    public bool OverrideSite { get; set; } = false;
    public bool OverrideId { get; set; } = false;
    public bool OverrideIssue { get; set; } = false;

    public string SiteOverrideHex { get; set; } = "0000";
    public string IdOverrideHex { get; set; } = "0000";
    public string IssueOverrideHex { get; set; } = "0000";
    public string ConstValueHex { get; set; } = "0000";

    /// <summary>0 = None, 1 = Standard, 2 = Mask.</summary>
    public int ParityMode { get; set; } = 1;
    public int LeftParityBits { get; set; } = 12;
    public int RightParityBits { get; set; } = 12;
    /// <summary>0 = Even, 1 = Odd.</summary>
    public int LeftParityType { get; set; } = 0;
    /// <summary>0 = Odd, 1 = Even (matches original VB6 check wiring).</summary>
    public int RightParityType { get; set; } = 0;
    public string LeftParityMaskHex { get; set; } = "0000000000000000";
    public string RightParityMaskHex { get; set; } = "0000000000000000";

    /// <summary>0 = None, 1 = Site, 2 = ID, 3 = Issue, 4 = Constant.</summary>
    public int FieldOrder1 { get; set; } = 1;
    public int FieldOrder2 { get; set; } = 2;
    public int FieldOrder3 { get; set; } = 0;
    public int FieldOrder4 { get; set; } = 0;

    public string FormatSummary()
    {
        var parts = new List<string>();
        if (ParityMode != 0) parts.Add("P");
        foreach (var f in new[] { FieldOrder1, FieldOrder2, FieldOrder3, FieldOrder4 })
        {
            switch (f)
            {
                case 1: parts.Add($"S({SiteBits})"); break;
                case 2: parts.Add($"I({IdBits})"); break;
                case 3: parts.Add($"B({IssueBits})"); break;
                case 4: parts.Add($"C({ConstBits})"); break;
            }
        }
        if (ParityMode != 0) parts.Add("P");
        int totalBits = (ParityMode != 0 ? 2 : 0)
            + (FieldOrder1 == 1 || FieldOrder2 == 1 || FieldOrder3 == 1 || FieldOrder4 == 1 ? SiteBits : 0)
            + (FieldOrder1 == 2 || FieldOrder2 == 2 || FieldOrder3 == 2 || FieldOrder4 == 2 ? IdBits : 0)
            + (FieldOrder1 == 3 || FieldOrder2 == 3 || FieldOrder3 == 3 || FieldOrder4 == 3 ? IssueBits : 0)
            + (FieldOrder1 == 4 || FieldOrder2 == 4 || FieldOrder3 == 4 || FieldOrder4 == 4 ? ConstBits : 0);
        return $"{totalBits} bits: " + string.Join(" - ", parts);
    }
}

public sealed class MagOutputSettings
{
    /// <summary>1 = Track 1 Emulation, 2 = Track 2 Emulation.</summary>
    public int Track { get; set; } = 2;
    public bool DataUpWithClock { get; set; } = false;
    public bool CStartSentinel { get; set; } = false;
    public bool F2FOutput { get; set; } = false;
}

public sealed class WiegandInputFormat
{
    public int TotalBits { get; set; } = 0;
    public int SiteStart { get; set; } = 0;
    public int SiteLen { get; set; } = 0;
    public int SiteChars { get; set; } = 0;
    public bool SiteLsb { get; set; } = false;

    public int IdStart { get; set; } = 0;
    public int IdLen { get; set; } = 0;
    public int IdChars { get; set; } = 0;
    public bool IdLsb { get; set; } = false;

    public int IssueStart { get; set; } = 0;
    public int IssueLen { get; set; } = 0;
    public int IssueChars { get; set; } = 0;
    public bool IssueLsb { get; set; } = false;
}

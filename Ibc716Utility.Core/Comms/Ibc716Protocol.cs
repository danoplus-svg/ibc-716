using System.Text;
using Ibc716Utility.Models;

namespace Ibc716Utility.Comms;

public sealed record ConverterIdentity(string RawResponse, string Model, string Version)
{
    public decimal NumericVersion =>
        decimal.TryParse(Version, System.Globalization.NumberStyles.Any,
            System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : 0m;
}

/// <summary>
/// Full IBC 716/718 converter hardware protocol engine reverse-engineered from `716V0199.exe`.
/// Command framing: 0x00 (NUL) + ASCII_COMMAND + 0x7F (DEL).
/// Response: ASCII payload terminated by 0x0D (CR); config commands acknowledge with "OK".
/// </summary>
public sealed class Ibc716Protocol
{
    private readonly DeviceTransport _transport;

    public Ibc716Protocol(DeviceTransport transport)
    {
        _transport = transport;
    }

    /// <summary>Sends a framed command `0x00 + cmd + 0x7F` and returns raw CR-terminated response.</summary>
    public string SendRawCommand(string command, int timeoutMs = 2000, CancellationToken ct = default)
    {
        _transport.DiscardInput();
        var payload = Encoding.Latin1.GetBytes(command);
        var frame = new byte[payload.Length + 2];
        frame[0] = 0x00;
        Buffer.BlockCopy(payload, 0, frame, 1, payload.Length);
        frame[^1] = 0x7F;
        _transport.WriteBytes(frame);
        return _transport.ReadUntilTerminator(0x0D, timeoutMs, ct).Trim();
    }

    /// <summary>Sends a framed command and verifies the converter replies "OK".</summary>
    public bool SendCommandExpectOk(string command, int timeoutMs = 2000, CancellationToken ct = default)
    {
        var resp = SendRawCommand(command, timeoutMs, ct);
        return string.Equals(resp, "OK", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Identifies the connected converter via `0x00 V 0x7F`.</summary>
    public ConverterIdentity? IdentifyConverter(CancellationToken ct = default)
    {
        var resp = SendRawCommand("V", 2000, ct);
        if (string.IsNullOrWhiteSpace(resp)) return null;

        string[] prefixes = ["IBC 716R V", "IBC 718R V", "IBC 716 V", "IBC 718 V"];
        foreach (var p in prefixes)
        {
            int idx = resp.IndexOf(p, StringComparison.OrdinalIgnoreCase);
            if (idx >= 0)
            {
                var ver = resp[(idx + p.Length)..].Trim();
                if (ver.Length > 5) ver = ver[..5].Trim();
                return new ConverterIdentity(resp, p.TrimEnd('V').Trim(), ver);
            }
        }
        return new ConverterIdentity(resp, "Unknown", "00.00");
    }

    /// <summary>Resets the 716/718 to factory defaults via `U` (Manual p.44).</summary>
    public bool ResetConverter(CancellationToken ct = default) => SendCommandExpectOk("U", 2500, ct);

    /// <summary>Restarts the 716/718 with latest programmed parameters via `Y` (v1.96+, Manual p.44).</summary>
    public bool RestartConverter(CancellationToken ct = default) => SendCommandExpectOk("Y", 2500, ct);

    /// <summary>Validates profile fields before programming, matching VB6 `saveto716` and manual limits.</summary>
    public static List<string> ValidateProfile(DeviceProfile p, decimal firmwareVersion = 1.99m)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(p.InputTerminatorHex))
            errors.Add("Input Terminator on the Serial I/O screen is blank.");
        else if (p.InputTerminatorHex is "0" or "00")
            errors.Add("Input Terminator on the Serial I/O screen cannot be 0.");

        if (string.IsNullOrWhiteSpace(p.OutputTerminator1Hex))
            errors.Add("Output Terminator 1 on the Serial I/O screen is blank.");
        else if (p.OutputTerminator1Hex is "0" or "00")
            errors.Add("Output Terminator 1 on the Serial I/O screen cannot be 0.");

        if (string.IsNullOrWhiteSpace(p.OutputTerminator2Hex))
            errors.Add("Output Terminator 2 on the Serial I/O screen is blank.");

        if (p.SerialConvType == 6 && firmwareVersion < 1.80m)
            errors.Add("Serial to Serial Conversion not allowed with this firmware version (< 1.80).");

        ValidateWiegandOutput("Serial conversion", p.SerialToWiegand, errors);
        ValidateWiegandOutput("Input1 conversion", p.Input1ToWiegand, errors);

        int maxBits = firmwareVersion >= 1.95m ? 250 : firmwareVersion >= 1.81m ? 128 : 64;
        ValidateWieInputFormat(1, p.WieInputFormat1, maxBits, errors);
        ValidateWieInputFormat(2, p.WieInputFormat2, maxBits, errors);
        if (firmwareVersion >= 1.94m)
            ValidateWieInputFormat(3, p.WieInputFormat3, maxBits, errors);

        return errors;
    }

    private static void ValidateWiegandOutput(string label, WiegandOutputSettings w, List<string> errors)
    {
        int[] order = [w.FieldOrder1, w.FieldOrder2, w.FieldOrder3, w.FieldOrder4];
        if (w.SiteBits > 0 && !order.Contains(1))
            errors.Add($"{label} has a site bit count and site is not in the field ordering.");
        if (w.IdBits > 0 && !order.Contains(2))
            errors.Add($"{label} has an ID bit count and ID is not in the field ordering.");
        if (w.IssueBits > 0 && !order.Contains(3))
            errors.Add($"{label} has an issue bit count and issue is not in the field ordering.");
        if (w.ConstBits > 0 && !order.Contains(4))
            errors.Add($"{label} has a constant bit count and const is not in the field ordering.");

        if (w.SiteBits > 64) errors.Add($"{label} has a site bit count > 64 bits.");
        if (w.IdBits > 64) errors.Add($"{label} has an ID bit count > 64 bits.");
        if (w.IssueBits > 64) errors.Add($"{label} has an issue bit count > 64 bits.");
        if (w.ConstBits > 64) errors.Add($"{label} has a constant bit count > 64 bits.");
    }

    private static void ValidateWieInputFormat(int num, WiegandInputFormat f, int maxBits, List<string> errors)
    {
        if (f.TotalBits > maxBits) errors.Add($"Wiegand input format #{num} total bits > {maxBits}.");
        if (f.SiteStart > maxBits) errors.Add($"Wiegand input format #{num} site start > {maxBits}.");
        if (f.IdStart > maxBits) errors.Add($"Wiegand input format #{num} ID start > {maxBits}.");
        if (f.IssueStart > maxBits) errors.Add($"Wiegand input format #{num} issue start > {maxBits}.");
        if (num == 1)
        {
            if (f.SiteLen > 64) errors.Add("Wiegand input format #1 site length > 64.");
            if (f.IdLen > 64) errors.Add("Wiegand input format #1 ID length > 64.");
            if (f.IssueLen > 64) errors.Add("Wiegand input format #1 issue length > 64.");
            if (f.SiteChars > 20) errors.Add("Wiegand input format #1 site chars > 20.");
            if (f.IdChars > 20) errors.Add("Wiegand input format #1 ID chars > 20.");
            if (f.IssueChars > 20) errors.Add("Wiegand input format #1 issue chars > 20.");
        }
    }

    /// <summary>Builds the exact ordered list of programming commands for `profile` at firmware `ver`.</summary>
    public static List<(string StepCode, string? SectionLog, string Command)> BuildProgramCommands(DeviceProfile profile, decimal ver)
    {
        var list = new List<(string, string?, string)>();

        // --- Serial General Setup: S1G b p xx yy zz o m b (Manual p.28) ---
        string baudCode = profile.BaudRate switch
        {
            1200 => "1", 2400 => "2", 4800 => "3", 9600 => "4",
            19200 => "5", 38400 => "6", 57600 => "7", 115200 => "8",
            _ => "4"
        };
        string parityCode = profile.Parity switch
        {
            0 => "E", // 7 bits even parity
            1 => "O", // 7 bits odd parity
            _ => "N"  // 8 bits no parity
        };
        string terms = PadHex(profile.InputTerminatorHex, 2)
                     + PadHex(profile.OutputTerminator1Hex, 2)
                     + PadHex(profile.OutputTerminator2Hex, 2);

        list.Add(("001", "...Programming Serial Parameters",
            $"S1G{baudCode}{parityCode}{terms}{profile.SerialConvType}{BoolBit(profile.SerialMaskingOn)}{BoolBit(profile.SerialGoodBeep)}"));

        // --- Serial to Magstripe: S1M t n c [f] (Manual p.33) ---
        var sm = profile.SerialToMag;
        var s1m = $"S1M{sm.Track}{BoolBit(sm.DataUpWithClock)}{BoolBit(sm.CStartSentinel)}";
        if (ver >= 1.60m) s1m += BoolBit(sm.F2FOutput);
        list.Add(("002", null, s1m));

        // --- Serial Masking: S1K/S2K/S3K + S1Q2/S1Q3 (Manual p.29) ---
        list.Add(("003", null, "S1K" + EncodeMaskTable(profile.SerialMask1)));
        if (ver >= 1.70m)
        {
            list.Add(("033", null, "S2K" + EncodeMaskTable(profile.SerialMask2)));
            list.Add(("034", null, "S3K" + EncodeMaskTable(profile.SerialMask3)));
            list.Add(("035", null, $"S1Q2{Math.Clamp(profile.SerialMask2.InputLength, 0, 99):D2}"));
            list.Add(("036", null, $"S1Q3{Math.Clamp(profile.SerialMask3.InputLength, 0, 99):D2}"));
        }

        // --- Serial to Wiegand: S1W1..S1W6 (Manual p.30-33) ---
        AppendWiegandOutputCommands(list, "S1W", profile.SerialToWiegand, ver, ["004", "005", "006", "007", "008", "009"]);

        // --- Input 1 General Setup: I1IG i o m a b p (Manual p.34; a is always 0) ---
        list.Add(("010", "...Programming Wie/ABA Input Parameters",
            $"I1IG{profile.Input1Type}{profile.Input1ConvType}{BoolBit(profile.Input1MaskingOn)}0{BoolBit(profile.Input1GoodBeep)}{BoolBit(profile.Input1ParityCheck26)}"));

        // --- Magstripe Input Setup: I1IM t c s l d a xx yy (Manual p.35) ---
        list.Add(("011", null,
            $"I1IM{profile.Input1MagTrack}{BoolBit(profile.Input1MagCStart)}{BoolBit(profile.Input1MagIncludeStartStop)}{BoolBit(profile.Input1MagIncludeLrc)}{BoolBit(profile.Input1MagDirectionIndicator)}{BoolBit(profile.Input1MagAlphaDelete)}{Math.Clamp(profile.Input1MagLength, 0, 99):D2}{PadHex(profile.Input1SepTranslateHex, 2)}"));

        // --- Input 1 Masking: I1IK/I1IY/I1IZ (Manual p.36) ---
        list.Add(("012", null, "I1IK" + EncodeMaskTable(profile.Input1Mask1)));
        list.Add(("038", null, "I1IY" + EncodeMaskTable(profile.Input1Mask2)));
        if (ver >= 1.94m)
            list.Add(("038-A", null, "I1IZ" + EncodeMaskTable(profile.Input1Mask3)));

        // --- Input 1 to Magstripe: I1OM t n c [f] (Manual p.40) ---
        var im = profile.Input1ToMag;
        var i1om = $"I1OM{im.Track}{BoolBit(im.DataUpWithClock)}{BoolBit(im.CStartSentinel)}";
        if (ver >= 1.60m) i1om += BoolBit(im.F2FOutput);
        list.Add(("013", null, i1om));

        // --- Wiegand Input Formats: I1IW/I1IX/I1IV (Manual p.36) ---
        list.Add(("014", null, "I1IW" + EncodeWieInputFormat(profile.WieInputFormat1, ver)));
        list.Add(("037", null, "I1IX" + EncodeWieInputFormat(profile.WieInputFormat2, ver)));
        if (ver >= 1.94m)
            list.Add(("037-A", null, "I1IV" + EncodeWieInputFormat(profile.WieInputFormat3, ver)));

        // --- Input 1 to Wiegand: I1OW1..I1OW6 (Manual p.37-40) ---
        AppendWiegandOutputCommands(list, "I1OW", profile.Input1ToWiegand, ver, ["015", "016", "017", "018", "019", "020"]);

        // --- Zero Suppression: X6 f (v1.94+, Manual p.43) ---
        if (ver >= 1.94m)
            list.Add(("020-A", null, $"X6{BoolBit(profile.ZeroSuppression)}"));

        // --- Speaker: P fff 111 222 333 444 (Manual p.41 & 716V0199.exe 0x45ed10..0x45eed4) ---
        // Firmware validates durations in 001..255 (000 is rejected on V02.08); VB6 repeats durI1 and durSer.
        int freq = Math.Clamp(profile.SpeakerFreq, 10, 255);
        int durI1 = Math.Clamp(profile.SpeakerTimeInput1, 1, 255);
        int durSer = Math.Clamp(profile.SpeakerTimeSerial, 1, 255);
        list.Add(("021", "...Programming Speaker Parameters",
            $"P{freq:D3}{durI1:D3}{durI1:D3}{durSer:D3}{durSer:D3}"));

        // --- Timing: T a b c d (Manual p.41) ---
        // a=mag interval (1..5), b=wie interval (1..5), c=wiegand pulse (1=50us,2=100us,3=150us), d=mag pulse (1..3)
        int magInt = Math.Clamp(profile.MagInterval, 1, 5);
        int wieInt = Math.Clamp(profile.WieInterval, 1, 5);
        int wiePulse = Math.Clamp(profile.WiePulse, 0, 2) + 1;
        int magPulse = Math.Clamp(profile.MagPulse, 0, 2) + 1;
        list.Add(("022", "...Programming Timing Parameters",
            $"T{magInt}{wieInt}{wiePulse}{magPulse}"));

        // --- Startup Tone: A x (Manual p.44) ---
        list.Add(("023", "...Programming Startup Parameters",
            $"A{BoolBit(profile.StartupBeepOn)}"));

        if (ver >= 1.80m)
        {
            // --- Preprocessors: X2, X3, X5 (Manual p.42-43) ---
            // Only one preprocessor can be active at a time; disable inactive ones first, then enable active one.
            string x2Cmd = profile.HexPreproOn
                ? $"X2{profile.HexTotalBits:D2}{profile.HexSiteStart:D2}{profile.HexSiteLen:D2}{profile.HexIdStart:D2}{profile.HexIdLen:D2}{profile.HexSiteChars:D2}{profile.HexIdChars:D2}{BoolBit(profile.HexTrimLeadingZeros)}"
                : "X200";
            string x3Cmd = profile.Amtech26EncPreproOn ? "X31" : "X30";
            string x5Cmd = profile.SerialAlphaSubOn ? "X51" : "X50";

            if (!profile.HexPreproOn)
                list.Add(("039", "...Programming Preprocessor Parameters", x2Cmd));
            if (!profile.Amtech26EncPreproOn)
                list.Add(("040", profile.HexPreproOn ? "...Programming Preprocessor Parameters" : null, x3Cmd));
            if (ver >= 1.93m && !profile.SerialAlphaSubOn)
                list.Add(("043", "...Programming Preprocessor Parameters #2", x5Cmd));

            if (profile.HexPreproOn)
                list.Add(("039", "...Programming Preprocessor Parameters", x2Cmd));
            if (profile.Amtech26EncPreproOn)
                list.Add(("040", null, x3Cmd));
            if (ver >= 1.93m && profile.SerialAlphaSubOn)
                list.Add(("043", "...Programming Preprocessor Parameters #2", x5Cmd));

            // --- Dump Mode: X4 f (Manual p.43) ---
            list.Add(("041", "...Programming Dump Mode Parameters",
                $"X4{Math.Clamp(profile.DumpModeStyle, 0, 6)}"));

            // --- Ignore Linefeeds: X1 x (Manual p.28 & p.44; MUST follow S1G) ---
            list.Add(("042", "...Programming Linefeed Parameters",
                $"X1{BoolBit(profile.IgnoreLinefeeds)}"));
        }

        return list;
    }

    /// <summary>Programs the connected 716/718 converter with all settings from `profile`.</summary>
    public async Task<(bool Success, string Summary)> ProgramConverterAsync(
        DeviceProfile profile,
        IProgress<string> log,
        CancellationToken ct = default)
    {
        return await Task.Run(() =>
        {
            log.Report("Starting communications...");
            var id = IdentifyConverter(ct);
            if (id is null || id.Model == "Unknown")
            {
                log.Report("Unable to Identify Converter.");
                return (false, "Unable to Identify Converter");
            }

            log.Report($"Identified: {id.RawResponse}");
            var ver = id.NumericVersion;

            var validationErrors = ValidateProfile(profile, ver);
            if (validationErrors.Count > 0)
            {
                foreach (var err in validationErrors) log.Report($"Validation Error: {err}");
                log.Report("Programming Stopped.");
                return (false, validationErrors[0]);
            }

            log.Report($"...Programming {id.Model}");
            var steps = BuildProgramCommands(profile, ver);
            foreach (var (code, sectionLog, cmd) in steps)
            {
                if (!string.IsNullOrEmpty(sectionLog))
                    log.Report(sectionLog);

                ct.ThrowIfCancellationRequested();
                if (!SendCommandExpectOk(cmd, 2000, ct))
                {
                    log.Report($"Error {code} Programming Converter (cmd: {cmd})");
                    return (false, $"Error {code} Programming Converter");
                }
            }

            log.Report("Converter has been programmed.");
            return (true, "Converter has been programmed");
        }, ct);
    }

    /// <summary>Uploads a 1024-byte clone image from a v1.96+ converter to `filePath`.</summary>
    public async Task<(bool Success, string Message)> CloneUploadAsync(string filePath, IProgress<string> log, CancellationToken ct = default)
    {
        return await Task.Run(() =>
        {
            log.Report("Attempting Clone Upload from 716...");
            var id = IdentifyConverter(ct);
            if (id is null || id.NumericVersion < 1.96m)
                return (false, "Cannot clone. The 716 used for cloning must be version 1.96 or higher.");

            _transport.DiscardInput();
            _transport.WriteBytes([0x00, (byte)'C', (byte)'R', 0x7F]);
            var image = _transport.ReadExact(1024, 6000, ct);
            if (image.Length < 1024)
                return (false, $"Read from 716 did not complete (received {image.Length}/1024 bytes).");

            var dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllBytes(filePath, image);
            log.Report($"Read from 716 complete ({image.Length} bytes saved to {filePath}).");
            return (true, "Read from 716 complete");
        }, ct);
    }

    /// <summary>Downloads a 1024-byte clone image from `filePath` to a v1.96+ converter.</summary>
    public async Task<(bool Success, string Message)> CloneDownloadAsync(string filePath, IProgress<string> log, CancellationToken ct = default)
    {
        return await Task.Run(() =>
        {
            if (!File.Exists(filePath))
                return (false, $"Clone image not found: {filePath}. Run 'Read from 716' first.");

            var image = File.ReadAllBytes(filePath);
            if (image.Length != 1024)
                return (false, $"Invalid clone file length ({image.Length} bytes; expected 1024).");

            log.Report("Attempting Clone Download to 716...");
            var id = IdentifyConverter(ct);
            if (id is null || id.NumericVersion < 1.96m)
                return (false, "Cannot clone. The 716 used for cloning must be version 1.96 or higher.");

            var resp = SendRawCommand("CW", 2500, ct);
            if (!resp.Contains("GO", StringComparison.OrdinalIgnoreCase))
                return (false, $"Error downloading to 716 (expected GO, got '{resp}').");

            _transport.WriteBytes(image);
            var done = _transport.ReadUntilTerminator(0x0D, 5000, ct).Trim();
            log.Report($"Clone to 716 complete ({done}).");
            return (true, "Clone to 716 complete");
        }, ct);
    }

    /// <summary>Streams a `.bin` firmware file to the 716/718 bootloader.</summary>
    public async Task<(bool Success, string Message)> FlashDownloadAsync(
        string binFilePath,
        IProgress<string> log,
        IProgress<int> percentProgress,
        CancellationToken ct = default)
    {
        return await Task.Run(() =>
        {
            if (!File.Exists(binFilePath))
                return (false, "Firmware file not found.");

            var firmware = File.ReadAllBytes(binFilePath);
            log.Report($"Preparing to Download Flash ({firmware.Length:N0} bytes)...");

            // Enter bootloader: 0x00 0x1B 0x0D twice (matches flashdl 0x487599..0x487638)
            _transport.DiscardInput();
            _transport.WriteBytes([0x00, 0x1B, 0x0D, 0x00, 0x1B, 0x0D]);
            var ack = _transport.ReadUntilTerminator(0x0D, 3000, ct);
            if (string.IsNullOrEmpty(ack))
                return (false, "Unable to communicate with 716 bootloader.");

            log.Report($"Bootloader ready: {ack}");
            const int blockSize = 64;
            int totalBlocks = (firmware.Length + blockSize - 1) / blockSize;

            for (int b = 0; b < totalBlocks; b++)
            {
                ct.ThrowIfCancellationRequested();
                int offset = b * blockSize;
                int len = Math.Min(blockSize, firmware.Length - offset);
                var chunk = new byte[len];
                Buffer.BlockCopy(firmware, offset, chunk, 0, len);
                _transport.WriteBytes(chunk);

                var stepResp = _transport.ReadExact(1, 2000, ct);
                if (stepResp.Length == 0 || (stepResp[0] != (byte)'K' && stepResp[0] != (byte)'T' && stepResp[0] != 0x06))
                {
                    return (false, $"Error downloading flash at block {b + 1}/{totalBlocks}.");
                }

                percentProgress.Report((int)((b + 1) * 100.0 / totalBlocks));
            }

            _transport.WriteBytes([0xFF, 0xFF]);
            log.Report("Flash Download Complete.");
            return (true, "Flash Download Complete");
        }, ct);
    }

    private static void AppendWiegandOutputCommands(
        List<(string StepCode, string? SectionLog, string Command)> list,
        string prefix,
        WiegandOutputSettings w,
        decimal ver,
        string[] errCodes)
    {
        // {prefix}1 ss sl bs bl is il sb bb ib cb (Manual p.30 & p.37)
        int ss = w.ExtractSite ? Math.Clamp(w.SiteStart, 0, 99) : 0;
        int sl = w.ExtractSite ? Math.Clamp(w.SiteLen, 0, 99) : 0;
        int bs = w.ExtractId ? Math.Clamp(w.IdStart, 0, 99) : 0;
        int bl = w.ExtractId ? Math.Clamp(w.IdLen, 0, 99) : 0;
        int isPos = w.ExtractIssue ? Math.Clamp(w.IssueStart, 0, 99) : 0;
        int il = w.ExtractIssue ? Math.Clamp(w.IssueLen, 0, 99) : 0;
        list.Add((errCodes[0], null,
            $"{prefix}1{ss:D2}{sl:D2}{bs:D2}{bl:D2}{isPos:D2}{il:D2}{w.SiteBits:D2}{w.IdBits:D2}{w.IssueBits:D2}{w.ConstBits:D2}"));

        // {prefix}2 p l r s b i c lll rrr x y z (Manual p.31 & p.38; lll/rrr are 2 digits for ver < 1.81)
        string parFmt = ver >= 1.81m ? "D3" : "D2";
        list.Add((errCodes[1], null,
            $"{prefix}2{w.ParityMode}{w.LeftParityType}{w.RightParityType}"
          + $"{BoolBit(w.SiteLsb)}{BoolBit(w.IdLsb)}{BoolBit(w.IssueLsb)}{BoolBit(w.ConstLsb)}"
          + $"{w.LeftParityBits.ToString(parFmt)}{w.RightParityBits.ToString(parFmt)}"
          + $"{BoolBit(w.OverrideSite)}{BoolBit(w.OverrideId)}{BoolBit(w.OverrideIssue)}"));

        // {prefix}3 a b c d (Manual p.32 & p.39)
        list.Add((errCodes[2], null,
            $"{prefix}3{w.FieldOrder1}{w.FieldOrder2}{w.FieldOrder3}{w.FieldOrder4}"));

        // {prefix}4 ssss iiii bbbb cccc (Manual p.32 & p.39: Site, Issue, Badge/ID, Constant)
        list.Add((errCodes[3], null,
            $"{prefix}4{PadHex(w.SiteOverrideHex, 4)}{PadHex(w.IssueOverrideHex, 4)}{PadHex(w.IdOverrideHex, 4)}{PadHex(w.ConstValueHex, 4)}"));

        // {prefix}5 & {prefix}6: 64-bit left & right parity masks (16 hex chars each, Manual p.33 & p.40)
        list.Add((errCodes[4], null, $"{prefix}5{PadHex(w.LeftParityMaskHex, 16)}"));
        list.Add((errCodes[5], null, $"{prefix}6{PadHex(w.RightParityMaskHex, 16)}"));
    }

    /// <summary>
    /// Encodes a 5-row mask table as 20 hex chars: p1 l1 p2 l2 p3 l3 p4 l4 p5 l5 (Manual p.29 &amp; p.36).
    /// Constant row: px=00, lx=ConstantValueHex. Extraction row: px=Start(hex), lx=Length(hex).
    /// </summary>
    public static string EncodeMaskTable(MaskTable m)
    {
        var sb = new StringBuilder(20);
        for (int i = 0; i < 5; i++)
        {
            var r = i < m.Rows.Length ? m.Rows[i] : null;
            if (r is null)
            {
                sb.Append("0000");
            }
            else if (r.IsConstant)
            {
                sb.Append("00");
                sb.Append(PadHex(r.ConstantValueHex, 2));
            }
            else
            {
                sb.Append($"{Math.Clamp(r.Start, 0, 255):X2}");
                sb.Append($"{Math.Clamp(r.Length, 0, 255):X2}");
            }
        }
        return sb.ToString();
    }

    /// <summary>
    /// Encodes a Wiegand input format: bbb sss sl x bbs bl y iis il z sc bc ic (Manual p.36).
    /// bbb, sss, bbs, iis are 3 digits for firmware &gt;= 1.81, 2 digits for &lt; 1.81.
    /// </summary>
    public static string EncodeWieInputFormat(WiegandInputFormat f, decimal ver)
    {
        int w = ver >= 1.81m ? 3 : 2;
        string Fmt(int v) => v.ToString($"D{w}");
        return $"{Fmt(f.TotalBits)}{Fmt(f.SiteStart)}{f.SiteLen:D2}{BoolBit(f.SiteLsb)}"
             + $"{Fmt(f.IdStart)}{f.IdLen:D2}{BoolBit(f.IdLsb)}"
             + $"{Fmt(f.IssueStart)}{f.IssueLen:D2}{BoolBit(f.IssueLsb)}"
             + $"{f.SiteChars:D2}{f.IdChars:D2}{f.IssueChars:D2}";
    }

    private static string BoolBit(bool b) => b ? "1" : "0";

    private static string PadHex(string? hex, int len)
    {
        var clean = (hex ?? "").Trim().ToUpperInvariant();
        if (clean.Length > len) return clean[^len..];
        return clean.PadLeft(len, '0');
    }
}

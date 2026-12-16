using Ibc716Utility.Models;

namespace Ibc716Utility.Forms;

/// <summary>Port of VB6 `preprocess` (Serial Preprocessors).</summary>
public sealed class PreprocessScreen : UserControl, IProfileScreen
{
    private readonly CheckBox _chkHexOn, _chkTrimZeros, _chkAmtechOn, _chkAlphaSubOn;
    private readonly NumericUpDown _numTotalBits, _numSiteStart, _numSiteLen, _numSiteChars;
    private readonly NumericUpDown _numIdStart, _numIdLen, _numIdChars;

    public PreprocessScreen()
    {
        Dock = DockStyle.Fill;
        AutoScroll = true;
        Padding = new Padding(14);
        BackColor = SystemColors.Control;

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true
        };

        flow.Controls.Add(UiHelpers.MakeTitle("Serial Preprocessors"));

        // 1. Hexadecimal Preprocessor (v1.8+)
        var grpHex = UiHelpers.MakeGroup("Hexadecimal Preprocessor (v1.8+)", 500, 195);
        var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 5 };
        _chkHexOn = UiHelpers.MakeCheck("Preprocessor ON");
        _chkTrimZeros = UiHelpers.MakeCheck("Trim Leading Zero Bits");
        _numTotalBits = UiHelpers.MakeNum(0, 250);
        _numSiteStart = UiHelpers.MakeNum(0, 250);
        _numSiteLen = UiHelpers.MakeNum(0, 64);
        _numSiteChars = UiHelpers.MakeNum(0, 20);
        _numIdStart = UiHelpers.MakeNum(0, 250);
        _numIdLen = UiHelpers.MakeNum(0, 64);
        _numIdChars = UiHelpers.MakeNum(0, 20);

        tbl.Controls.Add(_chkHexOn, 0, 0); tbl.SetColumnSpan(_chkHexOn, 2);
        tbl.Controls.Add(_chkTrimZeros, 2, 0); tbl.SetColumnSpan(_chkTrimZeros, 2);

        tbl.Controls.Add(UiHelpers.MakeLabel("Total Bits:"), 0, 1);
        tbl.Controls.Add(_numTotalBits, 1, 1);

        tbl.Controls.Add(UiHelpers.MakeLabel("Field", true), 0, 2);
        tbl.Controls.Add(UiHelpers.MakeLabel("Start", true), 1, 2);
        tbl.Controls.Add(UiHelpers.MakeLabel("Length", true), 2, 2);
        tbl.Controls.Add(UiHelpers.MakeLabel("Chars", true), 3, 2);

        tbl.Controls.Add(UiHelpers.MakeLabel("Site"), 0, 3);
        tbl.Controls.Add(_numSiteStart, 1, 3);
        tbl.Controls.Add(_numSiteLen, 2, 3);
        tbl.Controls.Add(_numSiteChars, 3, 3);

        tbl.Controls.Add(UiHelpers.MakeLabel("ID"), 0, 4);
        tbl.Controls.Add(_numIdStart, 1, 4);
        tbl.Controls.Add(_numIdLen, 2, 4);
        tbl.Controls.Add(_numIdChars, 3, 4);

        grpHex.Controls.Add(tbl);
        flow.Controls.Add(grpHex);

        // 2. Amtech 26-bit Encrypted Preprocessor (v1.8+)
        var grpAmtech = UiHelpers.MakeGroup("Amtech 26 bit Encoded Preprocessor (v1.8+)", 500, 72);
        _chkAmtechOn = UiHelpers.MakeCheck("Preprocessor ON");
        _chkAmtechOn.Location = new Point(14, 44);
        grpAmtech.Controls.Add(_chkAmtechOn);
        flow.Controls.Add(grpAmtech);

        // 3. Alpha Substitution Preprocessor (v1.93+)
        var grpAlpha = UiHelpers.MakeGroup("Alpha Substitution Preprocessor (v1.93+)", 500, 72);
        _chkAlphaSubOn = UiHelpers.MakeCheck("Preprocessor ON");
        _chkAlphaSubOn.Location = new Point(14, 44);
        grpAlpha.Controls.Add(_chkAlphaSubOn);
        flow.Controls.Add(grpAlpha);

        Controls.Add(flow);
    }

    public void LoadFromProfile(DeviceProfile p)
    {
        _chkHexOn.Checked = p.HexPreproOn;
        _chkTrimZeros.Checked = p.HexTrimLeadingZeros;
        _numTotalBits.Value = Math.Clamp(p.HexTotalBits, 0, 250);
        _numSiteStart.Value = Math.Clamp(p.HexSiteStart, 0, 250);
        _numSiteLen.Value = Math.Clamp(p.HexSiteLen, 0, 64);
        _numSiteChars.Value = Math.Clamp(p.HexSiteChars, 0, 20);
        _numIdStart.Value = Math.Clamp(p.HexIdStart, 0, 250);
        _numIdLen.Value = Math.Clamp(p.HexIdLen, 0, 64);
        _numIdChars.Value = Math.Clamp(p.HexIdChars, 0, 20);
        _chkAmtechOn.Checked = p.Amtech26EncPreproOn;
        _chkAlphaSubOn.Checked = p.SerialAlphaSubOn;
    }

    public void SaveToProfile(DeviceProfile p)
    {
        p.HexPreproOn = _chkHexOn.Checked;
        p.HexTrimLeadingZeros = _chkTrimZeros.Checked;
        p.HexTotalBits = (int)_numTotalBits.Value;
        p.HexSiteStart = (int)_numSiteStart.Value;
        p.HexSiteLen = (int)_numSiteLen.Value;
        p.HexSiteChars = (int)_numSiteChars.Value;
        p.HexIdStart = (int)_numIdStart.Value;
        p.HexIdLen = (int)_numIdLen.Value;
        p.HexIdChars = (int)_numIdChars.Value;
        p.Amtech26EncPreproOn = _chkAmtechOn.Checked;
        p.SerialAlphaSubOn = _chkAlphaSubOn.Checked;
    }
}

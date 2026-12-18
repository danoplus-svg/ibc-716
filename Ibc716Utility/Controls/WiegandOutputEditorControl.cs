using Ibc716Utility.Forms;
using Ibc716Utility.Models;

namespace Ibc716Utility.Controls;

/// <summary>
/// Reusable Wiegand Output Options editor for both `sertowie` (Serial to Wiegand)
/// and `wietowie` (Wiegand/Mag Input to Wiegand Output).
/// </summary>
public sealed class WiegandOutputEditorControl : UserControl
{
    private readonly CheckBox _chkExtSite, _chkExtId, _chkExtIssue;
    private readonly NumericUpDown _numSiteStart, _numSiteLen, _numIdStart, _numIdLen, _numIssueStart, _numIssueLen;
    private readonly NumericUpDown _numSiteBits, _numIdBits, _numIssueBits, _numConstBits;
    private readonly CheckBox _chkSiteLsb, _chkIdLsb, _chkIssueLsb, _chkConstLsb;
    private readonly CheckBox _chkOverSite, _chkOverId, _chkOverIssue;
    private readonly TextBox _txtOverSite, _txtOverId, _txtOverIssue, _txtConstVal;
    private readonly RadioButton _rbParNone, _rbParStd, _rbParMask;
    private readonly NumericUpDown _numLeftParBits, _numRightParBits;
    private readonly RadioButton _rbLeftEven, _rbLeftOdd, _rbRightEven, _rbRightOdd;
    private readonly TextBox _txtLeftMask, _txtRightMask;
    private readonly ComboBox[] _cmbOrder = new ComboBox[4];
    private readonly Label _lblFormatPreview;

    private static readonly string[] OrderItems = ["None", "Site", "ID", "Issue", "Constant"];

    public WiegandOutputEditorControl(string screenTitle)
    {
        Dock = DockStyle.Fill;
        AutoScroll = true;
        Padding = new Padding(12);
        BackColor = SystemColors.Control;

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true
        };

        flow.Controls.Add(UiHelpers.MakeTitle(screenTitle));

        // Top row: Extraction Parameters + Output Bit Formats
        var topRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false };

        var grpExt = UiHelpers.MakeGroup("Extraction Parameters (after masking)", 370, 200);
        var tblExt = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 4 };
        tblExt.Controls.Add(UiHelpers.MakeLabel("Field", true), 0, 0);
        tblExt.Controls.Add(UiHelpers.MakeLabel("Start", true), 1, 0);
        tblExt.Controls.Add(UiHelpers.MakeLabel("Length", true), 2, 0);

        _chkExtSite = UiHelpers.MakeCheck("Extract Site");
        _chkExtId = UiHelpers.MakeCheck("Extract ID");
        _chkExtIssue = UiHelpers.MakeCheck("Extract Issue Code");
        _numSiteStart = UiHelpers.MakeNum(0, 99); _numSiteLen = UiHelpers.MakeNum(0, 99);
        _numIdStart = UiHelpers.MakeNum(0, 99); _numIdLen = UiHelpers.MakeNum(0, 99);
        _numIssueStart = UiHelpers.MakeNum(0, 99); _numIssueLen = UiHelpers.MakeNum(0, 99);

        tblExt.Controls.Add(_chkExtSite, 0, 1); tblExt.Controls.Add(_numSiteStart, 1, 1); tblExt.Controls.Add(_numSiteLen, 2, 1);
        tblExt.Controls.Add(_chkExtId, 0, 2); tblExt.Controls.Add(_numIdStart, 1, 2); tblExt.Controls.Add(_numIdLen, 2, 2);
        tblExt.Controls.Add(_chkExtIssue, 0, 3); tblExt.Controls.Add(_numIssueStart, 1, 3); tblExt.Controls.Add(_numIssueLen, 2, 3);
        grpExt.Controls.Add(tblExt);

        var grpBits = UiHelpers.MakeGroup("Output Bit Formats", 275, 200);
        var tblBits = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 5 };
        tblBits.Controls.Add(UiHelpers.MakeLabel("Field", true), 0, 0);
        tblBits.Controls.Add(UiHelpers.MakeLabel("# Bits", true), 1, 0);
        tblBits.Controls.Add(UiHelpers.MakeLabel("LSB", true), 2, 0);

        _numSiteBits = UiHelpers.MakeNum(0, 64); _chkSiteLsb = new CheckBox { AutoSize = true };
        _numIdBits = UiHelpers.MakeNum(0, 64); _chkIdLsb = new CheckBox { AutoSize = true };
        _numIssueBits = UiHelpers.MakeNum(0, 64); _chkIssueLsb = new CheckBox { AutoSize = true };
        _numConstBits = UiHelpers.MakeNum(0, 64); _chkConstLsb = new CheckBox { AutoSize = true };

        tblBits.Controls.Add(UiHelpers.MakeLabel("Site"), 0, 1); tblBits.Controls.Add(_numSiteBits, 1, 1); tblBits.Controls.Add(_chkSiteLsb, 2, 1);
        tblBits.Controls.Add(UiHelpers.MakeLabel("ID"), 0, 2); tblBits.Controls.Add(_numIdBits, 1, 2); tblBits.Controls.Add(_chkIdLsb, 2, 2);
        tblBits.Controls.Add(UiHelpers.MakeLabel("Issue"), 0, 3); tblBits.Controls.Add(_numIssueBits, 1, 3); tblBits.Controls.Add(_chkIssueLsb, 2, 3);
        tblBits.Controls.Add(UiHelpers.MakeLabel("Const"), 0, 4); tblBits.Controls.Add(_numConstBits, 1, 4); tblBits.Controls.Add(_chkConstLsb, 2, 4);
        grpBits.Controls.Add(tblBits);

        topRow.Controls.Add(grpExt);
        topRow.Controls.Add(grpBits);
        flow.Controls.Add(topRow);

        // Middle row: Field Overrides & Constant Value + Output Order Format
        var midRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false };

        var grpOver = UiHelpers.MakeGroup("Field Overrides and Constant Value (hex)", 370, 205);
        var tblOver = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4 };
        _chkOverSite = UiHelpers.MakeCheck("Override Site"); _txtOverSite = UiHelpers.MakeHexBox(4, "0000", 80);
        _chkOverId = UiHelpers.MakeCheck("Override ID"); _txtOverId = UiHelpers.MakeHexBox(4, "0000", 80);
        _chkOverIssue = UiHelpers.MakeCheck("Override Issue"); _txtOverIssue = UiHelpers.MakeHexBox(4, "0000", 80);
        _txtConstVal = UiHelpers.MakeHexBox(4, "0000", 80);

        tblOver.Controls.Add(_chkOverSite, 0, 0); tblOver.Controls.Add(_txtOverSite, 1, 0);
        tblOver.Controls.Add(_chkOverId, 0, 1); tblOver.Controls.Add(_txtOverId, 1, 1);
        tblOver.Controls.Add(_chkOverIssue, 0, 2); tblOver.Controls.Add(_txtOverIssue, 1, 2);
        tblOver.Controls.Add(UiHelpers.MakeLabel("Constant Value (hex):"), 0, 3); tblOver.Controls.Add(_txtConstVal, 1, 3);
        grpOver.Controls.Add(tblOver);

        var grpOrder = UiHelpers.MakeGroup("Output Order Format", 275, 205);
        var tblOrd = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 5 };
        for (int i = 0; i < 4; i++)
        {
            tblOrd.Controls.Add(UiHelpers.MakeLabel($"Field {i + 1}:"), 0, i);
            _cmbOrder[i] = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 130, Font = UiHelpers.BodyFont };
            _cmbOrder[i].Items.AddRange(OrderItems);
            _cmbOrder[i].SelectedIndex = 0;
            _cmbOrder[i].SelectedIndexChanged += (_, _) => UpdatePreview();
            tblOrd.Controls.Add(_cmbOrder[i], 1, i);
        }
        _lblFormatPreview = UiHelpers.MakeLabel("Current Format:", true);
        _lblFormatPreview.ForeColor = Color.DarkBlue;
        tblOrd.Controls.Add(_lblFormatPreview, 0, 4);
        tblOrd.SetColumnSpan(_lblFormatPreview, 2);
        grpOrder.Controls.Add(tblOrd);

        midRow.Controls.Add(grpOver);
        midRow.Controls.Add(grpOrder);
        flow.Controls.Add(midRow);

        // Bottom row: Parity Selection & Parity Masks
        var grpPar = UiHelpers.MakeGroup("Parity Selection & Masks", 657, 210);
        var tblPar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 4 };

        var modePanel = new FlowLayoutPanel { AutoSize = true };
        _rbParNone = UiHelpers.MakeRadio("None");
        _rbParStd = UiHelpers.MakeRadio("Standard");
        _rbParMask = UiHelpers.MakeRadio("Mask");
        modePanel.Controls.AddRange([_rbParNone, _rbParStd, _rbParMask]);
        tblPar.Controls.Add(modePanel, 0, 0);
        tblPar.SetColumnSpan(modePanel, 4);

        _numLeftParBits = UiHelpers.MakeNum(0, 64, 12);
        _numRightParBits = UiHelpers.MakeNum(0, 64, 12);
        var leftPanel = new FlowLayoutPanel { AutoSize = true };
        _rbLeftEven = UiHelpers.MakeRadio("Even");
        _rbLeftOdd = UiHelpers.MakeRadio("Odd");
        leftPanel.Controls.AddRange([_rbLeftEven, _rbLeftOdd]);

        var rightPanel = new FlowLayoutPanel { AutoSize = true };
        _rbRightEven = UiHelpers.MakeRadio("Even");
        _rbRightOdd = UiHelpers.MakeRadio("Odd");
        rightPanel.Controls.AddRange([_rbRightEven, _rbRightOdd]);

        tblPar.Controls.Add(UiHelpers.MakeLabel("Left Bits:"), 0, 1);
        tblPar.Controls.Add(_numLeftParBits, 1, 1);
        tblPar.Controls.Add(leftPanel, 2, 1);
        tblPar.SetColumnSpan(leftPanel, 2);

        tblPar.Controls.Add(UiHelpers.MakeLabel("Right Bits:"), 0, 2);
        tblPar.Controls.Add(_numRightParBits, 1, 2);
        tblPar.Controls.Add(rightPanel, 2, 2);
        tblPar.SetColumnSpan(rightPanel, 2);

        _txtLeftMask = UiHelpers.MakeHexBox(16, "0000000000000000", 160);
        _txtRightMask = UiHelpers.MakeHexBox(16, "0000000000000000", 160);
        tblPar.Controls.Add(UiHelpers.MakeLabel("Left Mask (hex):"), 0, 3);
        tblPar.Controls.Add(_txtLeftMask, 1, 3);
        tblPar.Controls.Add(UiHelpers.MakeLabel("Right Mask (hex):"), 2, 3);
        tblPar.Controls.Add(_txtRightMask, 3, 3);

        grpPar.Controls.Add(tblPar);
        flow.Controls.Add(grpPar);

        // Live preview wiring
        foreach (var n in new[] { _numSiteBits, _numIdBits, _numIssueBits, _numConstBits })
            n.ValueChanged += (_, _) => UpdatePreview();
        _rbParNone.CheckedChanged += (_, _) => UpdatePreview();
        _rbParStd.CheckedChanged += (_, _) => UpdatePreview();
        _rbParMask.CheckedChanged += (_, _) => UpdatePreview();

        Controls.Add(flow);
    }

    private void UpdatePreview()
    {
        var tmp = new WiegandOutputSettings();
        BindTo(tmp);
        _lblFormatPreview.Text = $"Format: {tmp.FormatSummary()}";
    }

    public void BindFrom(WiegandOutputSettings w)
    {
        _chkExtSite.Checked = w.ExtractSite;
        _chkExtId.Checked = w.ExtractId;
        _chkExtIssue.Checked = w.ExtractIssue;
        _numSiteStart.Value = Math.Clamp(w.SiteStart, 0, 99);
        _numIdStart.Value = Math.Clamp(w.IdStart, 0, 99);
        _numIssueStart.Value = Math.Clamp(w.IssueStart, 0, 99);
        _numSiteLen.Value = Math.Clamp(w.SiteLen, 0, 99);
        _numIdLen.Value = Math.Clamp(w.IdLen, 0, 99);
        _numIssueLen.Value = Math.Clamp(w.IssueLen, 0, 99);

        _numSiteBits.Value = Math.Clamp(w.SiteBits, 0, 64);
        _numIdBits.Value = Math.Clamp(w.IdBits, 0, 64);
        _numIssueBits.Value = Math.Clamp(w.IssueBits, 0, 64);
        _numConstBits.Value = Math.Clamp(w.ConstBits, 0, 64);

        _chkSiteLsb.Checked = w.SiteLsb;
        _chkIdLsb.Checked = w.IdLsb;
        _chkIssueLsb.Checked = w.IssueLsb;
        _chkConstLsb.Checked = w.ConstLsb;

        _chkOverSite.Checked = w.OverrideSite;
        _chkOverId.Checked = w.OverrideId;
        _chkOverIssue.Checked = w.OverrideIssue;
        _txtOverSite.Text = w.SiteOverrideHex;
        _txtOverId.Text = w.IdOverrideHex;
        _txtOverIssue.Text = w.IssueOverrideHex;
        _txtConstVal.Text = w.ConstValueHex;

        _rbParNone.Checked = w.ParityMode == 0;
        _rbParStd.Checked = w.ParityMode == 1;
        _rbParMask.Checked = w.ParityMode == 2;
        _numLeftParBits.Value = Math.Clamp(w.LeftParityBits, 0, 64);
        _numRightParBits.Value = Math.Clamp(w.RightParityBits, 0, 64);
        _rbLeftEven.Checked = w.LeftParityType == 0;
        _rbLeftOdd.Checked = w.LeftParityType != 0;
        _rbRightOdd.Checked = w.RightParityType == 0;
        _rbRightEven.Checked = w.RightParityType != 0;
        _txtLeftMask.Text = w.LeftParityMaskHex;
        _txtRightMask.Text = w.RightParityMaskHex;

        _cmbOrder[0].SelectedIndex = Math.Clamp(w.FieldOrder1, 0, 4);
        _cmbOrder[1].SelectedIndex = Math.Clamp(w.FieldOrder2, 0, 4);
        _cmbOrder[2].SelectedIndex = Math.Clamp(w.FieldOrder3, 0, 4);
        _cmbOrder[3].SelectedIndex = Math.Clamp(w.FieldOrder4, 0, 4);

        UpdatePreview();
    }

    public void BindTo(WiegandOutputSettings w)
    {
        w.ExtractSite = _chkExtSite.Checked;
        w.ExtractId = _chkExtId.Checked;
        w.ExtractIssue = _chkExtIssue.Checked;
        w.SiteStart = (int)_numSiteStart.Value;
        w.IdStart = (int)_numIdStart.Value;
        w.IssueStart = (int)_numIssueStart.Value;
        w.SiteLen = (int)_numSiteLen.Value;
        w.IdLen = (int)_numIdLen.Value;
        w.IssueLen = (int)_numIssueLen.Value;

        w.SiteBits = (int)_numSiteBits.Value;
        w.IdBits = (int)_numIdBits.Value;
        w.IssueBits = (int)_numIssueBits.Value;
        w.ConstBits = (int)_numConstBits.Value;

        w.SiteLsb = _chkSiteLsb.Checked;
        w.IdLsb = _chkIdLsb.Checked;
        w.IssueLsb = _chkIssueLsb.Checked;
        w.ConstLsb = _chkConstLsb.Checked;

        w.OverrideSite = _chkOverSite.Checked;
        w.OverrideId = _chkOverId.Checked;
        w.OverrideIssue = _chkOverIssue.Checked;
        w.SiteOverrideHex = _txtOverSite.Text.Trim().ToUpperInvariant().PadLeft(4, '0');
        w.IdOverrideHex = _txtOverId.Text.Trim().ToUpperInvariant().PadLeft(4, '0');
        w.IssueOverrideHex = _txtOverIssue.Text.Trim().ToUpperInvariant().PadLeft(4, '0');
        w.ConstValueHex = _txtConstVal.Text.Trim().ToUpperInvariant().PadLeft(4, '0');

        w.ParityMode = _rbParNone.Checked ? 0 : _rbParMask.Checked ? 2 : 1;
        w.LeftParityBits = (int)_numLeftParBits.Value;
        w.RightParityBits = (int)_numRightParBits.Value;
        w.LeftParityType = _rbLeftEven.Checked ? 0 : 1;
        w.RightParityType = _rbRightOdd.Checked ? 0 : 1;
        w.LeftParityMaskHex = _txtLeftMask.Text.Trim().ToUpperInvariant().PadLeft(16, '0');
        w.RightParityMaskHex = _txtRightMask.Text.Trim().ToUpperInvariant().PadLeft(16, '0');

        w.FieldOrder1 = Math.Max(0, _cmbOrder[0].SelectedIndex);
        w.FieldOrder2 = Math.Max(0, _cmbOrder[1].SelectedIndex);
        w.FieldOrder3 = Math.Max(0, _cmbOrder[2].SelectedIndex);
        w.FieldOrder4 = Math.Max(0, _cmbOrder[3].SelectedIndex);
    }
}

using Ibc716Utility.Models;

namespace Ibc716Utility.Forms;

/// <summary>Port of VB6 `wiemaginput` (Wiegand and Magstripe Input Options).</summary>
public sealed class WieMagInputScreen : UserControl, IProfileScreen
{
    private sealed class WieFormatGroup
    {
        public Panel Group { get; }
        private readonly NumericUpDown _totalBits;
        private readonly NumericUpDown _siteStart, _siteLen, _siteChars;
        private readonly NumericUpDown _idStart, _idLen, _idChars;
        private readonly NumericUpDown _issueStart, _issueLen, _issueChars;
        private readonly CheckBox _siteLsb, _idLsb, _issueLsb;
        private readonly ComboBox? _cmbPreset;
        private bool _suppressPreset;

        public WieFormatGroup(string title, bool includeFormatPreset = false)
        {
            Group = UiHelpers.MakeGroup(title, 480, includeFormatPreset ? 236 : 195);
            var tbl = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 5,
                RowCount = includeFormatPreset ? 6 : 5
            };
            tbl.Controls.Add(UiHelpers.MakeLabel("Total Bits:", true), 0, 0);
            _totalBits = UiHelpers.MakeNum(0, 250);
            tbl.Controls.Add(_totalBits, 1, 0);

            tbl.Controls.Add(UiHelpers.MakeLabel("Field", true), 0, 1);
            tbl.Controls.Add(UiHelpers.MakeLabel("Start", true), 1, 1);
            tbl.Controls.Add(UiHelpers.MakeLabel("Length", true), 2, 1);
            tbl.Controls.Add(UiHelpers.MakeLabel("Chars", true), 3, 1);
            tbl.Controls.Add(UiHelpers.MakeLabel("LSB", true), 4, 1);

            _siteStart = UiHelpers.MakeNum(0, 250); _siteLen = UiHelpers.MakeNum(0, 64); _siteChars = UiHelpers.MakeNum(0, 20); _siteLsb = new CheckBox { AutoSize = true };
            _idStart = UiHelpers.MakeNum(0, 250);   _idLen = UiHelpers.MakeNum(0, 64);   _idChars = UiHelpers.MakeNum(0, 20);   _idLsb = new CheckBox { AutoSize = true };
            _issueStart = UiHelpers.MakeNum(0, 250); _issueLen = UiHelpers.MakeNum(0, 64); _issueChars = UiHelpers.MakeNum(0, 20); _issueLsb = new CheckBox { AutoSize = true };

            tbl.Controls.Add(UiHelpers.MakeLabel("Site"), 0, 2);  tbl.Controls.Add(_siteStart, 1, 2);  tbl.Controls.Add(_siteLen, 2, 2);  tbl.Controls.Add(_siteChars, 3, 2);  tbl.Controls.Add(_siteLsb, 4, 2);
            tbl.Controls.Add(UiHelpers.MakeLabel("ID"), 0, 3);    tbl.Controls.Add(_idStart, 1, 3);    tbl.Controls.Add(_idLen, 2, 3);    tbl.Controls.Add(_idChars, 3, 3);    tbl.Controls.Add(_idLsb, 4, 3);
            tbl.Controls.Add(UiHelpers.MakeLabel("Issue"), 0, 4); tbl.Controls.Add(_issueStart, 1, 4); tbl.Controls.Add(_issueLen, 2, 4); tbl.Controls.Add(_issueChars, 3, 4); tbl.Controls.Add(_issueLsb, 4, 4);

            if (includeFormatPreset)
            {
                var lblFmt = UiHelpers.MakeLabel("Card Format:", true);
                lblFmt.Margin = new Padding(0, 8, 4, 0);
                _cmbPreset = new ComboBox
                {
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    Width = 310,
                    Font = UiHelpers.BodyFont,
                    Margin = new Padding(3, 5, 3, 2)
                };
                foreach (var preset in CardFormatPresets.All)
                    _cmbPreset.Items.Add(preset);
                _cmbPreset.SelectedIndex = 0;
                _cmbPreset.SelectedIndexChanged += (_, _) =>
                {
                    if (_suppressPreset || _cmbPreset.SelectedItem is not CardFormatPreset p) return;
                    _totalBits.Value = Math.Clamp(p.TotalBits, 0, 250);
                    _siteStart.Value = Math.Clamp(p.SiteStart, 0, 250);
                    _siteLen.Value = Math.Clamp(p.SiteLen, 0, 64);
                    _idStart.Value = Math.Clamp(p.IdStart, 0, 250);
                    _idLen.Value = Math.Clamp(p.IdLen, 0, 64);
                };

                tbl.Controls.Add(lblFmt, 0, 5);
                tbl.Controls.Add(_cmbPreset, 1, 5);
                tbl.SetColumnSpan(_cmbPreset, 4);
            }

            Group.Controls.Add(tbl);
        }

        public void BindFrom(WiegandInputFormat f)
        {
            _suppressPreset = true;
            try
            {
                _totalBits.Value = Math.Clamp(f.TotalBits, 0, 250);
                _siteStart.Value = Math.Clamp(f.SiteStart, 0, 250); _siteLen.Value = Math.Clamp(f.SiteLen, 0, 64); _siteChars.Value = Math.Clamp(f.SiteChars, 0, 20); _siteLsb.Checked = f.SiteLsb;
                _idStart.Value = Math.Clamp(f.IdStart, 0, 250);     _idLen.Value = Math.Clamp(f.IdLen, 0, 64);     _idChars.Value = Math.Clamp(f.IdChars, 0, 20);     _idLsb.Checked = f.IdLsb;
                _issueStart.Value = Math.Clamp(f.IssueStart, 0, 250); _issueLen.Value = Math.Clamp(f.IssueLen, 0, 64); _issueChars.Value = Math.Clamp(f.IssueChars, 0, 20); _issueLsb.Checked = f.IssueLsb;

                if (_cmbPreset is not null)
                    _cmbPreset.SelectedIndex = 0;
            }
            finally
            {
                _suppressPreset = false;
            }
        }

        public void BindTo(WiegandInputFormat f)
        {
            f.TotalBits = (int)_totalBits.Value;
            f.SiteStart = (int)_siteStart.Value; f.SiteLen = (int)_siteLen.Value; f.SiteChars = (int)_siteChars.Value; f.SiteLsb = _siteLsb.Checked;
            f.IdStart = (int)_idStart.Value;     f.IdLen = (int)_idLen.Value;     f.IdChars = (int)_idChars.Value;     f.IdLsb = _idLsb.Checked;
            f.IssueStart = (int)_issueStart.Value; f.IssueLen = (int)_issueLen.Value; f.IssueChars = (int)_issueChars.Value; f.IssueLsb = _issueLsb.Checked;
        }
    }

    private readonly RadioButton _rbTrack1, _rbTrack2;
    private readonly CheckBox _chkCStart, _chkAlphaDel, _chkStartStop, _chkLrc, _chkDir;
    private readonly NumericUpDown _numMagLen;
    private readonly TextBox _txtSepTrans;
    private readonly WieFormatGroup _fmt1, _fmt2, _fmt3;

    public WieMagInputScreen()
    {
        Dock = DockStyle.Fill;
        AutoScroll = true;
        Padding = new Padding(14);
        BackColor = UiHelpers.CanvasBg;

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true
        };

        flow.Controls.Add(UiHelpers.MakeTitle("Wiegand and Magstripe Input Options"));

        // Magstripe Input Options
        var grpMag = UiHelpers.MakeGroup("Magstripe Input Options", 580, 215);
        var tblMag = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 5 };
        _rbTrack1 = UiHelpers.MakeRadio("Track 1 set");
        _rbTrack2 = UiHelpers.MakeRadio("Track 2 set");
        _chkCStart = UiHelpers.MakeCheck("C Start");
        _chkAlphaDel = UiHelpers.MakeCheck("Alpha delete");
        _chkStartStop = UiHelpers.MakeCheck("Include Start/Stop (serial output only)");
        _chkLrc = UiHelpers.MakeCheck("Include LRC (serial output only)");
        _chkDir = UiHelpers.MakeCheck("Direction indicator (serial output only)");
        _numMagLen = UiHelpers.MakeNum(0, 99, 0, 65);
        _txtSepTrans = UiHelpers.MakeHexBox(2, "00", 55);

        tblMag.Controls.Add(_rbTrack1, 0, 0);    tblMag.Controls.Add(_chkStartStop, 1, 0);
        tblMag.Controls.Add(_rbTrack2, 0, 1);    tblMag.Controls.Add(_chkLrc, 1, 1);
        tblMag.Controls.Add(_chkCStart, 0, 2);   tblMag.Controls.Add(_chkDir, 1, 2);
        tblMag.Controls.Add(_chkAlphaDel, 0, 3);

        var lenFlow = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        lenFlow.Controls.Add(UiHelpers.MakeLabel("Length:")); lenFlow.Controls.Add(_numMagLen);
        lenFlow.Controls.Add(UiHelpers.MakeLabel("  Sep translate (hex):")); lenFlow.Controls.Add(_txtSepTrans);
        tblMag.Controls.Add(lenFlow, 0, 4);
        tblMag.SetColumnSpan(lenFlow, 2);

        grpMag.Controls.Add(tblMag);
        flow.Controls.Add(grpMag);

        _fmt1 = new WieFormatGroup("Wiegand Input - Format # 1", includeFormatPreset: true);
        _fmt2 = new WieFormatGroup("Wiegand Input - Format # 2");
        _fmt3 = new WieFormatGroup("Wiegand Input - Format # 3 (v1.94+)");

        flow.Controls.Add(_fmt1.Group);
        flow.Controls.Add(_fmt2.Group);
        flow.Controls.Add(_fmt3.Group);

        Controls.Add(flow);
    }

    public void LoadFromProfile(DeviceProfile p)
    {
        _rbTrack1.Checked = p.Input1MagTrack == 1;
        _rbTrack2.Checked = p.Input1MagTrack != 1;
        _chkCStart.Checked = p.Input1MagCStart;
        _chkAlphaDel.Checked = p.Input1MagAlphaDelete;
        _chkStartStop.Checked = p.Input1MagIncludeStartStop;
        _chkLrc.Checked = p.Input1MagIncludeLrc;
        _chkDir.Checked = p.Input1MagDirectionIndicator;
        _numMagLen.Value = Math.Clamp(p.Input1MagLength, 0, 99);
        _txtSepTrans.Text = p.Input1SepTranslateHex;

        _fmt1.BindFrom(p.WieInputFormat1);
        _fmt2.BindFrom(p.WieInputFormat2);
        _fmt3.BindFrom(p.WieInputFormat3);
    }

    public void SaveToProfile(DeviceProfile p)
    {
        p.Input1MagTrack = _rbTrack1.Checked ? 1 : 2;
        p.Input1MagCStart = _chkCStart.Checked;
        p.Input1MagAlphaDelete = _chkAlphaDel.Checked;
        p.Input1MagIncludeStartStop = _chkStartStop.Checked;
        p.Input1MagIncludeLrc = _chkLrc.Checked;
        p.Input1MagDirectionIndicator = _chkDir.Checked;
        p.Input1MagLength = (int)_numMagLen.Value;
        p.Input1SepTranslateHex = _txtSepTrans.Text.Trim().ToUpperInvariant().PadLeft(2, '0');

        _fmt1.BindTo(p.WieInputFormat1);
        _fmt2.BindTo(p.WieInputFormat2);
        _fmt3.BindTo(p.WieInputFormat3);
    }
}

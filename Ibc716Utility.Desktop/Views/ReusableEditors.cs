using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Ibc716Utility.Models;

namespace Ibc716Utility.Desktop.Views;

/// <summary>Reusable Magstripe Output editor (`sertomag` &amp; `wiemagout`).</summary>
public sealed class MagOutputEditorView : UserControl
{
    private readonly RadioButton _rbTrack1, _rbTrack2;
    private readonly CheckBox _chkDataUp, _chkCStart, _chkF2F;

    public MagOutputEditorView(string title, string groupPrefix)
    {
        _rbTrack1 = UiKit.MakeRadio("Track 1 Emulation", $"{groupPrefix}_trk");
        _rbTrack2 = UiKit.MakeRadio("Track 2 Emulation", $"{groupPrefix}_trk");
        _chkDataUp = UiKit.MakeCheck("Data up with clock");
        _chkCStart = UiKit.MakeCheck("C start sentinel for Track 2 emulation");
        _chkF2F = UiKit.MakeCheck("F2F Output (v1.60+)");

        var body = new StackPanel { Spacing = 6 };
        body.Children.Add(_rbTrack1);
        body.Children.Add(_rbTrack2);
        body.Children.Add(_chkDataUp);
        body.Children.Add(_chkCStart);
        body.Children.Add(_chkF2F);

        var root = new StackPanel();
        root.Children.Add(UiKit.MakeTitle(title));
        root.Children.Add(UiKit.MakeCard("Magstripe Output Emulation Options", body, 460));
        Content = UiKit.WrapScrollPage(root);
    }

    public void BindFrom(MagOutputSettings m)
    {
        _rbTrack1.IsChecked = m.Track == 1;
        _rbTrack2.IsChecked = m.Track != 1;
        _chkDataUp.IsChecked = m.DataUpWithClock;
        _chkCStart.IsChecked = m.CStartSentinel;
        _chkF2F.IsChecked = m.F2FOutput;
    }

    public void BindTo(MagOutputSettings m)
    {
        m.Track = _rbTrack1.IsChecked == true ? 1 : 2;
        m.DataUpWithClock = _chkDataUp.IsChecked == true;
        m.CStartSentinel = _chkCStart.IsChecked == true;
        m.F2FOutput = _chkF2F.IsChecked == true;
    }
}

/// <summary>Reusable 3-mask x 5-row editor (`sermask` &amp; `wiemasking`).</summary>
public sealed class MaskTableEditorView : UserControl
{
    private sealed class SingleMaskCard
    {
        public Border Card { get; }
        private readonly NumericUpDown? _numInputLen;
        private readonly CheckBox[] _isConst = new CheckBox[5];
        private readonly NumericUpDown[] _start = new NumericUpDown[5];
        private readonly NumericUpDown[] _len = new NumericUpDown[5];
        private readonly TextBox[] _valHex = new TextBox[5];

        public SingleMaskCard(string title, bool showInputLength, string? note)
        {
            var grid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("75,85,124,124,110"),
                RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto,Auto,Auto")
            };

            AddCell(grid, UiKit.MakeLabel("Position", true), 0, 0);
            AddCell(grid, UiKit.MakeLabel("Constant", true), 1, 0);
            AddCell(grid, UiKit.MakeLabel("Start", true), 2, 0);
            AddCell(grid, UiKit.MakeLabel("Length", true), 3, 0);
            AddCell(grid, UiKit.MakeLabel("Value (hex)", true), 4, 0);

            for (int i = 0; i < 5; i++)
            {
                int r = i + 1;
                _isConst[i] = new CheckBox { VerticalAlignment = VerticalAlignment.Center };
                _start[i] = UiKit.MakeNum(0, 99, 0, 112);
                _len[i] = UiKit.MakeNum(0, 99, 0, 112);
                _valHex[i] = UiKit.MakeHexBox(2, "00", 84);

                AddCell(grid, UiKit.MakeLabel($"#{i + 1}"), 0, r);
                AddCell(grid, _isConst[i], 1, r);
                AddCell(grid, _start[i], 2, r);
                AddCell(grid, _len[i], 3, r);
                AddCell(grid, _valHex[i], 4, r);
            }

            var body = new StackPanel { Spacing = 8 };
            body.Children.Add(grid);

            if (showInputLength)
            {
                _numInputLen = UiKit.MakeNum(0, 99, 0, 112);
                var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
                row.Children.Add(UiKit.MakeLabel("Input Length:"));
                row.Children.Add(_numInputLen);
                body.Children.Add(row);
            }
            else if (!string.IsNullOrEmpty(note))
            {
                var lbl = UiKit.MakeLabel(note);
                lbl.Foreground = UiKit.TextMuted;
                body.Children.Add(lbl);
            }

            Card = UiKit.MakeCard(title, body, 560);
        }

        private static void AddCell(Grid g, Control c, int col, int row)
        {
            c.Margin = new Thickness(0, 3, 8, 3);
            Grid.SetColumn(c, col);
            Grid.SetRow(c, row);
            g.Children.Add(c);
        }

        public void BindFrom(MaskTable t)
        {
            if (_numInputLen is not null) _numInputLen.Value = Math.Clamp(t.InputLength, 0, 99);
            for (int i = 0; i < 5 && i < t.Rows.Length; i++)
            {
                _isConst[i].IsChecked = t.Rows[i].IsConstant;
                _start[i].Value = Math.Clamp(t.Rows[i].Start, 0, 99);
                _len[i].Value = Math.Clamp(t.Rows[i].Length, 0, 99);
                _valHex[i].Text = t.Rows[i].ConstantValueHex;
            }
        }

        public void BindTo(MaskTable t)
        {
            if (_numInputLen is not null) t.InputLength = (int)(_numInputLen.Value ?? 0);
            if (t.Rows.Length < 5) t.Rows = [new(), new(), new(), new(), new()];
            for (int i = 0; i < 5; i++)
            {
                t.Rows[i].IsConstant = _isConst[i].IsChecked == true;
                t.Rows[i].Start = (int)(_start[i].Value ?? 0);
                t.Rows[i].Length = (int)(_len[i].Value ?? 0);
                t.Rows[i].ConstantValueHex = (_valHex[i].Text ?? "").Trim().ToUpperInvariant().PadLeft(2, '0');
            }
        }
    }

    private readonly CheckBox? _chkMaskingOn;
    private readonly SingleMaskCard _m1, _m2, _m3;

    public MaskTableEditorView(string title, bool isSerialMask)
    {
        var root = new StackPanel();
        root.Children.Add(UiKit.MakeTitle(title));

        if (isSerialMask)
        {
            _chkMaskingOn = UiKit.MakeCheck("Masking On");
            root.Children.Add(UiKit.MakeCard("Special Functions", _chkMaskingOn, 560));
            _m1 = new SingleMaskCard("Mask # 1 (default)", false, null);
            _m2 = new SingleMaskCard("Mask # 2 (v1.7+)", true, null);
            _m3 = new SingleMaskCard("Mask # 3 (v1.7+)", true, null);
        }
        else
        {
            _m1 = new SingleMaskCard("Input Mask # 1", false, "Note: Mask # 1 is used for Wiegand input format # 1 and also for Magstripe input.");
            _m2 = new SingleMaskCard("Input Mask # 2", false, "Note: Mask # 2 is used for Wiegand input format # 2 only.");
            _m3 = new SingleMaskCard("Input Mask # 3 (v1.94+)", false, "Note: Mask # 3 is used for Wiegand input format # 3 only.");
        }

        root.Children.Add(_m1.Card);
        root.Children.Add(_m2.Card);
        root.Children.Add(_m3.Card);
        Content = UiKit.WrapScrollPage(root);
    }

    public void BindFrom(MaskTable m1, MaskTable m2, MaskTable m3, bool maskingOn = false)
    {
        if (_chkMaskingOn is not null) _chkMaskingOn.IsChecked = maskingOn;
        _m1.BindFrom(m1);
        _m2.BindFrom(m2);
        _m3.BindFrom(m3);
    }

    public bool BindTo(MaskTable m1, MaskTable m2, MaskTable m3)
    {
        _m1.BindTo(m1);
        _m2.BindTo(m2);
        _m3.BindTo(m3);
        return _chkMaskingOn?.IsChecked == true;
    }
}

/// <summary>Reusable Wiegand Output Options editor (`sertowie` &amp; `wietowie`).</summary>
public sealed class WiegandOutputEditorView : UserControl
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
    private readonly TextBlock _lblPreview;

    private static readonly string[] OrderItems = ["None", "Site", "ID", "Issue", "Constant"];

    public WiegandOutputEditorView(string title, string groupPrefix)
    {
        // 1. Extraction Parameters
        var gExt = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("165,124,124"),
            RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto")
        };
        Put(gExt, UiKit.MakeLabel("Field", true), 0, 0);
        Put(gExt, UiKit.MakeLabel("Start", true), 1, 0);
        Put(gExt, UiKit.MakeLabel("Length", true), 2, 0);

        _chkExtSite = UiKit.MakeCheck("Extract Site");
        _chkExtId = UiKit.MakeCheck("Extract ID");
        _chkExtIssue = UiKit.MakeCheck("Extract Issue Code");
        _numSiteStart = UiKit.MakeNum(0, 99); _numSiteLen = UiKit.MakeNum(0, 99);
        _numIdStart = UiKit.MakeNum(0, 99); _numIdLen = UiKit.MakeNum(0, 99);
        _numIssueStart = UiKit.MakeNum(0, 99); _numIssueLen = UiKit.MakeNum(0, 99);

        Put(gExt, _chkExtSite, 0, 1); Put(gExt, _numSiteStart, 1, 1); Put(gExt, _numSiteLen, 2, 1);
        Put(gExt, _chkExtId, 0, 2); Put(gExt, _numIdStart, 1, 2); Put(gExt, _numIdLen, 2, 2);
        Put(gExt, _chkExtIssue, 0, 3); Put(gExt, _numIssueStart, 1, 3); Put(gExt, _numIssueLen, 2, 3);

        // 2. Output Bit Formats
        var gBits = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("75,124,55"),
            RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto,Auto")
        };
        Put(gBits, UiKit.MakeLabel("Field", true), 0, 0);
        Put(gBits, UiKit.MakeLabel("# Bits", true), 1, 0);
        Put(gBits, UiKit.MakeLabel("LSB", true), 2, 0);

        _numSiteBits = UiKit.MakeNum(0, 64); _chkSiteLsb = new CheckBox();
        _numIdBits = UiKit.MakeNum(0, 64); _chkIdLsb = new CheckBox();
        _numIssueBits = UiKit.MakeNum(0, 64); _chkIssueLsb = new CheckBox();
        _numConstBits = UiKit.MakeNum(0, 64); _chkConstLsb = new CheckBox();

        Put(gBits, UiKit.MakeLabel("Site"), 0, 1); Put(gBits, _numSiteBits, 1, 1); Put(gBits, _chkSiteLsb, 2, 1);
        Put(gBits, UiKit.MakeLabel("ID"), 0, 2); Put(gBits, _numIdBits, 1, 2); Put(gBits, _chkIdLsb, 2, 2);
        Put(gBits, UiKit.MakeLabel("Issue"), 0, 3); Put(gBits, _numIssueBits, 1, 3); Put(gBits, _chkIssueLsb, 2, 3);
        Put(gBits, UiKit.MakeLabel("Const"), 0, 4); Put(gBits, _numConstBits, 1, 4); Put(gBits, _chkConstLsb, 2, 4);

        var row1 = new WrapPanel();
        row1.Children.Add(UiKit.MakeCard("Extraction Parameters (after masking)", gExt, 445));
        row1.Children.Add(UiKit.MakeCard("Output Bit Formats", gBits, 290));

        // 3. Field Overrides
        var gOver = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("185,125"),
            RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto")
        };
        _chkOverSite = UiKit.MakeCheck("Override Site"); _txtOverSite = UiKit.MakeHexBox(4, "0000", 105);
        _chkOverId = UiKit.MakeCheck("Override ID"); _txtOverId = UiKit.MakeHexBox(4, "0000", 105);
        _chkOverIssue = UiKit.MakeCheck("Override Issue"); _txtOverIssue = UiKit.MakeHexBox(4, "0000", 105);
        _txtConstVal = UiKit.MakeHexBox(4, "0000", 105);

        Put(gOver, _chkOverSite, 0, 0); Put(gOver, _txtOverSite, 1, 0);
        Put(gOver, _chkOverId, 0, 1); Put(gOver, _txtOverId, 1, 1);
        Put(gOver, _chkOverIssue, 0, 2); Put(gOver, _txtOverIssue, 1, 2);
        Put(gOver, UiKit.MakeLabel("Constant Value (hex):"), 0, 3); Put(gOver, _txtConstVal, 1, 3);

        // 4. Output Order
        var gOrd = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("75,165"),
            RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto,Auto")
        };
        for (int i = 0; i < 4; i++)
        {
            Put(gOrd, UiKit.MakeLabel($"Field {i + 1}:"), 0, i);
            _cmbOrder[i] = new ComboBox { Width = 148, ItemsSource = OrderItems, SelectedIndex = 0, CornerRadius = new CornerRadius(0) };
            _cmbOrder[i].SelectionChanged += (_, _) => UpdatePreview();
            Put(gOrd, _cmbOrder[i], 1, i);
        }
        _lblPreview = UiKit.MakeLabel("Format:", true);
        _lblPreview.Foreground = UiKit.PrimaryAccent;
        Grid.SetColumnSpan(_lblPreview, 2);
        Put(gOrd, _lblPreview, 0, 4);

        var row2 = new WrapPanel();
        row2.Children.Add(UiKit.MakeCard("Field Overrides and Constant Value (hex)", gOver, 445));
        row2.Children.Add(UiKit.MakeCard("Output Order Format", gOrd, 290));

        // 5. Parity Selection & Masks
        var parStack = new StackPanel { Spacing = 8 };
        _rbParNone = UiKit.MakeRadio("None", $"{groupPrefix}_pm");
        _rbParStd = UiKit.MakeRadio("Standard", $"{groupPrefix}_pm");
        _rbParMask = UiKit.MakeRadio("Mask", $"{groupPrefix}_pm");
        var pmRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
        pmRow.Children.Add(_rbParNone); pmRow.Children.Add(_rbParStd); pmRow.Children.Add(_rbParMask);
        parStack.Children.Add(pmRow);

        _numLeftParBits = UiKit.MakeNum(0, 64, 12);
        _numRightParBits = UiKit.MakeNum(0, 64, 12);
        _rbLeftEven = UiKit.MakeRadio("Even", $"{groupPrefix}_lp");
        _rbLeftOdd = UiKit.MakeRadio("Odd", $"{groupPrefix}_lp");
        _rbRightEven = UiKit.MakeRadio("Even", $"{groupPrefix}_rp");
        _rbRightOdd = UiKit.MakeRadio("Odd", $"{groupPrefix}_rp");
        _txtLeftMask = UiKit.MakeHexBox(16, "0000000000000000", 215);
        _txtRightMask = UiKit.MakeHexBox(16, "0000000000000000", 215);

        var gPar = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("95,124,155,125,225"),
            RowDefinitions = new RowDefinitions("Auto,Auto")
        };
        var lpRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        lpRow.Children.Add(_rbLeftEven); lpRow.Children.Add(_rbLeftOdd);
        var rpRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        rpRow.Children.Add(_rbRightEven); rpRow.Children.Add(_rbRightOdd);

        Put(gPar, UiKit.MakeLabel("Left Bits:"), 0, 0); Put(gPar, _numLeftParBits, 1, 0); Put(gPar, lpRow, 2, 0); Put(gPar, UiKit.MakeLabel("Left Mask (hex):"), 3, 0); Put(gPar, _txtLeftMask, 4, 0);
        Put(gPar, UiKit.MakeLabel("Right Bits:"), 0, 1); Put(gPar, _numRightParBits, 1, 1); Put(gPar, rpRow, 2, 1); Put(gPar, UiKit.MakeLabel("Right Mask (hex):"), 3, 1); Put(gPar, _txtRightMask, 4, 1);
        parStack.Children.Add(gPar);

        foreach (var n in new[] { _numSiteBits, _numIdBits, _numIssueBits, _numConstBits })
            n.ValueChanged += (_, _) => UpdatePreview();
        _rbParNone.IsCheckedChanged += (_, _) => UpdatePreview();
        _rbParStd.IsCheckedChanged += (_, _) => UpdatePreview();
        _rbParMask.IsCheckedChanged += (_, _) => UpdatePreview();

        var root = new StackPanel();
        root.Children.Add(UiKit.MakeTitle(title));
        root.Children.Add(row1);
        root.Children.Add(row2);
        root.Children.Add(UiKit.MakeCard("Parity Selection & Masks", parStack, 747));
        Content = UiKit.WrapScrollPage(root);
    }

    private static void Put(Grid g, Control c, int col, int row)
    {
        c.Margin = new Thickness(0, 3, 8, 3);
        Grid.SetColumn(c, col);
        Grid.SetRow(c, row);
        g.Children.Add(c);
    }

    private void UpdatePreview()
    {
        var tmp = new WiegandOutputSettings();
        BindTo(tmp);
        _lblPreview.Text = $"Format: {tmp.FormatSummary()}";
    }

    public void BindFrom(WiegandOutputSettings w)
    {
        _chkExtSite.IsChecked = w.ExtractSite; _chkExtId.IsChecked = w.ExtractId; _chkExtIssue.IsChecked = w.ExtractIssue;
        _numSiteStart.Value = Math.Clamp(w.SiteStart, 0, 99); _numSiteLen.Value = Math.Clamp(w.SiteLen, 0, 99);
        _numIdStart.Value = Math.Clamp(w.IdStart, 0, 99); _numIdLen.Value = Math.Clamp(w.IdLen, 0, 99);
        _numIssueStart.Value = Math.Clamp(w.IssueStart, 0, 99); _numIssueLen.Value = Math.Clamp(w.IssueLen, 0, 99);

        _numSiteBits.Value = Math.Clamp(w.SiteBits, 0, 64); _numIdBits.Value = Math.Clamp(w.IdBits, 0, 64);
        _numIssueBits.Value = Math.Clamp(w.IssueBits, 0, 64); _numConstBits.Value = Math.Clamp(w.ConstBits, 0, 64);
        _chkSiteLsb.IsChecked = w.SiteLsb; _chkIdLsb.IsChecked = w.IdLsb; _chkIssueLsb.IsChecked = w.IssueLsb; _chkConstLsb.IsChecked = w.ConstLsb;

        _chkOverSite.IsChecked = w.OverrideSite; _chkOverId.IsChecked = w.OverrideId; _chkOverIssue.IsChecked = w.OverrideIssue;
        _txtOverSite.Text = w.SiteOverrideHex; _txtOverId.Text = w.IdOverrideHex; _txtOverIssue.Text = w.IssueOverrideHex; _txtConstVal.Text = w.ConstValueHex;

        _rbParNone.IsChecked = w.ParityMode == 0; _rbParStd.IsChecked = w.ParityMode == 1; _rbParMask.IsChecked = w.ParityMode == 2;
        _numLeftParBits.Value = Math.Clamp(w.LeftParityBits, 0, 64); _numRightParBits.Value = Math.Clamp(w.RightParityBits, 0, 64);
        _rbLeftEven.IsChecked = w.LeftParityType == 0; _rbLeftOdd.IsChecked = w.LeftParityType != 0;
        _rbRightOdd.IsChecked = w.RightParityType == 0; _rbRightEven.IsChecked = w.RightParityType != 0;
        _txtLeftMask.Text = w.LeftParityMaskHex; _txtRightMask.Text = w.RightParityMaskHex;

        _cmbOrder[0].SelectedIndex = Math.Clamp(w.FieldOrder1, 0, 4);
        _cmbOrder[1].SelectedIndex = Math.Clamp(w.FieldOrder2, 0, 4);
        _cmbOrder[2].SelectedIndex = Math.Clamp(w.FieldOrder3, 0, 4);
        _cmbOrder[3].SelectedIndex = Math.Clamp(w.FieldOrder4, 0, 4);
        UpdatePreview();
    }

    public void BindTo(WiegandOutputSettings w)
    {
        w.ExtractSite = _chkExtSite.IsChecked == true; w.ExtractId = _chkExtId.IsChecked == true; w.ExtractIssue = _chkExtIssue.IsChecked == true;
        w.SiteStart = (int)(_numSiteStart.Value ?? 0); w.SiteLen = (int)(_numSiteLen.Value ?? 0);
        w.IdStart = (int)(_numIdStart.Value ?? 0); w.IdLen = (int)(_numIdLen.Value ?? 0);
        w.IssueStart = (int)(_numIssueStart.Value ?? 0); w.IssueLen = (int)(_numIssueLen.Value ?? 0);

        w.SiteBits = (int)(_numSiteBits.Value ?? 0); w.IdBits = (int)(_numIdBits.Value ?? 0);
        w.IssueBits = (int)(_numIssueBits.Value ?? 0); w.ConstBits = (int)(_numConstBits.Value ?? 0);
        w.SiteLsb = _chkSiteLsb.IsChecked == true; w.IdLsb = _chkIdLsb.IsChecked == true;
        w.IssueLsb = _chkIssueLsb.IsChecked == true; w.ConstLsb = _chkConstLsb.IsChecked == true;

        w.OverrideSite = _chkOverSite.IsChecked == true; w.OverrideId = _chkOverId.IsChecked == true; w.OverrideIssue = _chkOverIssue.IsChecked == true;
        w.SiteOverrideHex = (_txtOverSite.Text ?? "").Trim().ToUpperInvariant().PadLeft(4, '0');
        w.IdOverrideHex = (_txtOverId.Text ?? "").Trim().ToUpperInvariant().PadLeft(4, '0');
        w.IssueOverrideHex = (_txtOverIssue.Text ?? "").Trim().ToUpperInvariant().PadLeft(4, '0');
        w.ConstValueHex = (_txtConstVal.Text ?? "").Trim().ToUpperInvariant().PadLeft(4, '0');

        w.ParityMode = _rbParNone.IsChecked == true ? 0 : _rbParMask.IsChecked == true ? 2 : 1;
        w.LeftParityBits = (int)(_numLeftParBits.Value ?? 0); w.RightParityBits = (int)(_numRightParBits.Value ?? 0);
        w.LeftParityType = _rbLeftEven.IsChecked == true ? 0 : 1;
        w.RightParityType = _rbRightOdd.IsChecked == true ? 0 : 1;
        w.LeftParityMaskHex = (_txtLeftMask.Text ?? "").Trim().ToUpperInvariant().PadLeft(16, '0');
        w.RightParityMaskHex = (_txtRightMask.Text ?? "").Trim().ToUpperInvariant().PadLeft(16, '0');

        w.FieldOrder1 = Math.Max(0, _cmbOrder[0].SelectedIndex);
        w.FieldOrder2 = Math.Max(0, _cmbOrder[1].SelectedIndex);
        w.FieldOrder3 = Math.Max(0, _cmbOrder[2].SelectedIndex);
        w.FieldOrder4 = Math.Max(0, _cmbOrder[3].SelectedIndex);
    }
}

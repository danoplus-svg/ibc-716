using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Ibc716Utility.Models;

namespace Ibc716Utility.Desktop.Views;

/// <summary>Serial Input &amp; Output General Settings (`serial`).</summary>
public sealed class SerialGeneralView : UserControl, IProfileView
{
    private readonly RadioButton[] _rbBauds, _rbConv;
    private readonly RadioButton _rb7E, _rb7O, _rb8N;
    private readonly TextBox _txtIn, _txtOut1, _txtOut2;
    private readonly CheckBox _chkBeep, _chkIgnoreLf;

    private static readonly int[] BaudRates = [1200, 2400, 4800, 9600, 19200, 38400, 57600, 115200];
    private static readonly (int Code, string Label)[] ConvTypes =
    [
        (0, "No Conversion"), (1, "Mag Emulation"), (2, "Wand Emulation"), (3, "Wiegand"),
        (4, "Alpha Wiegand"), (5, "Aba Wiegand"), (6, "Serial (v1.8+)"), (7, "Bit Simulation (v1.99+)")
    ];

    public SerialGeneralView()
    {
        var baudWrap = new WrapPanel { MaxWidth = 285 };
        _rbBauds = BaudRates.Select(b =>
        {
            var rb = UiKit.MakeRadio(b.ToString(), "ser_baud");
            rb.Tag = b;
            rb.Width = 88;
            baudWrap.Children.Add(rb);
            return rb;
        }).ToArray();

        _rb7E = UiKit.MakeRadio("7 Even", "ser_par");
        _rb7O = UiKit.MakeRadio("7 Odd", "ser_par");
        _rb8N = UiKit.MakeRadio("8 None", "ser_par");
        var parBody = new StackPanel { Spacing = 4 };
        parBody.Children.Add(_rb7E); parBody.Children.Add(_rb7O); parBody.Children.Add(_rb8N);

        _txtIn = UiKit.MakeHexBox(2, "0D", 80);
        _txtOut1 = UiKit.MakeHexBox(2, "0D", 80);
        _txtOut2 = UiKit.MakeHexBox(2, "00", 80);
        var gTerm = new Grid { ColumnDefinitions = new ColumnDefinitions("140,96"), RowDefinitions = new RowDefinitions("Auto,Auto,Auto") };
        Put(gTerm, UiKit.MakeLabel("Input Terminator:"), 0, 0); Put(gTerm, _txtIn, 1, 0);
        Put(gTerm, UiKit.MakeLabel("Output Term (1):"), 0, 1); Put(gTerm, _txtOut1, 1, 1);
        Put(gTerm, UiKit.MakeLabel("Output Term (2):"), 0, 2); Put(gTerm, _txtOut2, 1, 2);

        var row1 = new WrapPanel();
        row1.Children.Add(UiKit.MakeCard("Converter Baud Rate", baudWrap, 305));
        row1.Children.Add(UiKit.MakeCard("Data Bits / Parity", parBody, 150));
        row1.Children.Add(UiKit.MakeCard("Input / Output Terminators (hex)", gTerm, 265));

        var convWrap = new WrapPanel { MaxWidth = 420 };
        _rbConv = ConvTypes.Select(ct =>
        {
            var rb = UiKit.MakeRadio(ct.Label, "ser_conv");
            rb.Tag = ct.Code;
            rb.Width = 200;
            convWrap.Children.Add(rb);
            return rb;
        }).ToArray();

        _chkBeep = UiKit.MakeCheck("Beep on a good conversion");
        _chkIgnoreLf = UiKit.MakeCheck("Ignore Linefeeds on input (v1.8+)");
        var specBody = new StackPanel { Spacing = 8 };
        specBody.Children.Add(_chkBeep); specBody.Children.Add(_chkIgnoreLf);

        var row2 = new WrapPanel();
        row2.Children.Add(UiKit.MakeCard("Serial Input Conversion Type", convWrap, 445));
        row2.Children.Add(UiKit.MakeCard("Special Functions", specBody, 290));

        var note = UiKit.MakeLabel("Note: Serial settings, except the \"input conversion type\", will not take effect until the 716 is restarted.");
        note.Foreground = UiKit.TextMuted;

        var root = new StackPanel();
        root.Children.Add(UiKit.MakeTitle("Serial Input and Output General Settings"));
        root.Children.Add(row1);
        root.Children.Add(row2);
        root.Children.Add(note);
        Content = UiKit.WrapScrollPage(root);
    }

    private static void Put(Grid g, Control c, int col, int row)
    {
        c.Margin = new Thickness(0, 3, 6, 3);
        Grid.SetColumn(c, col); Grid.SetRow(c, row); g.Children.Add(c);
    }

    public void LoadFromProfile(DeviceProfile p)
    {
        foreach (var rb in _rbBauds) rb.IsChecked = (int)rb.Tag! == p.BaudRate;
        if (!_rbBauds.Any(r => r.IsChecked == true)) _rbBauds[3].IsChecked = true;
        _rb7E.IsChecked = p.Parity == 0; _rb7O.IsChecked = p.Parity == 1; _rb8N.IsChecked = p.Parity == 2;
        _txtIn.Text = p.InputTerminatorHex; _txtOut1.Text = p.OutputTerminator1Hex; _txtOut2.Text = p.OutputTerminator2Hex;
        _chkBeep.IsChecked = p.SerialGoodBeep; _chkIgnoreLf.IsChecked = p.IgnoreLinefeeds;
        foreach (var rb in _rbConv) rb.IsChecked = (int)rb.Tag! == p.SerialConvType;
        if (!_rbConv.Any(r => r.IsChecked == true)) _rbConv[1].IsChecked = true;
    }

    public void SaveToProfile(DeviceProfile p)
    {
        p.BaudRate = (int)(_rbBauds.FirstOrDefault(r => r.IsChecked == true)?.Tag ?? 9600);
        p.Parity = _rb7E.IsChecked == true ? 0 : _rb7O.IsChecked == true ? 1 : 2;
        p.InputTerminatorHex = (_txtIn.Text ?? "").Trim().ToUpperInvariant();
        p.OutputTerminator1Hex = (_txtOut1.Text ?? "").Trim().ToUpperInvariant();
        p.OutputTerminator2Hex = (_txtOut2.Text ?? "").Trim().ToUpperInvariant();
        p.SerialGoodBeep = _chkBeep.IsChecked == true;
        p.IgnoreLinefeeds = _chkIgnoreLf.IsChecked == true;
        p.SerialConvType = (int)(_rbConv.FirstOrDefault(r => r.IsChecked == true)?.Tag ?? 1);
    }
}

/// <summary>Wiegand &amp; Magstripe Input General Settings (`wiesetup`).</summary>
public sealed class WieSetupView : UserControl, IProfileView
{
    private readonly RadioButton[] _rbIn, _rbOut, _rbDump;
    private readonly CheckBox _chkBeep, _chkMask, _chkPar26, _chkZero;

    public WieSetupView()
    {
        (int, string)[] ins = [(1, "Wiegand"), (2, "Magstripe"), (3, "Alpha Wie"), (4, "Wieaba"), (5, "Wiegand and Magstripe")];
        (int, string)[] outs = [(1, "Mag Emulation"), (2, "Wand Emulation"), (3, "Serial"), (4, "Serial Dump"), (5, "Wiegand"), (7, "Aba Wiegand (wieaba)"), (8, "Alpha Wiegand")];
        (int, string)[] dumps =
        [
            (0, "Mode 0  (1 char for each bit)"),
            (1, "Mode 1  (8 bits/char)"),
            (2, "Mode 2  (8 bits/char with preceding bit count)"),
            (3, "Mode 3  (hex, ignore leading zeroes)"),
            (4, "Mode 4  (hex, include leading zeroes)"),
            (5, "Mode 5  (8 bits/char, bit count, 8 chars always)"),
            (6, "Mode 6  (8 bits/char, bit count, 16 chars always)")
        ];

        var inStack = new StackPanel { Spacing = 4 };
        _rbIn = ins.Select(x => { var rb = UiKit.MakeRadio(x.Item2, "wie_in"); rb.Tag = x.Item1; inStack.Children.Add(rb); return rb; }).ToArray();

        var outStack = new StackPanel { Spacing = 4 };
        _rbOut = outs.Select(x => { var rb = UiKit.MakeRadio(x.Item2, "wie_out"); rb.Tag = x.Item1; outStack.Children.Add(rb); return rb; }).ToArray();

        _chkBeep = UiKit.MakeCheck("Beep on a good conversion");
        _chkMask = UiKit.MakeCheck("Masking On");
        _chkPar26 = UiKit.MakeCheck("26 bit Wiegand input parity check");
        _chkZero = UiKit.MakeCheck("Zero Suppression (v1.94+)");
        var specStack = new StackPanel { Spacing = 6 };
        specStack.Children.Add(_chkBeep); specStack.Children.Add(_chkMask); specStack.Children.Add(_chkPar26); specStack.Children.Add(_chkZero);

        var row1 = new WrapPanel();
        row1.Children.Add(UiKit.MakeCard("Input Type", inStack, 220));
        row1.Children.Add(UiKit.MakeCard("Output Conversion Type", outStack, 225));
        row1.Children.Add(UiKit.MakeCard("Special Functions", specStack, 275));

        var dumpStack = new StackPanel { Spacing = 4 };
        _rbDump = dumps.Select(x => { var rb = UiKit.MakeRadio(x.Item2, "wie_dump"); rb.Tag = x.Item1; dumpStack.Children.Add(rb); return rb; }).ToArray();

        var root = new StackPanel();
        root.Children.Add(UiKit.MakeTitle("Wiegand and Magstripe Input General Settings"));
        root.Children.Add(row1);
        root.Children.Add(UiKit.MakeCard("Dump Mode Options (v1.81+)", dumpStack, 744));
        Content = UiKit.WrapScrollPage(root);
    }

    public void LoadFromProfile(DeviceProfile p)
    {
        foreach (var rb in _rbIn) rb.IsChecked = (int)rb.Tag! == p.Input1Type;
        if (!_rbIn.Any(r => r.IsChecked == true)) _rbIn[0].IsChecked = true;
        foreach (var rb in _rbOut) rb.IsChecked = (int)rb.Tag! == p.Input1ConvType;
        if (!_rbOut.Any(r => r.IsChecked == true)) _rbOut[2].IsChecked = true;
        foreach (var rb in _rbDump) rb.IsChecked = (int)rb.Tag! == p.DumpModeStyle;
        if (!_rbDump.Any(r => r.IsChecked == true)) _rbDump[0].IsChecked = true;
        _chkBeep.IsChecked = p.Input1GoodBeep; _chkMask.IsChecked = p.Input1MaskingOn;
        _chkPar26.IsChecked = p.Input1ParityCheck26; _chkZero.IsChecked = p.ZeroSuppression;
    }

    public void SaveToProfile(DeviceProfile p)
    {
        p.Input1Type = (int)(_rbIn.FirstOrDefault(r => r.IsChecked == true)?.Tag ?? 5);
        p.Input1ConvType = (int)(_rbOut.FirstOrDefault(r => r.IsChecked == true)?.Tag ?? 3);
        p.DumpModeStyle = (int)(_rbDump.FirstOrDefault(r => r.IsChecked == true)?.Tag ?? 0);
        p.Input1GoodBeep = _chkBeep.IsChecked == true; p.Input1MaskingOn = _chkMask.IsChecked == true;
        p.Input1ParityCheck26 = _chkPar26.IsChecked == true; p.ZeroSuppression = _chkZero.IsChecked == true;
    }
}

/// <summary>Wiegand &amp; Magstripe Input Options (`wiemaginput`) with Highpower Card Format preset pulldown on Format #1.</summary>
public sealed class WieMagInputView : UserControl, IProfileView
{
    private sealed class WieFormatCard
    {
        public Border Card { get; }
        private readonly NumericUpDown _total, _sStart, _sLen, _sChars, _iStart, _iLen, _iChars, _isStart, _isLen, _isChars;
        private readonly CheckBox _sLsb, _iLsb, _isLsb;
        private readonly ComboBox? _cmbPreset;
        private bool _suppressPreset;

        public WieFormatCard(string title, bool includePreset = false)
        {
            var g = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("100,124,124,124,60"),
                RowDefinitions = new RowDefinitions(includePreset ? "Auto,Auto,Auto,Auto,Auto,Auto" : "Auto,Auto,Auto,Auto,Auto")
            };

            _total = UiKit.MakeNum(0, 250);
            Put(g, UiKit.MakeLabel("Total Bits:", true), 0, 0); Put(g, _total, 1, 0);

            Put(g, UiKit.MakeLabel("Field", true), 0, 1);
            Put(g, UiKit.MakeLabel("Start", true), 1, 1);
            Put(g, UiKit.MakeLabel("Length", true), 2, 1);
            Put(g, UiKit.MakeLabel("Chars", true), 3, 1);
            Put(g, UiKit.MakeLabel("LSB", true), 4, 1);

            _sStart = UiKit.MakeNum(0, 250); _sLen = UiKit.MakeNum(0, 64); _sChars = UiKit.MakeNum(0, 20); _sLsb = new CheckBox();
            _iStart = UiKit.MakeNum(0, 250); _iLen = UiKit.MakeNum(0, 64); _iChars = UiKit.MakeNum(0, 20); _iLsb = new CheckBox();
            _isStart = UiKit.MakeNum(0, 250); _isLen = UiKit.MakeNum(0, 64); _isChars = UiKit.MakeNum(0, 20); _isLsb = new CheckBox();

            Put(g, UiKit.MakeLabel("Site"), 0, 2); Put(g, _sStart, 1, 2); Put(g, _sLen, 2, 2); Put(g, _sChars, 3, 2); Put(g, _sLsb, 4, 2);
            Put(g, UiKit.MakeLabel("ID"), 0, 3); Put(g, _iStart, 1, 3); Put(g, _iLen, 2, 3); Put(g, _iChars, 3, 3); Put(g, _iLsb, 4, 3);
            Put(g, UiKit.MakeLabel("Issue"), 0, 4); Put(g, _isStart, 1, 4); Put(g, _isLen, 2, 4); Put(g, _isChars, 3, 4); Put(g, _isLsb, 4, 4);

            if (includePreset)
            {
                _cmbPreset = new ComboBox
                {
                    Width = 400,
                    ItemsSource = CardFormatPresets.All,
                    SelectedIndex = 0,
                    CornerRadius = new CornerRadius(0)
                };
                _cmbPreset.SelectionChanged += (_, _) =>
                {
                    if (_suppressPreset || _cmbPreset.SelectedItem is not CardFormatPreset p) return;
                    _total.Value = Math.Clamp(p.TotalBits, 0, 250);
                    _sStart.Value = Math.Clamp(p.SiteStart, 0, 250);
                    _sLen.Value = Math.Clamp(p.SiteLen, 0, 64);
                    _iStart.Value = Math.Clamp(p.IdStart, 0, 250);
                    _iLen.Value = Math.Clamp(p.IdLen, 0, 64);
                };
                Grid.SetColumnSpan(_cmbPreset, 4);
                Put(g, UiKit.MakeLabel("Card Format:", true), 0, 5);
                Put(g, _cmbPreset, 1, 5);
            }

            Card = UiKit.MakeCard(title, g, 575);
        }

        private static void Put(Grid g, Control c, int col, int row)
        {
            c.Margin = new Thickness(0, 3, 8, 3);
            Grid.SetColumn(c, col); Grid.SetRow(c, row); g.Children.Add(c);
        }

        public void BindFrom(WiegandInputFormat f)
        {
            _suppressPreset = true;
            try
            {
                _total.Value = Math.Clamp(f.TotalBits, 0, 250);
                _sStart.Value = Math.Clamp(f.SiteStart, 0, 250); _sLen.Value = Math.Clamp(f.SiteLen, 0, 64); _sChars.Value = Math.Clamp(f.SiteChars, 0, 20); _sLsb.IsChecked = f.SiteLsb;
                _iStart.Value = Math.Clamp(f.IdStart, 0, 250); _iLen.Value = Math.Clamp(f.IdLen, 0, 64); _iChars.Value = Math.Clamp(f.IdChars, 0, 20); _iLsb.IsChecked = f.IdLsb;
                _isStart.Value = Math.Clamp(f.IssueStart, 0, 250); _isLen.Value = Math.Clamp(f.IssueLen, 0, 64); _isChars.Value = Math.Clamp(f.IssueChars, 0, 20); _isLsb.IsChecked = f.IssueLsb;
                if (_cmbPreset is not null) _cmbPreset.SelectedIndex = 0;
            }
            finally { _suppressPreset = false; }
        }

        public void BindTo(WiegandInputFormat f)
        {
            f.TotalBits = (int)(_total.Value ?? 0);
            f.SiteStart = (int)(_sStart.Value ?? 0); f.SiteLen = (int)(_sLen.Value ?? 0); f.SiteChars = (int)(_sChars.Value ?? 0); f.SiteLsb = _sLsb.IsChecked == true;
            f.IdStart = (int)(_iStart.Value ?? 0); f.IdLen = (int)(_iLen.Value ?? 0); f.IdChars = (int)(_iChars.Value ?? 0); f.IdLsb = _iLsb.IsChecked == true;
            f.IssueStart = (int)(_isStart.Value ?? 0); f.IssueLen = (int)(_isLen.Value ?? 0); f.IssueChars = (int)(_isChars.Value ?? 0); f.IssueLsb = _isLsb.IsChecked == true;
        }
    }

    private readonly RadioButton _rbT1, _rbT2;
    private readonly CheckBox _chkCStart, _chkAlpha, _chkStStop, _chkLrc, _chkDir;
    private readonly NumericUpDown _numLen;
    private readonly TextBox _txtSep;
    private readonly WieFormatCard _f1, _f2, _f3;

    public WieMagInputView()
    {
        _rbT1 = UiKit.MakeRadio("Track 1 set", "mag_in_trk");
        _rbT2 = UiKit.MakeRadio("Track 2 set", "mag_in_trk");
        _chkCStart = UiKit.MakeCheck("C Start");
        _chkAlpha = UiKit.MakeCheck("Alpha delete");
        _chkStStop = UiKit.MakeCheck("Include Start/Stop (serial output only)");
        _chkLrc = UiKit.MakeCheck("Include LRC (serial output only)");
        _chkDir = UiKit.MakeCheck("Direction indicator (serial output only)");
        _numLen = UiKit.MakeNum(0, 99, 0, 112);
        _txtSep = UiKit.MakeHexBox(2, "00", 80);

        var gMag = new Grid { ColumnDefinitions = new ColumnDefinitions("190,340"), RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto,Auto") };
        Put(gMag, _rbT1, 0, 0); Put(gMag, _chkStStop, 1, 0);
        Put(gMag, _rbT2, 0, 1); Put(gMag, _chkLrc, 1, 1);
        Put(gMag, _chkCStart, 0, 2); Put(gMag, _chkDir, 1, 2);
        Put(gMag, _chkAlpha, 0, 3);

        var lenRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 6, 0, 0) };
        lenRow.Children.Add(UiKit.MakeLabel("Length:")); lenRow.Children.Add(_numLen);
        lenRow.Children.Add(UiKit.MakeLabel("  Sep translate (hex):")); lenRow.Children.Add(_txtSep);
        Grid.SetColumnSpan(lenRow, 2);
        Put(gMag, lenRow, 0, 4);

        _f1 = new WieFormatCard("Wiegand Input - Format # 1", includePreset: true);
        _f2 = new WieFormatCard("Wiegand Input - Format # 2");
        _f3 = new WieFormatCard("Wiegand Input - Format # 3 (v1.94+)");

        var root = new StackPanel();
        root.Children.Add(UiKit.MakeTitle("Wiegand and Magstripe Input Options"));
        root.Children.Add(UiKit.MakeCard("Magstripe Input Options", gMag, 575));
        root.Children.Add(_f1.Card);
        root.Children.Add(_f2.Card);
        root.Children.Add(_f3.Card);
        Content = UiKit.WrapScrollPage(root);
    }

    private static void Put(Grid g, Control c, int col, int row)
    {
        c.Margin = new Thickness(0, 2, 8, 2);
        Grid.SetColumn(c, col); Grid.SetRow(c, row); g.Children.Add(c);
    }

    public void LoadFromProfile(DeviceProfile p)
    {
        _rbT1.IsChecked = p.Input1MagTrack == 1; _rbT2.IsChecked = p.Input1MagTrack != 1;
        _chkCStart.IsChecked = p.Input1MagCStart; _chkAlpha.IsChecked = p.Input1MagAlphaDelete;
        _chkStStop.IsChecked = p.Input1MagIncludeStartStop; _chkLrc.IsChecked = p.Input1MagIncludeLrc; _chkDir.IsChecked = p.Input1MagDirectionIndicator;
        _numLen.Value = Math.Clamp(p.Input1MagLength, 0, 99); _txtSep.Text = p.Input1SepTranslateHex;
        _f1.BindFrom(p.WieInputFormat1); _f2.BindFrom(p.WieInputFormat2); _f3.BindFrom(p.WieInputFormat3);
    }

    public void SaveToProfile(DeviceProfile p)
    {
        p.Input1MagTrack = _rbT1.IsChecked == true ? 1 : 2;
        p.Input1MagCStart = _chkCStart.IsChecked == true; p.Input1MagAlphaDelete = _chkAlpha.IsChecked == true;
        p.Input1MagIncludeStartStop = _chkStStop.IsChecked == true; p.Input1MagIncludeLrc = _chkLrc.IsChecked == true; p.Input1MagDirectionIndicator = _chkDir.IsChecked == true;
        p.Input1MagLength = (int)(_numLen.Value ?? 0); p.Input1SepTranslateHex = (_txtSep.Text ?? "").Trim().ToUpperInvariant().PadLeft(2, '0');
        _f1.BindTo(p.WieInputFormat1); _f2.BindTo(p.WieInputFormat2); _f3.BindTo(p.WieInputFormat3);
    }
}

public sealed class SerialMaskView : UserControl, IProfileView
{
    private readonly MaskTableEditorView _ed = new("Serial Input Masking", true);
    public SerialMaskView() => Content = _ed;
    public void LoadFromProfile(DeviceProfile p) => _ed.BindFrom(p.SerialMask1, p.SerialMask2, p.SerialMask3, p.SerialMaskingOn);
    public void SaveToProfile(DeviceProfile p) => p.SerialMaskingOn = _ed.BindTo(p.SerialMask1, p.SerialMask2, p.SerialMask3);
}

public sealed class SerialToWiegandView : UserControl, IProfileView
{
    private readonly WiegandOutputEditorView _ed = new("Serial Input to Wiegand Output Options", "s2w");
    public SerialToWiegandView() => Content = _ed;
    public void LoadFromProfile(DeviceProfile p) => _ed.BindFrom(p.SerialToWiegand);
    public void SaveToProfile(DeviceProfile p) => _ed.BindTo(p.SerialToWiegand);
}

public sealed class SerialToMagView : UserControl, IProfileView
{
    private readonly MagOutputEditorView _ed = new("Serial Input to Magstripe Output Options", "s2m");
    public SerialToMagView() => Content = _ed;
    public void LoadFromProfile(DeviceProfile p) => _ed.BindFrom(p.SerialToMag);
    public void SaveToProfile(DeviceProfile p) => _ed.BindTo(p.SerialToMag);
}

public sealed class WieMaskingView : UserControl, IProfileView
{
    private readonly MaskTableEditorView _ed = new("Wiegand and Magstripe Input Masking", false);
    public WieMaskingView() => Content = _ed;
    public void LoadFromProfile(DeviceProfile p) => _ed.BindFrom(p.Input1Mask1, p.Input1Mask2, p.Input1Mask3);
    public void SaveToProfile(DeviceProfile p) => _ed.BindTo(p.Input1Mask1, p.Input1Mask2, p.Input1Mask3);
}

public sealed class WieToWieView : UserControl, IProfileView
{
    private readonly WiegandOutputEditorView _ed = new("Wiegand and Magstripe Input to Wiegand Output Options", "w2w");
    public WieToWieView() => Content = _ed;
    public void LoadFromProfile(DeviceProfile p) => _ed.BindFrom(p.Input1ToWiegand);
    public void SaveToProfile(DeviceProfile p) => _ed.BindTo(p.Input1ToWiegand);
}

public sealed class WieMagOutView : UserControl, IProfileView
{
    private readonly MagOutputEditorView _ed = new("Wiegand and Magstripe Input to Magstripe Output Options", "w2m");
    public WieMagOutView() => Content = _ed;
    public void LoadFromProfile(DeviceProfile p) => _ed.BindFrom(p.Input1ToMag);
    public void SaveToProfile(DeviceProfile p) => _ed.BindTo(p.Input1ToMag);
}

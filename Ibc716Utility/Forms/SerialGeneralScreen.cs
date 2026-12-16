using Ibc716Utility.Models;

namespace Ibc716Utility.Forms;

/// <summary>Port of VB6 `serial` (Serial Input and Output General Settings).</summary>
public sealed class SerialGeneralScreen : UserControl, IProfileScreen
{
    private readonly RadioButton[] _rbBauds;
    private readonly RadioButton _rb7E, _rb7O, _rb8N;
    private readonly TextBox _txtInTerm, _txtOutTerm1, _txtOutTerm2;
    private readonly CheckBox _chkBeep, _chkIgnoreLf;
    private readonly RadioButton[] _rbConvTypes;

    private static readonly int[] BaudRates = [1200, 2400, 4800, 9600, 19200, 38400, 57600, 115200];
    private static readonly (int Code, string Label)[] ConvTypes =
    [
        (0, "No Conversion"),
        (1, "Wiegand"),
        (2, "Mag Emulation"),
        (3, "Wand Emulation"),
        (4, "Alpha Wiegand"),
        (5, "Aba Wiegand"),
        (6, "Serial"),
        (7, "Bit Simulation (v1.99+)")
    ];

    public SerialGeneralScreen()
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

        flow.Controls.Add(UiHelpers.MakeTitle("Serial Input and Output General Settings"));

        var topRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false };

        var grpBaud = UiHelpers.MakeGroup("Converter Baud Rate", 280, 120);
        var baudFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(4) };
        _rbBauds = BaudRates.Select(b =>
        {
            var rb = UiHelpers.MakeRadio(b.ToString());
            rb.Tag = b;
            rb.Width = 76;
            baudFlow.Controls.Add(rb);
            return rb;
        }).ToArray();
        grpBaud.Controls.Add(baudFlow);

        var grpPar = UiHelpers.MakeGroup("Data Bits / Parity", 150, 126);
        _rb7E = UiHelpers.MakeRadio("7 Even"); _rb7E.Location = new Point(14, 42);
        _rb7O = UiHelpers.MakeRadio("7 Odd");  _rb7O.Location = new Point(14, 70);
        _rb8N = UiHelpers.MakeRadio("8 None"); _rb8N.Location = new Point(14, 98);
        grpPar.Controls.AddRange([_rb7E, _rb7O, _rb8N]);

        var grpTerm = UiHelpers.MakeGroup("Input / Output Terminators (hex)", 235, 126);
        var tblT = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3 };
        _txtInTerm = UiHelpers.MakeHexBox(2, "0D", 55);
        _txtOutTerm1 = UiHelpers.MakeHexBox(2, "0D", 55);
        _txtOutTerm2 = UiHelpers.MakeHexBox(2, "00", 55);
        tblT.Controls.Add(UiHelpers.MakeLabel("Input Terminator:"), 0, 0);   tblT.Controls.Add(_txtInTerm, 1, 0);
        tblT.Controls.Add(UiHelpers.MakeLabel("Output Term (1):"), 0, 1);    tblT.Controls.Add(_txtOutTerm1, 1, 1);
        tblT.Controls.Add(UiHelpers.MakeLabel("Output Term (2):"), 0, 2);    tblT.Controls.Add(_txtOutTerm2, 1, 2);
        grpTerm.Controls.Add(tblT);

        topRow.Controls.AddRange([grpBaud, grpPar, grpTerm]);
        flow.Controls.Add(topRow);

        var midRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false };

        var grpConv = UiHelpers.MakeGroup("Serial Input Conversion Type", 365, 165);
        var convFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(4) };
        _rbConvTypes = ConvTypes.Select(ct =>
        {
            var rb = UiHelpers.MakeRadio(ct.Label);
            rb.Tag = ct.Code;
            rb.Width = 160;
            convFlow.Controls.Add(rb);
            return rb;
        }).ToArray();
        grpConv.Controls.Add(convFlow);

        var grpSpec = UiHelpers.MakeGroup("Special Functions", 300, 165);
        _chkBeep = UiHelpers.MakeCheck("Beep on a good conversion");
        _chkBeep.Location = new Point(14, 46);
        _chkIgnoreLf = UiHelpers.MakeCheck("Ignore Linefeeds on input (v1.8+)");
        _chkIgnoreLf.Location = new Point(14, 80);
        grpSpec.Controls.AddRange([_chkBeep, _chkIgnoreLf]);

        midRow.Controls.AddRange([grpConv, grpSpec]);
        flow.Controls.Add(midRow);

        var note = UiHelpers.MakeLabel("Note: Serial settings, except the \"input conversion type\", will not take effect until the 716 is restarted.");
        note.ForeColor = Color.DimGray;
        note.Margin = new Padding(4, 10, 4, 4);
        flow.Controls.Add(note);

        Controls.Add(flow);
    }

    public void LoadFromProfile(DeviceProfile p)
    {
        foreach (var rb in _rbBauds) rb.Checked = (int)rb.Tag! == p.BaudRate;
        if (!_rbBauds.Any(r => r.Checked)) _rbBauds[3].Checked = true; // 9600

        _rb7E.Checked = p.Parity == 0;
        _rb7O.Checked = p.Parity == 1;
        _rb8N.Checked = p.Parity == 2;

        _txtInTerm.Text = p.InputTerminatorHex;
        _txtOutTerm1.Text = p.OutputTerminator1Hex;
        _txtOutTerm2.Text = p.OutputTerminator2Hex;

        _chkBeep.Checked = p.SerialGoodBeep;
        _chkIgnoreLf.Checked = p.IgnoreLinefeeds;

        foreach (var rb in _rbConvTypes) rb.Checked = (int)rb.Tag! == p.SerialConvType;
        if (!_rbConvTypes.Any(r => r.Checked)) _rbConvTypes[1].Checked = true;
    }

    public void SaveToProfile(DeviceProfile p)
    {
        var sb = _rbBauds.FirstOrDefault(r => r.Checked);
        p.BaudRate = sb is not null ? (int)sb.Tag! : 9600;
        p.Parity = _rb7E.Checked ? 0 : _rb7O.Checked ? 1 : 2;
        p.InputTerminatorHex = _txtInTerm.Text.Trim().ToUpperInvariant();
        p.OutputTerminator1Hex = _txtOutTerm1.Text.Trim().ToUpperInvariant();
        p.OutputTerminator2Hex = _txtOutTerm2.Text.Trim().ToUpperInvariant();
        p.SerialGoodBeep = _chkBeep.Checked;
        p.IgnoreLinefeeds = _chkIgnoreLf.Checked;

        var sc = _rbConvTypes.FirstOrDefault(r => r.Checked);
        p.SerialConvType = sc is not null ? (int)sc.Tag! : 1;
    }
}

using System.IO.Ports;
using Ibc716Utility.Models;

namespace Ibc716Utility.Forms;

/// <summary>Port of VB6 `commform` (Communications Setup).</summary>
public sealed class CommSetupScreen : UserControl
{
    private readonly RadioButton _rbSerial, _rbTcp;
    private readonly ComboBox _cmbPort;
    private readonly RadioButton[] _rbBauds;
    private readonly RadioButton _rbPar7E, _rbPar7O, _rbPar8N;
    private readonly TextBox _txtTerminator, _txtIp, _txtTcpPort;
    private static readonly int[] BaudRates = [600, 1200, 2400, 4800, 9600, 19200, 38400, 57600, 115200];

    public event EventHandler? SettingsChanged;

    public CommSetupScreen()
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

        flow.Controls.Add(UiHelpers.MakeTitle("Communications Setup"));

        var topRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false };

        // Comm Mode
        var grpMode = UiHelpers.MakeGroup("Comm Mode", 175, 118);
        _rbSerial = UiHelpers.MakeRadio("Serial");
        _rbTcp = UiHelpers.MakeRadio("Tcp/Ip");
        _rbSerial.Location = new Point(14, 44);
        _rbTcp.Location = new Point(14, 74);
        grpMode.Controls.AddRange([_rbSerial, _rbTcp]);

        // Comm Port
        var grpPort = UiHelpers.MakeGroup("Comm Port", 215, 118);
        _cmbPort = new ComboBox { Location = new Point(14, 44), Width = 180, DropDownStyle = ComboBoxStyle.DropDownList, Font = UiHelpers.BodyFont };
        var btnRefresh = UiHelpers.MakeSecondaryButton("Refresh Ports", 118, 28);
        btnRefresh.Location = new Point(14, 80);
        btnRefresh.Click += (_, _) => PopulatePorts(_cmbPort.Text);
        grpPort.Controls.AddRange([_cmbPort, btnRefresh]);

        // Parity
        var grpPar = UiHelpers.MakeGroup("Parity", 155, 118);
        _rbPar7E = UiHelpers.MakeRadio("7 Even");
        _rbPar7O = UiHelpers.MakeRadio("7 Odd");
        _rbPar8N = UiHelpers.MakeRadio("8 None");
        _rbPar7E.Location = new Point(14, 40);
        _rbPar7O.Location = new Point(14, 66);
        _rbPar8N.Location = new Point(14, 92);
        grpPar.Controls.AddRange([_rbPar7E, _rbPar7O, _rbPar8N]);

        topRow.Controls.AddRange([grpMode, grpPort, grpPar]);
        flow.Controls.Add(topRow);

        // Baud Rate
        var grpBaud = UiHelpers.MakeGroup("Communications Baud Rate", 569, 98);
        var baudFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(4) };
        _rbBauds = BaudRates.Select(b =>
        {
            var rb = UiHelpers.MakeRadio(b.ToString());
            rb.Tag = b;
            rb.Margin = new Padding(6, 4, 14, 4);
            baudFlow.Controls.Add(rb);
            return rb;
        }).ToArray();
        grpBaud.Controls.Add(baudFlow);
        flow.Controls.Add(grpBaud);

        // TCP & Terminator row
        var botRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false };

        var grpTerm = UiHelpers.MakeGroup("Terminator Char (hex)", 175, 84);
        _txtTerminator = UiHelpers.MakeHexBox(2, "0D", 68);
        _txtTerminator.Location = new Point(14, 46);
        grpTerm.Controls.Add(_txtTerminator);

        var grpTcp = UiHelpers.MakeGroup("TCP/IP Settings (Terminal Emulator Only)", 382, 84);
        var lblIp = UiHelpers.MakeLabel("IP Address:"); lblIp.Location = new Point(14, 48);
        _txtIp = new TextBox { Location = new Point(92, 44), Width = 140, Font = UiHelpers.MonoFont, BorderStyle = BorderStyle.FixedSingle };
        var lblPt = UiHelpers.MakeLabel("Port:"); lblPt.Location = new Point(242, 48);
        _txtTcpPort = new TextBox { Location = new Point(280, 44), Width = 78, Font = UiHelpers.MonoFont, BorderStyle = BorderStyle.FixedSingle };
        grpTcp.Controls.AddRange([lblIp, _txtIp, lblPt, _txtTcpPort]);

        botRow.Controls.AddRange([grpTerm, grpTcp]);
        flow.Controls.Add(botRow);

        // Original VB6 note preserved verbatim
        var note = new Label
        {
            Text = "Please note that the TCP settings are in this program for convenience only, so that this program can be used as a terminal emulator when talking to TCP devices in \"Terminal Mode\". The TCP settings have nothing to do with the 716 or 718 converters. You should always be in the \"Serial\" comm mode when talking to 716 and 718 converters.",
            MaximumSize = new Size(569, 0),
            AutoSize = true,
            ForeColor = UiHelpers.TextMuted,
            Font = UiHelpers.BodyFont,
            Margin = new Padding(4, 10, 4, 12)
        };
        flow.Controls.Add(note);

        var btnApply = UiHelpers.MakePrimaryButton("Save Comm Settings", 175, 34);
        btnApply.Click += (_, _) => SettingsChanged?.Invoke(this, EventArgs.Empty);
        flow.Controls.Add(btnApply);

        Controls.Add(flow);
        PopulatePorts("COM1");
    }

    private const string NoPortsLabel = "(No COM ports found)";

    private void PopulatePorts(string current)
    {
        _cmbPort.Items.Clear();
        string[] detected = [];
        try { detected = SerialPort.GetPortNames(); } catch { }

        var ports = detected
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(p => int.TryParse(p.StartsWith("COM", StringComparison.OrdinalIgnoreCase) ? p[3..] : p, out var n) ? n : int.MaxValue)
            .ThenBy(p => p, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (ports.Count == 0)
        {
            _cmbPort.Items.Add(NoPortsLabel);
            _cmbPort.SelectedIndex = 0;
            return;
        }

        foreach (var p in ports) _cmbPort.Items.Add(p);

        int idx = !string.IsNullOrWhiteSpace(current)
            ? _cmbPort.FindStringExact(current)
            : -1;
        _cmbPort.SelectedIndex = idx >= 0 ? idx : 0;
    }

    public void LoadSettings(CommSettings s)
    {
        _rbSerial.Checked = s.IsSerial;
        _rbTcp.Checked = !s.IsSerial;
        PopulatePorts(s.ComPortName);

        foreach (var rb in _rbBauds)
            rb.Checked = (int)rb.Tag! == s.BaudRate;
        if (!_rbBauds.Any(r => r.Checked))
            _rbBauds.Last().Checked = true;

        _rbPar7E.Checked = s.Parity == 0;
        _rbPar7O.Checked = s.Parity == 1;
        _rbPar8N.Checked = s.Parity == 2;

        _txtTerminator.Text = s.Terminator.ToString("X2");
        _txtIp.Text = s.IpAddress;
        _txtTcpPort.Text = s.RemotePort.ToString();
    }

    public void SaveSettings(CommSettings s)
    {
        s.CommType = _rbTcp.Checked ? "T" : "S";
        var portTxt = (_cmbPort.SelectedItem as string ?? "").Trim().ToUpperInvariant();
        if (!string.IsNullOrWhiteSpace(portTxt) && !string.Equals(portTxt, NoPortsLabel, StringComparison.OrdinalIgnoreCase))
        {
            s.CommPort = portTxt.StartsWith("COM") ? portTxt[3..] : portTxt;
        }

        var selBaud = _rbBauds.FirstOrDefault(r => r.Checked);
        s.BaudRate = selBaud is not null ? (int)selBaud.Tag! : 115200;

        s.Parity = _rbPar7E.Checked ? 0 : _rbPar7O.Checked ? 1 : 2;
        s.Terminator = int.TryParse(_txtTerminator.Text.Trim(), System.Globalization.NumberStyles.HexNumber, null, out var t) ? t : 13;
        s.IpAddress = _txtIp.Text.Trim();
        s.RemotePort = int.TryParse(_txtTcpPort.Text.Trim(), out var rp) ? rp : 57;
    }
}

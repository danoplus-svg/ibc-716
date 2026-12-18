using System.Text;
using Ibc716Utility.Comms;
using Ibc716Utility.Controls;
using Ibc716Utility.Models;

namespace Ibc716Utility.Forms;

/// <summary>
/// Enhanced Terminal Mode (`termmode`) with diagonal two-character hex control display,
/// Dark/Light theme toggle, live TX/RX counters, and a Quick-Send Hex/ASCII command bar.
/// </summary>
public sealed class TerminalModeScreen : UserControl
{
    private readonly DiagonalHexTerminalControl _terminal;
    private readonly Label _lblStatus;
    private readonly Label _lblCounts;
    private readonly Button _btnConnect;
    private readonly TextBox _txtQuickSend;
    private readonly CheckBox _chkHexInput;
    private readonly System.Windows.Forms.Timer _pollTimer;
    private readonly DeviceTransport _transport;
    private readonly Func<CommSettings> _getSettings;

    public TerminalModeScreen(DeviceTransport transport, Func<CommSettings> getSettings)
    {
        _transport = transport;
        _getSettings = getSettings;

        Dock = DockStyle.Fill;
        Padding = new Padding(14);
        BackColor = UiHelpers.CanvasBg;

        _terminal = new DiagonalHexTerminalControl { Dock = DockStyle.Fill };
        _terminal.ByteTyped += (_, b) => SendBytes([b]);

        // Top Toolbar
        var topPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 46,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent
        };

        var title = UiHelpers.MakeTitle("Terminal Mode");
        title.Margin = new Padding(0, 2, 18, 0);

        _btnConnect = UiHelpers.MakePrimaryButton("Open Port", 105, 32);
        _btnConnect.Click += (_, _) => ToggleConnection();

        var btnClear = UiHelpers.MakeSecondaryButton("Clear", 74, 32);
        btnClear.Click += (_, _) => { _terminal.Clear(); _terminal.Focus(); };

        var btnSendNull = UiHelpers.MakeSecondaryButton("NULL (F10)", 96, 32);
        btnSendNull.Click += (_, _) => SendBytes([0x00]);

        var btnSendVer = UiHelpers.MakeSecondaryButton("Query Version", 112, 32);
        btnSendVer.Click += (_, _) => SendBytes([0x00, (byte)'V', 0x7F]);

        var btnTheme = UiHelpers.MakeSecondaryButton("Dark Theme", 98, 32);
        btnTheme.Click += (_, _) =>
        {
            _terminal.DarkMode = !_terminal.DarkMode;
            btnTheme.Text = _terminal.DarkMode ? "Light Theme" : "Dark Theme";
            _terminal.Focus();
        };

        var btnCopy = UiHelpers.MakeSecondaryButton("Copy Log", 84, 32);
        btnCopy.Click += (_, _) =>
        {
            var txt = _terminal.ExportAsHexAndAscii();
            if (!string.IsNullOrEmpty(txt)) Clipboard.SetText(txt);
        };

        var btnDemo = UiHelpers.MakeSecondaryButton("Demo Hex", 92, 32);
        btnDemo.Click += (_, _) =>
        {
            _terminal.AppendBytes([0x00, (byte)'V', 0x7F], isReceived: false);
            _terminal.AppendBytes("IBC 716 V1.99\r\n"u8, isReceived: true);
            _terminal.Focus();
        };

        topPanel.Controls.AddRange([title, _btnConnect, btnClear, btnSendNull, btnSendVer, btnTheme, btnCopy, btnDemo]);

        // Quick-Send & Legend Footer
        var footer = new Panel { Dock = DockStyle.Bottom, Height = 104, Padding = new Padding(0, 8, 0, 0), BackColor = Color.Transparent };

        var sendBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 36,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };
        var lblSend = UiHelpers.MakeLabel("Quick Send:", true);
        lblSend.Margin = new Padding(0, 7, 6, 0);

        _txtQuickSend = new TextBox
        {
            Width = 280,
            Font = UiHelpers.MonoFont,
            PlaceholderText = "Type ASCII or hex bytes (e.g. 00 56 7F)",
            Margin = new Padding(0, 4, 8, 0)
        };
        _chkHexInput = UiHelpers.MakeCheck("Parse as Hex");
        _chkHexInput.Margin = new Padding(0, 6, 8, 0);

        var btnSend = UiHelpers.MakePrimaryButton("Send", 76, 28);
        btnSend.Click += (_, _) => SendQuickCommand();
        _txtQuickSend.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; SendQuickCommand(); }
        };

        sendBar.Controls.AddRange([lblSend, _txtQuickSend, _chkHexInput, btnSend]);

        var infoPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 3,
            Padding = new Padding(2, 4, 2, 0)
        };
        infoPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 75));
        infoPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

        _lblStatus = new Label
        {
            Text = "Status: Port Closed (click 'Open Port' to start)",
            Font = UiHelpers.GroupFont,
            ForeColor = UiHelpers.PrimaryAccent,
            AutoSize = true
        };
        _lblCounts = new Label
        {
            Text = "TX: 0 B   |   RX: 0 B",
            Font = UiHelpers.MonoFont,
            ForeColor = UiHelpers.TextMuted,
            AutoSize = true,
            Anchor = AnchorStyles.Right
        };
        _terminal.CountsChanged += (_, _) => _lblCounts.Text = $"TX: {_terminal.TxCount:N0} B   |   RX: {_terminal.RxCount:N0} B";

        var lblLegend = UiHelpers.MakeLabel("TX = Black (Cyan in Dark Mode)  •  RX = Red  •  Control bytes shown as diagonal 2-digit hex  •  F10 = NULL (00)");
        lblLegend.ForeColor = UiHelpers.TextMuted;

        infoPanel.Controls.Add(_lblStatus, 0, 0);
        infoPanel.Controls.Add(_lblCounts, 1, 0);
        infoPanel.Controls.Add(lblLegend, 0, 1);
        infoPanel.SetColumnSpan(lblLegend, 2);

        footer.Controls.Add(infoPanel);
        footer.Controls.Add(sendBar);

        Controls.Add(_terminal);
        Controls.Add(topPanel);
        Controls.Add(footer);

        _pollTimer = new System.Windows.Forms.Timer { Interval = 25 };
        _pollTimer.Tick += (_, _) => PollIncoming();
    }

    public void ActivateTerminal()
    {
        if (!_transport.IsOpen) OpenPort();
        _terminal.Focus();
    }

    public void DeactivateTerminal()
    {
        _pollTimer.Stop();
        _transport.Close();
        UpdateStatusUi("Status: Port Closed");
    }

    private void ToggleConnection()
    {
        if (_transport.IsOpen) DeactivateTerminal();
        else OpenPort();
        _terminal.Focus();
    }

    private void OpenPort()
    {
        _lblStatus.Text = "Checking Port Status...";
        bool ok = _transport.Open(_getSettings(), out var msg);
        UpdateStatusUi(msg);
        if (ok) _pollTimer.Start();
    }

    private void UpdateStatusUi(string msg)
    {
        _lblStatus.Text = msg;
        _lblStatus.ForeColor = _transport.IsOpen ? UiHelpers.SuccessAccent : UiHelpers.DangerAccent;
        _btnConnect.Text = _transport.IsOpen ? "Close Port" : "Open Port";
        if (_btnConnect is ModernButton mb)
        {
            mb.FillColor = _transport.IsOpen ? UiHelpers.DangerAccent : UiHelpers.PrimaryAccent;
            mb.HoverColor = _transport.IsOpen ? Color.FromArgb(175, 36, 44) : UiHelpers.PrimaryHover;
            mb.Invalidate();
        }
    }

    private void SendQuickCommand()
    {
        var raw = _txtQuickSend.Text;
        if (string.IsNullOrEmpty(raw)) return;

        if (_chkHexInput.Checked)
        {
            var tokens = raw.Split([' ', ',', '-', ';'], StringSplitOptions.RemoveEmptyEntries);
            var bytes = new List<byte>(tokens.Length);
            foreach (var tok in tokens)
            {
                if (byte.TryParse(tok, System.Globalization.NumberStyles.HexNumber, null, out var b))
                    bytes.Add(b);
            }
            if (bytes.Count > 0) SendBytes(bytes.ToArray());
        }
        else
        {
            SendBytes(Encoding.Latin1.GetBytes(raw));
        }
        _txtQuickSend.Clear();
    }

    private void SendBytes(byte[] data)
    {
        if (!_transport.IsOpen)
        {
            _lblStatus.Text = "Port is not open. Click 'Open Port' first.";
            _lblStatus.ForeColor = UiHelpers.DangerAccent;
            return;
        }
        try
        {
            _transport.WriteBytes(data);
            _terminal.AppendBytes(data, isReceived: false);
        }
        catch (Exception ex)
        {
            UpdateStatusUi($"Transmit error: {ex.Message}");
        }
    }

    private void PollIncoming()
    {
        if (!_transport.IsOpen) return;
        try
        {
            var data = _transport.ReadAvailable();
            if (data.Length > 0)
                _terminal.AppendBytes(data, isReceived: true);
        }
        catch (Exception ex)
        {
            _pollTimer.Stop();
            UpdateStatusUi($"Receive error: {ex.Message}");
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _pollTimer.Stop();
            _pollTimer.Dispose();
        }
        base.Dispose(disposing);
    }
}

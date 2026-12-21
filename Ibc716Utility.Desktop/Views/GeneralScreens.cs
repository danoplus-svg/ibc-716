using System.IO.Ports;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Ibc716Utility.Comms;
using Ibc716Utility.Desktop.Controls;
using Ibc716Utility.Models;

namespace Ibc716Utility.Desktop.Views;

/// <summary>Cross-platform Communications Setup (`commform`) listing only available OS serial ports.</summary>
public sealed class CommSetupView : UserControl
{
    private const string NoPortsLabel = "(No serial ports found)";
    private readonly RadioButton _rbSerial, _rbTcp;
    private readonly ComboBox _cmbPort;
    private readonly RadioButton[] _rbBauds;
    private readonly RadioButton _rbPar7E, _rbPar7O, _rbPar8N;
    private readonly TextBox _txtTerm, _txtIp, _txtTcpPort;
    private readonly TextBlock _lblSaved;
    private static readonly int[] BaudRates = [600, 1200, 2400, 4800, 9600, 19200, 38400, 57600, 115200];

    public event EventHandler? SettingsChanged;

    public CommSetupView()
    {
        _rbSerial = UiKit.MakeRadio("Serial", "comm_mode");
        _rbTcp = UiKit.MakeRadio("Tcp/Ip", "comm_mode");
        var modeBody = new StackPanel { Spacing = 6 };
        modeBody.Children.Add(_rbSerial);
        modeBody.Children.Add(_rbTcp);

        _cmbPort = new ComboBox { Width = 210, CornerRadius = new CornerRadius(0) };
        var btnRefresh = UiKit.MakeSecondaryButton("Refresh Ports", 120);
        btnRefresh.Click += (_, _) => PopulatePorts(_cmbPort.SelectedItem as string ?? "");
        var portBody = new StackPanel { Spacing = 8 };
        portBody.Children.Add(_cmbPort);
        portBody.Children.Add(btnRefresh);

        _rbPar7E = UiKit.MakeRadio("7 Even", "comm_par");
        _rbPar7O = UiKit.MakeRadio("7 Odd", "comm_par");
        _rbPar8N = UiKit.MakeRadio("8 None", "comm_par");
        var parBody = new StackPanel { Spacing = 4 };
        parBody.Children.Add(_rbPar7E); parBody.Children.Add(_rbPar7O); parBody.Children.Add(_rbPar8N);

        var row1 = new WrapPanel();
        row1.Children.Add(UiKit.MakeCard("Comm Mode", modeBody, 170));
        row1.Children.Add(UiKit.MakeCard("Comm Port", portBody, 245));
        row1.Children.Add(UiKit.MakeCard("Parity", parBody, 150));

        var baudWrap = new WrapPanel();
        _rbBauds = BaudRates.Select(b =>
        {
            var rb = UiKit.MakeRadio(b.ToString(), "comm_baud");
            rb.Tag = b;
            baudWrap.Children.Add(rb);
            return rb;
        }).ToArray();

        _txtTerm = UiKit.MakeHexBox(2, "0D", 80);
        _txtIp = new TextBox { Width = 175, Padding = new Thickness(8, 5, 8, 5), FontFamily = UiKit.MonoFamily, CornerRadius = new CornerRadius(0) };
        _txtTcpPort = new TextBox { Width = 96, Padding = new Thickness(8, 5, 8, 5), FontFamily = UiKit.MonoFamily, CornerRadius = new CornerRadius(0) };
        var tcpRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        tcpRow.Children.Add(UiKit.MakeLabel("IP Address:")); tcpRow.Children.Add(_txtIp);
        tcpRow.Children.Add(UiKit.MakeLabel("Port:")); tcpRow.Children.Add(_txtTcpPort);

        var row2 = new WrapPanel();
        row2.Children.Add(UiKit.MakeCard("Terminator Char (hex)", _txtTerm, 180));
        row2.Children.Add(UiKit.MakeCard("TCP/IP Settings (Terminal Emulator Only)", tcpRow, 445));

        var note = new TextBlock
        {
            Text = "Please note that the TCP settings are in this program for convenience only, so that this program can be used as a terminal emulator when talking to TCP devices in \"Terminal Mode\". The TCP settings have nothing to do with the 716 or 718 converters. You should always be in the \"Serial\" comm mode when talking to 716 and 718 converters.",
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = 600,
            Foreground = UiKit.TextMuted,
            FontSize = 12.5,
            Margin = new Thickness(0, 4, 0, 12)
        };

        var btnSave = UiKit.MakePrimaryButton("Save Comm Settings", 175);
        _lblSaved = UiKit.MakeLabel("");
        _lblSaved.Foreground = UiKit.SuccessAccent;
        btnSave.Click += (_, _) =>
        {
            SettingsChanged?.Invoke(this, EventArgs.Empty);
            _lblSaved.Text = $"Saved at {DateTime.Now:HH:mm:ss}";
        };
        var saveRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        saveRow.Children.Add(btnSave);
        saveRow.Children.Add(_lblSaved);

        var root = new StackPanel();
        root.Children.Add(UiKit.MakeTitle("Communications Setup"));
        root.Children.Add(row1);
        root.Children.Add(UiKit.MakeCard("Communications Baud Rate", baudWrap, 588));
        root.Children.Add(row2);
        root.Children.Add(note);
        root.Children.Add(saveRow);

        Content = UiKit.WrapScrollPage(root);
        PopulatePorts("");
    }

    private void PopulatePorts(string current)
    {
        string[] detected = [];
        try { detected = SerialPort.GetPortNames(); } catch { }

        var ports = detected
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(p => int.TryParse(p.StartsWith("COM", StringComparison.OrdinalIgnoreCase) ? p[3..] : p, out var n) ? n : int.MaxValue)
            .ThenBy(p => p, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (ports.Count == 0)
        {
            _cmbPort.ItemsSource = new[] { NoPortsLabel };
            _cmbPort.SelectedIndex = 0;
            return;
        }

        _cmbPort.ItemsSource = ports;
        int idx = ports.FindIndex(p => string.Equals(p, current, StringComparison.OrdinalIgnoreCase));
        _cmbPort.SelectedIndex = idx >= 0 ? idx : 0;
    }

    public void LoadSettings(CommSettings s)
    {
        _rbSerial.IsChecked = s.IsSerial;
        _rbTcp.IsChecked = !s.IsSerial;
        PopulatePorts(s.ComPortName);

        foreach (var rb in _rbBauds) rb.IsChecked = (int)rb.Tag! == s.BaudRate;
        if (!_rbBauds.Any(r => r.IsChecked == true)) _rbBauds[^1].IsChecked = true;

        _rbPar7E.IsChecked = s.Parity == 0;
        _rbPar7O.IsChecked = s.Parity == 1;
        _rbPar8N.IsChecked = s.Parity == 2;

        _txtTerm.Text = s.Terminator.ToString("X2");
        _txtIp.Text = s.IpAddress;
        _txtTcpPort.Text = s.RemotePort.ToString();
    }

    public void SaveSettings(CommSettings s)
    {
        s.CommType = _rbTcp.IsChecked == true ? "T" : "S";
        var sel = (_cmbPort.SelectedItem as string ?? "").Trim();
        if (!string.IsNullOrWhiteSpace(sel) && !string.Equals(sel, NoPortsLabel, StringComparison.OrdinalIgnoreCase))
        {
            s.CommPort = sel.StartsWith("COM", StringComparison.OrdinalIgnoreCase) ? sel[3..] : sel;
        }

        var sb = _rbBauds.FirstOrDefault(r => r.IsChecked == true);
        s.BaudRate = sb is not null ? (int)sb.Tag! : 115200;
        s.Parity = _rbPar7E.IsChecked == true ? 0 : _rbPar7O.IsChecked == true ? 1 : 2;
        s.Terminator = int.TryParse((_txtTerm.Text ?? "").Trim(), System.Globalization.NumberStyles.HexNumber, null, out var t) ? t : 13;
        s.IpAddress = (_txtIp.Text ?? "").Trim();
        s.RemotePort = int.TryParse((_txtTcpPort.Text ?? "").Trim(), out var rp) ? rp : 57;
    }
}

/// <summary>Cross-platform Terminal Mode (`termmode`) with diagonal hex/decimal/ASCII control display, drag-select bit counter, Copy Selected, Save JPG, and New Line.</summary>
public sealed class TerminalModeView : UserControl
{
    private readonly DiagonalHexTerminalControl _terminal;
    private readonly ScrollViewer _scroll;
    private readonly TextBlock _lblStatus, _lblCounts, _lblSelection;
    private readonly Button _btnConnect, _btnCopySelected;
    private readonly TextBox _txtQuickSend;
    private readonly CheckBox _chkHex;
    private readonly DispatcherTimer _pollTimer;
    private readonly DeviceTransport _transport;
    private readonly Func<CommSettings> _getSettings;

    public TerminalModeView(DeviceTransport transport, Func<CommSettings> getSettings)
    {
        _transport = transport;
        _getSettings = getSettings;

        _terminal = new DiagonalHexTerminalControl();
        _terminal.ByteTyped += (_, b) => SendBytes([b]);
        _scroll = new ScrollViewer
        {
            Content = _terminal,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto
        };

        var title = UiKit.MakeTitle("Terminal Mode");
        title.Margin = new Thickness(0, 0, 14, 0);
        title.VerticalAlignment = VerticalAlignment.Center;

        _btnConnect = UiKit.MakePrimaryButton("Open Port", 98);
        _btnConnect.Click += (_, _) => ToggleConnection();

        var btnClear = UiKit.MakeSecondaryButton("Clear", 64);
        btnClear.Click += (_, _) => { _terminal.Clear(); _terminal.Focus(); };

        var btnNull = UiKit.MakeSecondaryButton("NULL (F10)", 92);
        btnNull.Click += (_, _) => SendBytes([0x00]);

        var btnVer = UiKit.MakeSecondaryButton("Version", 74);
        btnVer.Click += (_, _) => SendBytes([0x00, (byte)'V', 0x7F]);

        // Control character display mode selector: Hex (0D) / Decimal (13) / ASCII (CR)
        var cmbMode = new ComboBox
        {
            Width = 132,
            Height = 32,
            ItemsSource = new[] { "Hex (0D)", "Decimal (13)", "ASCII (CR)" },
            SelectedIndex = 0,
            CornerRadius = new CornerRadius(0)
        };
        cmbMode.SelectionChanged += (_, _) =>
        {
            _terminal.DisplayMode = cmbMode.SelectedIndex switch
            {
                1 => ControlDisplayMode.Decimal,
                2 => ControlDisplayMode.AsciiName,
                _ => ControlDisplayMode.Hex
            };
            _terminal.Focus();
        };

        var btnSaveJpg = UiKit.MakeSecondaryButton("Save JPG", 86);
        btnSaveJpg.Click += async (_, _) => await SaveTerminalJpgAsync();

        var btnTheme = UiKit.MakeSecondaryButton("Dark", 64);
        btnTheme.Click += (_, _) =>
        {
            _terminal.DarkMode = !_terminal.DarkMode;
            btnTheme.Content = _terminal.DarkMode ? "Light" : "Dark";
            _terminal.Focus();
        };

        var btnCopyAll = UiKit.MakeSecondaryButton("Copy All", 78);
        btnCopyAll.Click += async (_, _) =>
        {
            var txt = _terminal.ExportAsHexAndAscii();
            var top = TopLevel.GetTopLevel(this);
            if (!string.IsNullOrEmpty(txt) && top?.Clipboard is not null)
                await top.Clipboard.SetTextAsync(txt);
        };

        var btnDemo = UiKit.MakeSecondaryButton("Demo", 64);
        btnDemo.Click += (_, _) =>
        {
            _terminal.AppendBytes([0x00, (byte)'V', 0x7F], isReceived: false);
            _terminal.AppendBytes("IBC 716 V1.99\r\n"u8, isReceived: true);
            _scroll.ScrollToEnd();
            _terminal.Focus();
        };

        var topBar = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
        foreach (Control c in new Control[] { title, _btnConnect, btnClear, btnNull, btnVer, cmbMode, btnSaveJpg, btnTheme, btnCopyAll, btnDemo })
        {
            c.Margin = new Thickness(0, 0, 6, 4);
            topBar.Children.Add(c);
        }

        var termBorder = new Border
        {
            BorderBrush = UiKit.CardBorder,
            BorderThickness = new Thickness(1),
            Background = Brushes.White,
            Child = _scroll
        };

        _lblStatus = UiKit.MakeLabel("Status: Port Closed (click 'Open Port' to start)", true);
        _lblStatus.Foreground = UiKit.PrimaryAccent;

        // Highlighted bits / chars bar + Copy Selected tool directly below terminal
        _lblSelection = UiKit.MakeLabel("Highlighted: 0 bits  (drag across terminal to select)", true);
        _lblSelection.Foreground = UiKit.TextMuted;

        _btnCopySelected = UiKit.MakePrimaryButton("Copy Selected", 122);
        _btnCopySelected.Height = 28;
        _btnCopySelected.IsEnabled = false;
        _btnCopySelected.Click += async (_, _) =>
        {
            var txt = _terminal.GetSelectedText();
            var top = TopLevel.GetTopLevel(this);
            if (!string.IsNullOrEmpty(txt) && top?.Clipboard is not null)
            {
                await top.Clipboard.SetTextAsync(txt);
                _lblStatus.Text = $"Copied {_terminal.SelectedCharCount} highlighted character(s) to clipboard.";
                _lblStatus.Foreground = UiKit.SuccessAccent;
            }
        };

        var btnClearSel = UiKit.MakeSecondaryButton("Clear Selection", 118);
        btnClearSel.Height = 28;
        btnClearSel.Click += (_, _) => _terminal.ClearSelection();

        _terminal.SelectionChanged += (_, _) => UpdateSelectionUi();

        var selRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 10,
            Margin = new Thickness(0, 8, 0, 4)
        };
        selRow.Children.Add(_lblSelection);
        selRow.Children.Add(_btnCopySelected);
        selRow.Children.Add(btnClearSel);

        // Quick-Send bar with "New Line" button directly in front of "Send"
        _txtQuickSend = new TextBox
        {
            Width = 280,
            FontFamily = UiKit.MonoFamily,
            Watermark = "Type ASCII or hex bytes (e.g. 00 56 7F)",
            CornerRadius = new CornerRadius(0)
        };
        _chkHex = UiKit.MakeCheck("Parse as Hex");

        var btnNewLine = UiKit.MakeSecondaryButton("↵ New Line", 98);
        btnNewLine.Click += (_, _) =>
        {
            _terminal.InsertNewLine();
            _scroll.ScrollToEnd();
            _terminal.Focus();
        };

        var btnSend = UiKit.MakePrimaryButton("Send", 76);
        btnSend.Click += (_, _) => SendQuick();
        _txtQuickSend.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter) { e.Handled = true; SendQuick(); }
        };

        var sendRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 4, 0, 6) };
        sendRow.Children.Add(UiKit.MakeLabel("Quick Send:", true));
        sendRow.Children.Add(_txtQuickSend);
        sendRow.Children.Add(_chkHex);
        sendRow.Children.Add(btnNewLine);
        sendRow.Children.Add(btnSend);

        _lblCounts = UiKit.MakeLabel("TX: 0 B   |   RX: 0 B");
        _lblCounts.FontFamily = UiKit.MonoFamily;
        _lblCounts.Foreground = UiKit.TextMuted;
        _terminal.CountsChanged += (_, _) =>
        {
            _lblCounts.Text = $"TX: {_terminal.TxCount:N0} B   |   RX: {_terminal.RxCount:N0} B";
            _scroll.ScrollToEnd();
        };

        var statusDock = new DockPanel();
        DockPanel.SetDock(_lblCounts, Dock.Right);
        statusDock.Children.Add(_lblCounts);
        statusDock.Children.Add(_lblStatus);

        var legend = UiKit.MakeLabel("TX = Black (Cyan in Dark)  •  RX = Red  •  Drag to highlight bits & Ctrl+C to copy  •  F10 = NULL (00)");
        legend.Foreground = UiKit.TextMuted;
        legend.FontSize = 12;

        var footer = new StackPanel { Spacing = 4 };
        footer.Children.Add(selRow);
        footer.Children.Add(sendRow);
        footer.Children.Add(statusDock);
        footer.Children.Add(legend);

        var dock = new DockPanel { Margin = new Thickness(18, 16, 18, 14) };
        DockPanel.SetDock(topBar, Dock.Top);
        DockPanel.SetDock(footer, Dock.Bottom);
        dock.Children.Add(topBar);
        dock.Children.Add(footer);
        dock.Children.Add(termBorder);
        Content = dock;

        _pollTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(25) };
        _pollTimer.Tick += (_, _) => PollIncoming();
    }

    private void UpdateSelectionUi()
    {
        int count = _terminal.SelectedCharCount;
        _btnCopySelected.IsEnabled = count > 0;
        if (count == 0)
        {
            _lblSelection.Text = "Highlighted: 0 bits  (drag across terminal to select)";
            _lblSelection.Foreground = UiKit.TextMuted;
        }
        else if (_terminal.IsSelectionBinaryBits)
        {
            _lblSelection.Text = $"Highlighted: {count} bit{(count == 1 ? "" : "s")}";
            _lblSelection.Foreground = UiKit.PrimaryAccent;
        }
        else
        {
            _lblSelection.Text = $"Highlighted: {count} char{(count == 1 ? "" : "s")} ({count * 8} bits)";
            _lblSelection.Foreground = UiKit.PrimaryAccent;
        }
    }

    private async Task SaveTerminalJpgAsync()
    {
        var top = TopLevel.GetTopLevel(this);
        if (top is null) return;

        var file = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save Terminal Screenshot as JPG",
            SuggestedFileName = $"terminal-{DateTime.Now:yyyyMMdd-HHmmss}.jpg",
            DefaultExtension = "jpg",
            FileTypeChoices = [new FilePickerFileType("JPEG Image") { Patterns = ["*.jpg", "*.jpeg"] }]
        });

        if (file is null) return;
        try
        {
            await using var stream = await file.OpenWriteAsync();
            _terminal.SaveAsJpeg(stream, quality: 95);
            _lblStatus.Text = $"Saved terminal screenshot: {file.Name}";
            _lblStatus.Foreground = UiKit.SuccessAccent;
        }
        catch (Exception ex)
        {
            _lblStatus.Text = $"Failed to save JPG: {ex.Message}";
            _lblStatus.Foreground = UiKit.DangerAccent;
        }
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
        UpdateStatus("Status: Port Closed");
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
        UpdateStatus(msg);
        if (ok) _pollTimer.Start();
    }

    private void UpdateStatus(string msg)
    {
        _lblStatus.Text = msg;
        _lblStatus.Foreground = _transport.IsOpen ? UiKit.SuccessAccent : UiKit.DangerAccent;
        _btnConnect.Content = _transport.IsOpen ? "Close Port" : "Open Port";
        _btnConnect.Background = _transport.IsOpen ? UiKit.DangerAccent : UiKit.PrimaryAccent;
    }

    private void SendQuick()
    {
        var raw = _txtQuickSend.Text ?? "";
        if (string.IsNullOrEmpty(raw)) return;
        if (_chkHex.IsChecked == true)
        {
            var bytes = new List<byte>();
            foreach (var tok in raw.Split([' ', ',', '-', ';'], StringSplitOptions.RemoveEmptyEntries))
                if (byte.TryParse(tok, System.Globalization.NumberStyles.HexNumber, null, out var b))
                    bytes.Add(b);
            if (bytes.Count > 0) SendBytes(bytes.ToArray());
        }
        else
        {
            SendBytes(Encoding.Latin1.GetBytes(raw));
        }
        _txtQuickSend.Text = "";
    }

    private void SendBytes(byte[] data)
    {
        if (!_transport.IsOpen)
        {
            _lblStatus.Text = "Port is not open. Click 'Open Port' first.";
            _lblStatus.Foreground = UiKit.DangerAccent;
            return;
        }
        try
        {
            _transport.WriteBytes(data);
            _terminal.AppendBytes(data, isReceived: false);
        }
        catch (Exception ex)
        {
            UpdateStatus($"Transmit error: {ex.Message}");
        }
    }

    private void PollIncoming()
    {
        if (!_transport.IsOpen) return;
        try
        {
            var data = _transport.ReadAvailable();
            if (data.Length > 0) _terminal.AppendBytes(data, isReceived: true);
        }
        catch (Exception ex)
        {
            _pollTimer.Stop();
            UpdateStatus($"Receive error: {ex.Message}");
        }
    }
}

/// <summary>Serial Preprocessors (`preprocess`).</summary>
public sealed class PreprocessView : UserControl, IProfileView
{
    private readonly CheckBox _chkHexOn, _chkTrim, _chkAmtech, _chkAlpha;
    private readonly NumericUpDown _numTotal, _numSStart, _numSLen, _numSChars, _numIStart, _numILen, _numIChars;

    public PreprocessView()
    {
        _chkHexOn = UiKit.MakeCheck("Preprocessor ON");
        _chkTrim = UiKit.MakeCheck("Trim Leading Zero Bits");
        _numTotal = UiKit.MakeNum(0, 250);
        _numSStart = UiKit.MakeNum(0, 250); _numSLen = UiKit.MakeNum(0, 64); _numSChars = UiKit.MakeNum(0, 20);
        _numIStart = UiKit.MakeNum(0, 250); _numILen = UiKit.MakeNum(0, 64); _numIChars = UiKit.MakeNum(0, 20);

        var g = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("100,124,124,124"),
            RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto,Auto")
        };
        Grid.SetColumnSpan(_chkHexOn, 2); Put(g, _chkHexOn, 0, 0);
        Grid.SetColumnSpan(_chkTrim, 2); Put(g, _chkTrim, 2, 0);
        Put(g, UiKit.MakeLabel("Total Bits:"), 0, 1); Put(g, _numTotal, 1, 1);
        Put(g, UiKit.MakeLabel("Field", true), 0, 2); Put(g, UiKit.MakeLabel("Start", true), 1, 2); Put(g, UiKit.MakeLabel("Length", true), 2, 2); Put(g, UiKit.MakeLabel("Chars", true), 3, 2);
        Put(g, UiKit.MakeLabel("Site"), 0, 3); Put(g, _numSStart, 1, 3); Put(g, _numSLen, 2, 3); Put(g, _numSChars, 3, 3);
        Put(g, UiKit.MakeLabel("ID"), 0, 4); Put(g, _numIStart, 1, 4); Put(g, _numILen, 2, 4); Put(g, _numIChars, 3, 4);

        _chkAmtech = UiKit.MakeCheck("Preprocessor ON");
        _chkAlpha = UiKit.MakeCheck("Preprocessor ON");

        var root = new StackPanel();
        root.Children.Add(UiKit.MakeTitle("Serial Preprocessors"));
        root.Children.Add(UiKit.MakeCard("Hexadecimal Preprocessor (v1.8+)", g, 540));
        root.Children.Add(UiKit.MakeCard("Amtech 26 bit Encoded Preprocessor (v1.8+)", _chkAmtech, 540));
        root.Children.Add(UiKit.MakeCard("Alpha Substitution Preprocessor (v1.93+)", _chkAlpha, 540));
        Content = UiKit.WrapScrollPage(root);
    }

    private static void Put(Grid g, Control c, int col, int row)
    {
        c.Margin = new Thickness(0, 3, 8, 3);
        Grid.SetColumn(c, col); Grid.SetRow(c, row); g.Children.Add(c);
    }

    public void LoadFromProfile(DeviceProfile p)
    {
        _chkHexOn.IsChecked = p.HexPreproOn; _chkTrim.IsChecked = p.HexTrimLeadingZeros;
        _numTotal.Value = Math.Clamp(p.HexTotalBits, 0, 250);
        _numSStart.Value = Math.Clamp(p.HexSiteStart, 0, 250); _numSLen.Value = Math.Clamp(p.HexSiteLen, 0, 64); _numSChars.Value = Math.Clamp(p.HexSiteChars, 0, 20);
        _numIStart.Value = Math.Clamp(p.HexIdStart, 0, 250); _numILen.Value = Math.Clamp(p.HexIdLen, 0, 64); _numIChars.Value = Math.Clamp(p.HexIdChars, 0, 20);
        _chkAmtech.IsChecked = p.Amtech26EncPreproOn; _chkAlpha.IsChecked = p.SerialAlphaSubOn;
    }

    public void SaveToProfile(DeviceProfile p)
    {
        p.HexPreproOn = _chkHexOn.IsChecked == true; p.HexTrimLeadingZeros = _chkTrim.IsChecked == true;
        p.HexTotalBits = (int)(_numTotal.Value ?? 0);
        p.HexSiteStart = (int)(_numSStart.Value ?? 0); p.HexSiteLen = (int)(_numSLen.Value ?? 0); p.HexSiteChars = (int)(_numSChars.Value ?? 0);
        p.HexIdStart = (int)(_numIStart.Value ?? 0); p.HexIdLen = (int)(_numILen.Value ?? 0); p.HexIdChars = (int)(_numIChars.Value ?? 0);
        p.Amtech26EncPreproOn = _chkAmtech.IsChecked == true; p.SerialAlphaSubOn = _chkAlpha.IsChecked == true;
    }
}

/// <summary>716 Utilities (`utilities`).</summary>
public sealed class UtilitiesView : UserControl, IProfileView
{
    private readonly Func<CommSettings> _getSettings;
    private readonly TextBox _txtVer;
    private readonly TextBlock _lblStatus;
    private readonly NumericUpDown _numFreq, _numSerBeep, _numI1Beep, _numMagInt, _numWieInt;
    private readonly RadioButton _rbStartOn, _rbStartOff, _rbMag50, _rbMag100, _rbMag150, _rbWie50, _rbWie100, _rbWie150;

    private static string DefaultClonePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "IBC", "716Utility", "716clone.dat");

    public UtilitiesView(Func<CommSettings> getSettings)
    {
        _getSettings = getSettings;

        var btnVer = UiKit.MakeSecondaryButton("Click for Version", 155);
        _txtVer = new TextBox { Width = 420, Padding = new Thickness(8, 5, 8, 5), IsReadOnly = true, FontFamily = UiKit.MonoFamily, CornerRadius = new CornerRadius(0) };
        btnVer.Click += async (_, _) => await RunActionAsync("Identifying converter...", proto =>
        {
            var id = proto.IdentifyConverter();
            if (id is null) return (false, "Unable to communicate with 716");
            Dispatcher.UIThread.Post(() => _txtVer.Text = id.RawResponse);
            return (true, $"Identified: {id.RawResponse}");
        });

        var btnReset = UiKit.MakeSecondaryButton("Click to Reset", 155);
        btnReset.Click += async (_, _) => await RunActionAsync("Resetting 716...", p =>
            p.ResetConverter() ? (true, "716 Reset complete.") : (false, "Unable to reset 716."));

        var btnRestart = UiKit.MakeSecondaryButton("Click to Restart (v1.96+)", 185);
        btnRestart.Click += async (_, _) => await RunActionAsync("Restarting 716...", p =>
            p.RestartConverter() ? (true, "716 Restart command sent.") : (false, "Unable to restart 716."));

        var btnReadClone = UiKit.MakeSecondaryButton("Read from 716 (Clone)", 175);
        btnReadClone.Click += async (_, _) => await RunCloneAsync(true);

        var btnWriteClone = UiKit.MakeSecondaryButton("Clone to new 716", 175);
        btnWriteClone.Click += async (_, _) => await RunCloneAsync(false);

        _lblStatus = UiKit.MakeLabel("Ready.", true);
        _lblStatus.Foreground = UiKit.PrimaryAccent;

        var devStack = new StackPanel { Spacing = 8 };
        var r1 = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 }; r1.Children.Add(btnVer); r1.Children.Add(_txtVer);
        var r2 = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 }; r2.Children.Add(btnReset); r2.Children.Add(btnRestart);
        var r3 = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 }; r3.Children.Add(btnReadClone); r3.Children.Add(btnWriteClone);
        devStack.Children.Add(r1); devStack.Children.Add(r2); devStack.Children.Add(r3); devStack.Children.Add(_lblStatus);

        _numFreq = UiKit.MakeNum(10, 255, 70);
        _numSerBeep = UiKit.MakeNum(1, 255, 2);
        _numI1Beep = UiKit.MakeNum(1, 255, 2);
        var gBeep = new Grid { ColumnDefinitions = new ColumnDefinitions("185,124"), RowDefinitions = new RowDefinitions("Auto,Auto,Auto") };
        Put(gBeep, UiKit.MakeLabel("Frequency:"), 0, 0); Put(gBeep, _numFreq, 1, 0);
        Put(gBeep, UiKit.MakeLabel("Serial In Beep Time:"), 0, 1); Put(gBeep, _numSerBeep, 1, 1);
        Put(gBeep, UiKit.MakeLabel("Wie/ABA In Beep Time:"), 0, 2); Put(gBeep, _numI1Beep, 1, 2);

        _rbStartOn = UiKit.MakeRadio("On", "start_beep");
        _rbStartOff = UiKit.MakeRadio("Off", "start_beep");
        var startBody = new StackPanel { Spacing = 6 };
        startBody.Children.Add(_rbStartOn); startBody.Children.Add(_rbStartOff);

        var row2 = new WrapPanel();
        row2.Children.Add(UiKit.MakeCard("Beeper Frequency and Duration", gBeep, 355));
        row2.Children.Add(UiKit.MakeCard("Startup Beep", startBody, 170));

        _numMagInt = UiKit.MakeNum(1, 5, 1);
        _numWieInt = UiKit.MakeNum(1, 5, 1);
        _rbMag50 = UiKit.MakeRadio("50us", "mag_p"); _rbMag100 = UiKit.MakeRadio("100us", "mag_p"); _rbMag150 = UiKit.MakeRadio("150us", "mag_p");
        _rbWie50 = UiKit.MakeRadio("50us", "wie_p"); _rbWie100 = UiKit.MakeRadio("100us", "wie_p"); _rbWie150 = UiKit.MakeRadio("150us", "wie_p");

        var gTime = new Grid { ColumnDefinitions = new ColumnDefinitions("185,124,185,124"), RowDefinitions = new RowDefinitions("Auto,Auto,Auto") };
        Put(gTime, UiKit.MakeLabel("Mag Pulse Interval:"), 0, 0); Put(gTime, _numMagInt, 1, 0);
        Put(gTime, UiKit.MakeLabel("Wiegand Pulse Interval:"), 2, 0); Put(gTime, _numWieInt, 3, 0);
        var mp = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 }; mp.Children.Add(_rbMag50); mp.Children.Add(_rbMag100); mp.Children.Add(_rbMag150);
        var wp = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 }; wp.Children.Add(_rbWie50); wp.Children.Add(_rbWie100); wp.Children.Add(_rbWie150);
        Grid.SetColumnSpan(mp, 3); Put(gTime, UiKit.MakeLabel("Mag Pulse Duration:"), 0, 1); Put(gTime, mp, 1, 1);
        Grid.SetColumnSpan(wp, 3); Put(gTime, UiKit.MakeLabel("Wiegand Pulse Duration:"), 0, 2); Put(gTime, wp, 1, 2);

        var root = new StackPanel();
        root.Children.Add(UiKit.MakeTitle("716 Utilities"));
        root.Children.Add(UiKit.MakeCard("Converter Actions (Serial Comm Mode)", devStack, 655));
        root.Children.Add(row2);
        root.Children.Add(UiKit.MakeCard("Wie/ABA Timing", gTime, 655));
        Content = UiKit.WrapScrollPage(root);
    }

    private static void Put(Grid g, Control c, int col, int row)
    {
        c.Margin = new Thickness(0, 3, 8, 3);
        Grid.SetColumn(c, col); Grid.SetRow(c, row); g.Children.Add(c);
    }

    private async Task RunActionAsync(string busy, Func<Ibc716Protocol, (bool Ok, string Msg)> action)
    {
        _lblStatus.Text = busy;
        _lblStatus.Foreground = UiKit.PrimaryAccent;
        var s = _getSettings();
        var (ok, msg) = await Task.Run(() =>
        {
            using var t = new DeviceTransport();
            if (!t.Open(s, out var err)) return (false, err);
            return action(new Ibc716Protocol(t));
        });
        _lblStatus.Text = msg;
        _lblStatus.Foreground = ok ? UiKit.SuccessAccent : UiKit.DangerAccent;
    }

    private async Task RunCloneAsync(bool isUpload)
    {
        var s = _getSettings();
        var log = new Progress<string>(m => Dispatcher.UIThread.Post(() => _lblStatus.Text = m));
        using var t = new DeviceTransport();
        if (!t.Open(s, out var err))
        {
            _lblStatus.Text = err;
            _lblStatus.Foreground = UiKit.DangerAccent;
            return;
        }
        var proto = new Ibc716Protocol(t);
        var (ok, msg) = isUpload
            ? await proto.CloneUploadAsync(DefaultClonePath, log)
            : await proto.CloneDownloadAsync(DefaultClonePath, log);
        _lblStatus.Text = msg;
        _lblStatus.Foreground = ok ? UiKit.SuccessAccent : UiKit.DangerAccent;
    }

    public void LoadFromProfile(DeviceProfile p)
    {
        _numFreq.Value = Math.Clamp(p.SpeakerFreq, 10, 255);
        _numSerBeep.Value = Math.Clamp(p.SpeakerTimeSerial, 1, 255);
        _numI1Beep.Value = Math.Clamp(p.SpeakerTimeInput1, 1, 255);
        _rbStartOn.IsChecked = p.StartupBeepOn; _rbStartOff.IsChecked = !p.StartupBeepOn;
        _numMagInt.Value = Math.Clamp(p.MagInterval, 1, 5);
        _numWieInt.Value = Math.Clamp(p.WieInterval, 1, 5);
        _rbMag50.IsChecked = p.MagPulse == 0; _rbMag100.IsChecked = p.MagPulse == 1; _rbMag150.IsChecked = p.MagPulse == 2;
        _rbWie50.IsChecked = p.WiePulse == 0; _rbWie100.IsChecked = p.WiePulse == 1; _rbWie150.IsChecked = p.WiePulse == 2;
    }

    public void SaveToProfile(DeviceProfile p)
    {
        p.SpeakerFreq = (int)(_numFreq.Value ?? 70);
        p.SpeakerTimeSerial = (int)(_numSerBeep.Value ?? 2);
        p.SpeakerTimeInput1 = (int)(_numI1Beep.Value ?? 2);
        p.StartupBeepOn = _rbStartOn.IsChecked == true;
        p.MagInterval = (int)(_numMagInt.Value ?? 1);
        p.WieInterval = (int)(_numWieInt.Value ?? 1);
        p.MagPulse = _rbMag50.IsChecked == true ? 0 : _rbMag150.IsChecked == true ? 2 : 1;
        p.WiePulse = _rbWie50.IsChecked == true ? 0 : _rbWie150.IsChecked == true ? 2 : 1;
    }
}

/// <summary>Flash Firmware Download (`flashdl`).</summary>
public sealed class FlashDownloadView : UserControl
{
    private readonly Func<CommSettings> _getSettings;
    private readonly TextBox _txtPath;
    private readonly ProgressBar _progress;
    private readonly TextBlock _lblStatus;
    private readonly Button _btnStart;

    public FlashDownloadView(Func<CommSettings> getSettings)
    {
        _getSettings = getSettings;

        _txtPath = new TextBox { Width = 430, Padding = new Thickness(8, 5, 8, 5), IsReadOnly = true, FontFamily = UiKit.MonoFamily, CornerRadius = new CornerRadius(0) };
        var btnBrowse = UiKit.MakeSecondaryButton("Select File to Download", 175);
        btnBrowse.Click += async (_, _) =>
        {
            var top = TopLevel.GetTopLevel(this);
            if (top is null) return;
            var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Select 716/718 Firmware File (.bin)",
                AllowMultiple = false,
                FileTypeFilter = [new FilePickerFileType("Bin Files") { Patterns = ["*.bin"] }, FilePickerFileTypes.All]
            });
            if (files.Count > 0) _txtPath.Text = files[0].Path.LocalPath;
        };

        _btnStart = UiKit.MakePrimaryButton("Start Flash Download", 180);
        _btnStart.Click += async (_, _) => await StartFlashAsync();

        _progress = new ProgressBar { Minimum = 0, Maximum = 100, Height = 20, Width = 610 };
        _lblStatus = UiKit.MakeLabel("Select a .bin firmware file and click 'Start Flash Download'.");

        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        row.Children.Add(_txtPath); row.Children.Add(btnBrowse);

        var body = new StackPanel { Spacing = 10 };
        body.Children.Add(row);
        body.Children.Add(_btnStart);
        body.Children.Add(_progress);
        body.Children.Add(_lblStatus);

        var root = new StackPanel();
        root.Children.Add(UiKit.MakeTitle("716 Flash Download"));
        root.Children.Add(UiKit.MakeCard("Firmware Binary (.bin)", body, 650));
        Content = UiKit.WrapScrollPage(root);
    }

    private async Task StartFlashAsync()
    {
        var path = _txtPath.Text ?? "";
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            _lblStatus.Text = "Please select a valid .bin firmware file first.";
            _lblStatus.Foreground = UiKit.DangerAccent;
            return;
        }

        _btnStart.IsEnabled = false;
        _progress.Value = 0;
        var log = new Progress<string>(m => Dispatcher.UIThread.Post(() => _lblStatus.Text = m));
        var pct = new Progress<int>(p => Dispatcher.UIThread.Post(() => _progress.Value = Math.Clamp(p, 0, 100)));

        try
        {
            using var t = new DeviceTransport();
            if (!t.Open(_getSettings(), out var err))
            {
                _lblStatus.Text = err;
                _lblStatus.Foreground = UiKit.DangerAccent;
                return;
            }
            var (ok, msg) = await new Ibc716Protocol(t).FlashDownloadAsync(path, log, pct);
            _lblStatus.Text = msg;
            _lblStatus.Foreground = ok ? UiKit.SuccessAccent : UiKit.DangerAccent;
        }
        finally
        {
            _btnStart.IsEnabled = true;
        }
    }
}

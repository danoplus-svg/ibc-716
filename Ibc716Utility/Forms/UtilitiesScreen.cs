using Ibc716Utility.Comms;
using Ibc716Utility.Models;

namespace Ibc716Utility.Forms;

/// <summary>Port of VB6 `utilities` (716 Utilities: Version ID, Reset, Restart, Clone, Beeper, Timing).</summary>
public sealed class UtilitiesScreen : UserControl, IProfileScreen
{
    private readonly Func<CommSettings> _getSettings;
    private readonly TextBox _txtVersion;
    private readonly Label _lblActionStatus;
    private readonly NumericUpDown _numFreq, _numSerBeep, _numI1Beep, _numMagInt, _numWieInt;
    private readonly RadioButton _rbStartOn, _rbStartOff;
    private readonly RadioButton _rbMag50, _rbMag100, _rbMag150;
    private readonly RadioButton _rbWie50, _rbWie100, _rbWie150;

    private static string DefaultClonePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "IBC", "716Utility", "716clone.dat");

    public UtilitiesScreen(Func<CommSettings> getSettings)
    {
        _getSettings = getSettings;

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

        flow.Controls.Add(UiHelpers.MakeTitle("716 Utilities"));

        // Row 1: Version ID + Reset + Restart + Cloning
        var grpDev = UiHelpers.MakeGroup("Converter Actions (Serial Comm Mode)", 660, 185);
        var tblDev = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 4 };

        var btnVer = new Button { Text = "Click for Version", Width = 145, Height = 28 };
        _txtVersion = new TextBox { Width = 280, ReadOnly = true, Font = UiHelpers.MonoFont };
        btnVer.Click += async (_, _) => await RunDeviceActionAsync("Identifying converter...", proto =>
        {
            var id = proto.IdentifyConverter();
            if (id is null) return (false, "Unable to communicate with 716");
            BeginInvoke(() => _txtVersion.Text = id.RawResponse);
            return (true, $"Identified: {id.RawResponse}");
        });

        var btnReset = new Button { Text = "Click to Reset", Width = 145, Height = 28 };
        btnReset.Click += async (_, _) => await RunDeviceActionAsync("Resetting 716...", proto =>
            proto.ResetConverter() ? (true, "716 Reset complete.") : (false, "Unable to reset 716."));

        var btnRestart = new Button { Text = "Click to Restart (v1.96+)", Width = 175, Height = 28 };
        btnRestart.Click += async (_, _) => await RunDeviceActionAsync("Restarting 716...", proto =>
            proto.RestartConverter() ? (true, "716 Restart command sent.") : (false, "Unable to restart 716."));

        var btnReadClone = new Button { Text = "Read from 716 (Clone)", Width = 165, Height = 28 };
        btnReadClone.Click += async (_, _) => await RunCloneAsync(isUpload: true);

        var btnWriteClone = new Button { Text = "Clone to new 716", Width = 165, Height = 28 };
        btnWriteClone.Click += async (_, _) => await RunCloneAsync(isUpload: false);

        _lblActionStatus = UiHelpers.MakeLabel("Ready.");
        _lblActionStatus.ForeColor = Color.DarkBlue;

        tblDev.Controls.Add(btnVer, 0, 0);       tblDev.Controls.Add(_txtVersion, 1, 0); tblDev.SetColumnSpan(_txtVersion, 2);
        tblDev.Controls.Add(btnReset, 0, 1);     tblDev.Controls.Add(btnRestart, 1, 1);
        tblDev.Controls.Add(btnReadClone, 0, 2); tblDev.Controls.Add(btnWriteClone, 1, 2);
        tblDev.Controls.Add(_lblActionStatus, 0, 3); tblDev.SetColumnSpan(_lblActionStatus, 3);
        grpDev.Controls.Add(tblDev);
        flow.Controls.Add(grpDev);

        // Row 2: Beeper Frequency & Duration + Startup Beep
        var row2 = new FlowLayoutPanel { AutoSize = true, WrapContents = false };

        var grpBeep = UiHelpers.MakeGroup("Beeper Frequency and Duration", 340, 152);
        var tblB = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3 };
        _numFreq = UiHelpers.MakeNum(0, 255, 70);
        _numSerBeep = UiHelpers.MakeNum(0, 99, 2);
        _numI1Beep = UiHelpers.MakeNum(0, 99, 2);
        tblB.Controls.Add(UiHelpers.MakeLabel("Frequency:"), 0, 0);            tblB.Controls.Add(_numFreq, 1, 0);
        tblB.Controls.Add(UiHelpers.MakeLabel("Serial In Beep Time:"), 0, 1);  tblB.Controls.Add(_numSerBeep, 1, 1);
        tblB.Controls.Add(UiHelpers.MakeLabel("Wie/ABA In Beep Time:"), 0, 2); tblB.Controls.Add(_numI1Beep, 1, 2);
        grpBeep.Controls.Add(tblB);

        var grpStart = UiHelpers.MakeGroup("Startup Beep", 160, 152);
        _rbStartOn = UiHelpers.MakeRadio("On");   _rbStartOn.Location = new Point(16, 44);
        _rbStartOff = UiHelpers.MakeRadio("Off"); _rbStartOff.Location = new Point(16, 76);
        grpStart.Controls.AddRange([_rbStartOn, _rbStartOff]);

        row2.Controls.AddRange([grpBeep, grpStart]);
        flow.Controls.Add(row2);

        // Row 3: Wie/ABA Timing
        var grpTiming = UiHelpers.MakeGroup("Wie/ABA Timing", 660, 180);
        var tblT = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 4 };
        _numMagInt = UiHelpers.MakeNum(0, 99, 1);
        _numWieInt = UiHelpers.MakeNum(0, 99, 1);

        var magPanel = new FlowLayoutPanel { AutoSize = true };
        _rbMag50 = UiHelpers.MakeRadio("50us");
        _rbMag100 = UiHelpers.MakeRadio("100us");
        _rbMag150 = UiHelpers.MakeRadio("150us");
        magPanel.Controls.AddRange([_rbMag50, _rbMag100, _rbMag150]);

        var wiePanel = new FlowLayoutPanel { AutoSize = true };
        _rbWie50 = UiHelpers.MakeRadio("50us");
        _rbWie100 = UiHelpers.MakeRadio("100us");
        _rbWie150 = UiHelpers.MakeRadio("150us");
        wiePanel.Controls.AddRange([_rbWie50, _rbWie100, _rbWie150]);

        tblT.Controls.Add(UiHelpers.MakeLabel("Mag Pulse Interval:"), 0, 0); tblT.Controls.Add(_numMagInt, 1, 0);
        tblT.Controls.Add(UiHelpers.MakeLabel("Wiegand Pulse Interval:"), 2, 0); tblT.Controls.Add(_numWieInt, 3, 0);
        tblT.Controls.Add(UiHelpers.MakeLabel("Mag Pulse Duration:"), 0, 1); tblT.Controls.Add(magPanel, 1, 1); tblT.SetColumnSpan(magPanel, 3);
        tblT.Controls.Add(UiHelpers.MakeLabel("Wiegand Pulse Duration:"), 0, 2); tblT.Controls.Add(wiePanel, 1, 2); tblT.SetColumnSpan(wiePanel, 3);

        grpTiming.Controls.Add(tblT);
        flow.Controls.Add(grpTiming);

        Controls.Add(flow);
    }

    private async Task RunDeviceActionAsync(string busyText, Func<Ibc716Protocol, (bool Ok, string Msg)> action)
    {
        _lblActionStatus.Text = busyText;
        _lblActionStatus.ForeColor = Color.DarkBlue;
        var settings = _getSettings();

        var (ok, msg) = await Task.Run(() =>
        {
            using var transport = new DeviceTransport();
            if (!transport.Open(settings, out var openErr))
                return (false, openErr);
            var proto = new Ibc716Protocol(transport);
            return action(proto);
        });

        _lblActionStatus.Text = msg;
        _lblActionStatus.ForeColor = ok ? Color.DarkGreen : Color.DarkRed;
    }

    private async Task RunCloneAsync(bool isUpload)
    {
        var settings = _getSettings();
        var log = new Progress<string>(s => _lblActionStatus.Text = s);
        _lblActionStatus.ForeColor = Color.DarkBlue;

        using var transport = new DeviceTransport();
        if (!transport.Open(settings, out var openErr))
        {
            _lblActionStatus.Text = openErr;
            _lblActionStatus.ForeColor = Color.DarkRed;
            return;
        }

        var proto = new Ibc716Protocol(transport);
        var (ok, msg) = isUpload
            ? await proto.CloneUploadAsync(DefaultClonePath, log)
            : await proto.CloneDownloadAsync(DefaultClonePath, log);

        _lblActionStatus.Text = msg;
        _lblActionStatus.ForeColor = ok ? Color.DarkGreen : Color.DarkRed;
    }

    public void LoadFromProfile(DeviceProfile p)
    {
        _numFreq.Value = Math.Clamp(p.SpeakerFreq, 0, 255);
        _numSerBeep.Value = Math.Clamp(p.SpeakerTimeSerial, 0, 99);
        _numI1Beep.Value = Math.Clamp(p.SpeakerTimeInput1, 0, 99);
        _rbStartOn.Checked = p.StartupBeepOn;
        _rbStartOff.Checked = !p.StartupBeepOn;
        _numMagInt.Value = Math.Clamp(p.MagInterval, 0, 99);
        _numWieInt.Value = Math.Clamp(p.WieInterval, 0, 99);
        _rbMag50.Checked = p.MagPulse == 0;
        _rbMag100.Checked = p.MagPulse == 1;
        _rbMag150.Checked = p.MagPulse == 2;
        _rbWie50.Checked = p.WiePulse == 0;
        _rbWie100.Checked = p.WiePulse == 1;
        _rbWie150.Checked = p.WiePulse == 2;
    }

    public void SaveToProfile(DeviceProfile p)
    {
        p.SpeakerFreq = (int)_numFreq.Value;
        p.SpeakerTimeSerial = (int)_numSerBeep.Value;
        p.SpeakerTimeInput1 = (int)_numI1Beep.Value;
        p.StartupBeepOn = _rbStartOn.Checked;
        p.MagInterval = (int)_numMagInt.Value;
        p.WieInterval = (int)_numWieInt.Value;
        p.MagPulse = _rbMag50.Checked ? 0 : _rbMag150.Checked ? 2 : 1;
        p.WiePulse = _rbWie50.Checked ? 0 : _rbWie150.Checked ? 2 : 1;
    }
}

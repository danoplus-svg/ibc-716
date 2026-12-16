using Ibc716Utility.Comms;
using Ibc716Utility.Models;

namespace Ibc716Utility.Forms;

/// <summary>Port of VB6 `flashdl` (716 Flash Download).</summary>
public sealed class FlashDownloadScreen : UserControl
{
    private readonly Func<CommSettings> _getSettings;
    private readonly TextBox _txtFilePath;
    private readonly ProgressBar _progress;
    private readonly Label _lblStatus;
    private readonly Button _btnStart;
    private CancellationTokenSource? _cts;

    public FlashDownloadScreen(Func<CommSettings> getSettings)
    {
        _getSettings = getSettings;

        Dock = DockStyle.Fill;
        Padding = new Padding(14);
        BackColor = SystemColors.Control;

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false
        };

        flow.Controls.Add(UiHelpers.MakeTitle("716 Flash Download"));

        var grp = UiHelpers.MakeGroup("Firmware Binary (.bin)", 560, 210);
        var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, Padding = new Padding(6) };

        _txtFilePath = new TextBox { Width = 360, ReadOnly = true, Font = UiHelpers.MonoFont };
        var btnBrowse = new Button { Text = "Select File to Download", Width = 165, Height = 28 };
        btnBrowse.Click += (_, _) =>
        {
            using var dlg = new OpenFileDialog
            {
                Filter = "Bin Files (*.bin)|*.bin|All Files (*.*)|*.*",
                Title = "Select 716/718 Firmware File"
            };
            if (dlg.ShowDialog(this) == DialogResult.OK)
                _txtFilePath.Text = dlg.FileName;
        };

        _btnStart = new Button
        {
            Text = "Start Flash Download",
            Width = 175,
            Height = 32,
            BackColor = Color.FromArgb(24, 90, 165),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        _btnStart.Click += async (_, _) => await StartFlashAsync();

        _progress = new ProgressBar { Width = 520, Height = 22, Minimum = 0, Maximum = 100 };
        _lblStatus = UiHelpers.MakeLabel("Select a .bin firmware file and click 'Start Flash Download'.");

        tbl.Controls.Add(_txtFilePath, 0, 0); tbl.Controls.Add(btnBrowse, 1, 0);
        tbl.Controls.Add(_btnStart, 0, 1);
        tbl.Controls.Add(_progress, 0, 2);    tbl.SetColumnSpan(_progress, 2);
        tbl.Controls.Add(_lblStatus, 0, 3);   tbl.SetColumnSpan(_lblStatus, 2);

        grp.Controls.Add(tbl);
        flow.Controls.Add(grp);
        Controls.Add(flow);
    }

    private async Task StartFlashAsync()
    {
        if (string.IsNullOrWhiteSpace(_txtFilePath.Text) || !File.Exists(_txtFilePath.Text))
        {
            MessageBox.Show(this, "Please select a valid .bin firmware file first.", "716 Flash Download", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _btnStart.Enabled = false;
        _progress.Value = 0;
        _cts?.Dispose();
        _cts = new CancellationTokenSource();

        var log = new Progress<string>(s => _lblStatus.Text = s);
        var pct = new Progress<int>(p => _progress.Value = Math.Clamp(p, 0, 100));

        try
        {
            using var transport = new DeviceTransport();
            if (!transport.Open(_getSettings(), out var err))
            {
                _lblStatus.Text = err;
                _lblStatus.ForeColor = Color.DarkRed;
                return;
            }

            var proto = new Ibc716Protocol(transport);
            var (ok, msg) = await proto.FlashDownloadAsync(_txtFilePath.Text, log, pct, _cts.Token);
            _lblStatus.Text = msg;
            _lblStatus.ForeColor = ok ? Color.DarkGreen : Color.DarkRed;
        }
        catch (Exception ex)
        {
            _lblStatus.Text = $"Flash error: {ex.Message}";
            _lblStatus.ForeColor = Color.DarkRed;
        }
        finally
        {
            _btnStart.Enabled = true;
        }
    }
}

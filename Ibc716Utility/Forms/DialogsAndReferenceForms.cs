using System.Numerics;
using System.Reflection;
using System.Text;
using Ibc716Utility.Comms;
using Ibc716Utility.Data;
using Ibc716Utility.Models;

namespace Ibc716Utility.Forms;

/// <summary>Port of VB6 `profilepop` (Load / Delete Profile dialog).</summary>
public sealed class LoadProfileDialog : Form
{
    private readonly ListBox _list;
    public string? SelectedProfile => _list.SelectedItem as string;

    public LoadProfileDialog(IEnumerable<string> profiles, bool isDeleteMode = false)
    {
        Text = isDeleteMode ? "Delete Profile" : "Load Profile";
        Size = new Size(340, 380);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var lbl = new Label
        {
            Text = isDeleteMode
                ? "Select a profile to delete (Default cannot be deleted):"
                : "Double-click or select a profile to load:",
            Dock = DockStyle.Top,
            Height = 32,
            Padding = new Padding(10, 8, 10, 0)
        };

        _list = new ListBox { Dock = DockStyle.Fill, Font = UiHelpers.BodyFont, IntegralHeight = false };
        foreach (var p in profiles) _list.Items.Add(p);
        if (_list.Items.Count > 0) _list.SelectedIndex = 0;
        _list.DoubleClick += (_, _) =>
        {
            if (_list.SelectedItem is not null) { DialogResult = DialogResult.OK; Close(); }
        };

        var pnlBtn = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(8) };
        var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Width = 80 };
        var btnOk = new Button { Text = isDeleteMode ? "Delete" : "Load", DialogResult = DialogResult.OK, Width = 80 };
        pnlBtn.Controls.AddRange([btnCancel, btnOk]);

        Controls.Add(_list);
        Controls.Add(lbl);
        Controls.Add(pnlBtn);
        AcceptButton = btnOk;
        CancelButton = btnCancel;
    }
}

/// <summary>Port of VB6 `saveprofile` (Save Profile dialog).</summary>
public sealed class SaveProfileDialog : Form
{
    private readonly ListBox _list;
    private readonly TextBox _txtName;
    public string ProfileName => _txtName.Text.Trim();

    public SaveProfileDialog(IEnumerable<string> existingProfiles, string currentName)
    {
        Text = "Save Profile";
        Size = new Size(400, 410);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var lblInfo = new Label
        {
            Text = "Double-click an existing profile to overwrite, or enter a new profile name below:",
            Dock = DockStyle.Top,
            Height = 40,
            Padding = new Padding(10, 8, 10, 0)
        };

        _txtName = new TextBox { Text = currentName, Location = new Point(10, 28), Width = 360, Font = UiHelpers.BodyFont };

        _list = new ListBox { Dock = DockStyle.Fill, Font = UiHelpers.BodyFont };
        foreach (var p in existingProfiles) _list.Items.Add(p);
        _list.SelectedIndexChanged += (_, _) =>
        {
            if (_list.SelectedItem is string s) _txtName.Text = s;
        };
        _list.DoubleClick += (_, _) =>
        {
            if (_list.SelectedItem is string s)
            {
                _txtName.Text = s;
                ConfirmAndClose(existingProfiles);
            }
        };

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 92, Padding = new Padding(10) };
        var lblNew = new Label { Text = "Profile Name:", Location = new Point(10, 8), AutoSize = true };

        var btnSave = new Button { Text = "Save Profile", Location = new Point(185, 58), Width = 100, Height = 26 };
        btnSave.Click += (_, _) => ConfirmAndClose(existingProfiles);
        var btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(290, 58), Width = 80, Height = 26 };

        bottom.Controls.AddRange([lblNew, _txtName, btnSave, btnCancel]);
        Controls.Add(_list);
        Controls.Add(lblInfo);
        Controls.Add(bottom);
        AcceptButton = btnSave;
        CancelButton = btnCancel;
    }

    private void ConfirmAndClose(IEnumerable<string> existing)
    {
        if (string.IsNullOrWhiteSpace(ProfileName))
        {
            MessageBox.Show(this, "Please enter a profile name.", "Save Profile", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (existing.Any(p => string.Equals(p, ProfileName, StringComparison.OrdinalIgnoreCase)))
        {
            if (MessageBox.Show(this, $"'{ProfileName}' already exists — overwrite it?", "Save Profile",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
        }
        DialogResult = DialogResult.OK;
        Close();
    }
}

/// <summary>Port of VB6 `pgmform` (Programming 716 progress log modal).</summary>
public sealed class ProgramProgressForm : Form
{
    private readonly TextBox _txtLog;
    private readonly Button _btnClose;
    private readonly CancellationTokenSource _cts = new();

    public ProgramProgressForm()
    {
        Text = "Programming 716/718 Converter";
        Size = new Size(540, 380);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;

        _txtLog = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            Font = UiHelpers.MonoFont,
            BackColor = Color.White
        };

        var pnl = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(8) };
        _btnClose = new Button { Text = "Cancel", Width = 95, Height = 28 };
        _btnClose.Click += (_, _) =>
        {
            if (_btnClose.Text == "Cancel") _cts.Cancel();
            else Close();
        };
        pnl.Controls.Add(_btnClose);

        Controls.Add(_txtLog);
        Controls.Add(pnl);
    }

    public async Task RunAsync(CommSettings settings, DeviceProfile profile)
    {
        var log = new Progress<string>(line =>
        {
            _txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {line}{Environment.NewLine}");
        });

        try
        {
            using var transport = new DeviceTransport();
            if (!transport.Open(settings, out var openMsg))
            {
                ((IProgress<string>)log).Report(openMsg);
                return;
            }
            ((IProgress<string>)log).Report(openMsg);

            var proto = new Ibc716Protocol(transport);
            var (ok, summary) = await proto.ProgramConverterAsync(profile, log, _cts.Token);
            ((IProgress<string>)log).Report(ok ? $"SUCCESS: {summary}" : $"FAILED: {summary}");
        }
        catch (OperationCanceledException)
        {
            ((IProgress<string>)log).Report("Programming Stopped by user.");
        }
        catch (Exception ex)
        {
            ((IProgress<string>)log).Report($"Error downloading: {ex.Message}");
        }
        finally
        {
            _btnClose.Text = "Close";
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _cts.Dispose();
        base.Dispose(disposing);
    }
}

/// <summary>Port of VB6 `bitsize` (Bit Size Table — 1 to 64 bit maximum decimal/hex values).</summary>
public sealed class BitSizeTableForm : Form
{
    public BitSizeTableForm()
    {
        Text = "Bit Size Table";
        Size = new Size(560, 540);
        StartPosition = FormStartPosition.CenterParent;

        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            Font = UiHelpers.MonoFont,
            BackgroundColor = Color.White
        };

        grid.Columns.Add("Bits", "Bits");
        grid.Columns.Add("MaxDec", "Max Unsigned Value (Dec)");
        grid.Columns.Add("MaxHex", "Max Value (Hex)");
        grid.Columns[0].FillWeight = 18;
        grid.Columns[1].FillWeight = 46;
        grid.Columns[2].FillWeight = 36;

        for (int bits = 1; bits <= 64; bits++)
        {
            var maxVal = (BigInteger.One << bits) - 1;
            grid.Rows.Add(bits, maxVal.ToString("N0"), "0x" + maxVal.ToString("X"));
        }

        Controls.Add(grid);
    }
}

/// <summary>Port of VB6 `wiring` (716/718 and 716R/718R Wiring Color Codes).</summary>
public sealed class WiringCodesForm : Form
{
    private sealed record WireRow(string ColorName, Color Swatch, string Signal);

    private static readonly WireRow[] Standard716 =
    [
        new("Red",    Color.Red,          "+VDC"),
        new("Black",  Color.Black,        "GND"),
        new("Brown",  Color.SaddleBrown,  "LED / F2F OUT"),
        new("Orange", Color.DarkOrange,   "Media OUT"),
        new("White",  Color.White,        "Data 1 IN / Mag Data IN"),
        new("Green",  Color.ForestGreen,  "Data 0 IN / Mag Clock IN"),
        new("Blue",   Color.RoyalBlue,    "Data 1 OUT / Mag Data OUT"),
        new("Yellow", Color.Gold,         "Data 0 OUT / Mag Clock OUT")
    ];

    private static readonly WireRow[] Relay716R =
    [
        new("Red",    Color.Red,          "+VDC"),
        new("Black",  Color.Black,        "GND"),
        new("Brown",  Color.SaddleBrown,  "LED OUT"),
        new("White",  Color.White,        "Data 1 IN / Mag Data IN"),
        new("Green",  Color.ForestGreen,  "Data 0 IN / Mag Clock IN"),
        new("Yellow", Color.Gold,         "Relay Common"),
        new("Blue",   Color.RoyalBlue,    "Relay Normally Open"),
        new("Orange", Color.DarkOrange,   "Relay Normally Closed")
    ];

    public WiringCodesForm()
    {
        Text = "Wiring Codes";
        Size = new Size(740, 390);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;

        var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(12) };
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        tbl.Controls.Add(BuildWiringGroup("716 / 718 WIRING COLOR CODES", Standard716), 0, 0);
        tbl.Controls.Add(BuildWiringGroup("716R / 718R WIRING COLOR CODES", Relay716R), 1, 0);
        Controls.Add(tbl);
    }

    private static Panel BuildWiringGroup(string title, WireRow[] rows)
    {
        var grp = UiHelpers.MakeGroup(title);
        grp.Dock = DockStyle.Fill;
        var tbl = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = rows.Length };
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 36));
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 68));
        tbl.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        for (int i = 0; i < rows.Length; i++)
        {
            var r = rows[i];
            var swatch = new Panel
            {
                BackColor = r.Swatch,
                BorderStyle = BorderStyle.FixedSingle,
                Width = 26,
                Height = 14,
                Margin = new Padding(4, 6, 4, 4)
            };
            tbl.Controls.Add(swatch, 0, i);
            tbl.Controls.Add(UiHelpers.MakeLabel(r.ColorName, true), 1, i);
            tbl.Controls.Add(UiHelpers.MakeLabel(r.Signal), 2, i);
        }
        grp.Controls.Add(tbl);
        return grp;
    }
}

/// <summary>Port of VB6 `help` (Help viewer displaying embedded RTF extracted from 716V0199.exe).</summary>
public sealed class HelpForm : Form
{
    public HelpForm()
    {
        Text = "IBC 716/718 Utility Help";
        Size = new Size(760, 560);
        StartPosition = FormStartPosition.CenterParent;

        var rtb = new RichTextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BackColor = Color.White,
            BorderStyle = BorderStyle.None
        };

        var asm = Assembly.GetExecutingAssembly();
        var resName = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith("help.rtf", StringComparison.OrdinalIgnoreCase));
        if (resName is not null)
        {
            using var stream = asm.GetManifestResourceStream(resName);
            if (stream is not null)
            {
                using var sr = new StreamReader(stream, Encoding.Latin1);
                try { rtb.Rtf = sr.ReadToEnd(); }
                catch { rtb.Text = "IBC 716/718 Converter Utility Help.\r\nUse the left navigation sidebar to configure Serial, Wiegand, Magstripe, Preprocessors, Utilities, Terminal Mode, and Flash Download."; }
            }
        }
        else
        {
            rtb.Text = "IBC 716/718 Converter Utility Help.";
        }

        Controls.Add(rtb);
    }
}

/// <summary>Port of VB6 `Revisions` (716/718 Converter Revisions v1.94 – v1.99).</summary>
public sealed class RevisionsForm : Form
{
    public RevisionsForm()
    {
        Text = "716/718 Converter Revisions (Version 1.94 thru 1.99)";
        Size = new Size(560, 400);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;

        var rtb = new RichTextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BackColor = Color.White,
            Font = UiHelpers.BodyFont,
            BorderStyle = BorderStyle.None,
            Padding = new Padding(12),
            Text = """
                Version 1.99
                • Added support for serial to Wiegand bit simulation.

                Version 1.96
                • Added restart command (U) and 716 cloning support.

                Version 1.95
                • Added support for 250 bits of input and output.
                • Added support for Wieaba and Alpha Wie inputs.

                Version 1.94
                • Added support for zero suppression on serial outputs for Wiegand-to-serial and Mag-to-serial conversions.
                • Added support for a 3rd Wiegand input format and associated masking.

                Version 2.0 (.NET 10 Modernization)
                • Ported from VB6 to .NET 10 WinForms (C#).
                • Replaced DAO 3.6 / Access MDB with embedded SQLite.
                • Replaced MSCOMM32 / MSWINSCK OCXs with System.IO.Ports and TcpClient.
                • Preserved diagonal two-character hexadecimal control display in Terminal Mode.
                """
        };

        Controls.Add(rtb);
    }
}

/// <summary>Port of VB6 `about` (About dialog).</summary>
public sealed class AboutForm : Form
{
    public AboutForm(string dbPath)
    {
        Text = "About IBC 716/718 Converter Utility";
        Size = new Size(460, 230);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;

        var lbl = new Label
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            Font = UiHelpers.BodyFont,
            Text = $"""
                IBC 716/718 Converter Utility
                Version 1.99 (Modernized to .NET 10 WinForms)

                Original VB6 Utility: Updated 09/15/09
                Copyright 2006, International Bar Code (IBC, Inc.)

                SQLite Database:
                {dbPath}
                """
        };

        var btnOk = new Button { Text = "OK", DialogResult = DialogResult.OK, Dock = DockStyle.Bottom, Height = 32 };
        Controls.Add(lbl);
        Controls.Add(btnOk);
        AcceptButton = btnOk;
    }
}

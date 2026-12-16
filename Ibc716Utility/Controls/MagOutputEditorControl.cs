using Ibc716Utility.Forms;
using Ibc716Utility.Models;

namespace Ibc716Utility.Controls;

/// <summary>
/// Reusable editor for both `sertomag` (Serial to Mag) and `wiemagout` (Wie/Mag Input to Mag Output).
/// </summary>
public sealed class MagOutputEditorControl : UserControl
{
    private readonly RadioButton _rbTrack1;
    private readonly RadioButton _rbTrack2;
    private readonly CheckBox _chkDataUp;
    private readonly CheckBox _chkCStart;
    private readonly CheckBox _chkF2F;

    public MagOutputEditorControl(string screenTitle)
    {
        Dock = DockStyle.Fill;
        AutoScroll = true;
        Padding = new Padding(14);
        BackColor = SystemColors.Control;

        var layout = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true
        };

        layout.Controls.Add(UiHelpers.MakeTitle(screenTitle));

        var grp = UiHelpers.MakeGroup("Magstripe Output Emulation Options", 480, 210);
        var tbl = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            Padding = new Padding(6)
        };

        _rbTrack1 = UiHelpers.MakeRadio("Track 1 Emulation");
        _rbTrack2 = UiHelpers.MakeRadio("Track 2 Emulation");
        _chkDataUp = UiHelpers.MakeCheck("Data up with clock");
        _chkCStart = UiHelpers.MakeCheck("C start sentinel for Track 2 emulation");
        _chkF2F = UiHelpers.MakeCheck("F2F Output (v1.60+)");

        tbl.Controls.Add(_rbTrack1, 0, 0);
        tbl.Controls.Add(_rbTrack2, 0, 1);
        tbl.Controls.Add(_chkDataUp, 0, 2);
        tbl.Controls.Add(_chkCStart, 0, 3);
        tbl.Controls.Add(_chkF2F, 0, 4);

        grp.Controls.Add(tbl);
        layout.Controls.Add(grp);
        Controls.Add(layout);
    }

    public void BindFrom(MagOutputSettings m)
    {
        _rbTrack1.Checked = m.Track == 1;
        _rbTrack2.Checked = m.Track != 1;
        _chkDataUp.Checked = m.DataUpWithClock;
        _chkCStart.Checked = m.CStartSentinel;
        _chkF2F.Checked = m.F2FOutput;
    }

    public void BindTo(MagOutputSettings m)
    {
        m.Track = _rbTrack1.Checked ? 1 : 2;
        m.DataUpWithClock = _chkDataUp.Checked;
        m.CStartSentinel = _chkCStart.Checked;
        m.F2FOutput = _chkF2F.Checked;
    }
}

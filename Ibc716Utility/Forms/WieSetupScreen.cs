using Ibc716Utility.Models;

namespace Ibc716Utility.Forms;

/// <summary>Port of VB6 `wiesetup` (Wiegand and Magstripe Input General Settings).</summary>
public sealed class WieSetupScreen : UserControl, IProfileScreen
{
    private readonly RadioButton[] _rbInputTypes;
    private readonly RadioButton[] _rbConvTypes;
    private readonly RadioButton[] _rbDumpStyles;
    private readonly CheckBox _chkBeep, _chkMaskOn, _chkPar26, _chkZeroSuppress;

    private static readonly (int Code, string Label)[] InputTypes =
    [
        (1, "Wiegand"),
        (2, "Magstripe"),
        (3, "Wiegand and Magstripe"),
        (4, "Alpha Wie"),
        (5, "Wieaba")
    ];

    private static readonly (int Code, string Label)[] OutputConvTypes =
    [
        (1, "Aba Wiegand (wieaba)"),
        (2, "Alpha Wiegand"),
        (3, "Wiegand"),
        (4, "Wand Emulation"),
        (5, "Mag Emulation"),
        (6, "Serial"),
        (7, "Serial Dump")
    ];

    private static readonly (int Code, string Label)[] DumpStyles =
    [
        (0, "Mode 0  (1 char for each bit)"),
        (1, "Mode 1  (8 bits/char)"),
        (2, "Mode 2  (8 bits/char with preceding bit count)"),
        (3, "Mode 3  (hex, ignore leading zeroes)"),
        (4, "Mode 4  (hex, include leading zeroes)"),
        (5, "Mode 5  (8 bits/char, bit count, 8 chars always)"),
        (6, "Mode 6  (8 bits/char, bit count, 16 chars always)")
    ];

    public WieSetupScreen()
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

        flow.Controls.Add(UiHelpers.MakeTitle("Wiegand and Magstripe Input General Settings"));

        var topRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false };

        var grpIn = UiHelpers.MakeGroup("Input Type", 215, 255);
        var inFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true };
        _rbInputTypes = InputTypes.Select(t =>
        {
            var rb = UiHelpers.MakeRadio(t.Label);
            rb.Tag = t.Code;
            inFlow.Controls.Add(rb);
            return rb;
        }).ToArray();
        grpIn.Controls.Add(inFlow);

        var grpOut = UiHelpers.MakeGroup("Output Conversion Type", 220, 255);
        var outFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true };
        _rbConvTypes = OutputConvTypes.Select(t =>
        {
            var rb = UiHelpers.MakeRadio(t.Label);
            rb.Tag = t.Code;
            outFlow.Controls.Add(rb);
            return rb;
        }).ToArray();
        grpOut.Controls.Add(outFlow);

        var grpSpec = UiHelpers.MakeGroup("Special Functions", 265, 255);
        var specFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true };
        _chkBeep = UiHelpers.MakeCheck("Beep on a good conversion");
        _chkMaskOn = UiHelpers.MakeCheck("Masking On");
        _chkPar26 = UiHelpers.MakeCheck("26 bit Wiegand input parity check");
        _chkZeroSuppress = UiHelpers.MakeCheck("Zero Suppression (v1.94+)");
        specFlow.Controls.AddRange([_chkBeep, _chkMaskOn, _chkPar26, _chkZeroSuppress]);
        grpSpec.Controls.Add(specFlow);

        topRow.Controls.AddRange([grpIn, grpOut, grpSpec]);
        flow.Controls.Add(topRow);

        var grpDump = UiHelpers.MakeGroup("Dump Mode Options (v1.81+)", 724, 268);
        grpDump.AutoSize = true;
        grpDump.MinimumSize = new Size(724, 282);
        var dumpFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true };
        _rbDumpStyles = DumpStyles.Select(d =>
        {
            var rb = UiHelpers.MakeRadio(d.Label);
            rb.Tag = d.Code;
            dumpFlow.Controls.Add(rb);
            return rb;
        }).ToArray();
        grpDump.Controls.Add(dumpFlow);
        flow.Controls.Add(grpDump);

        Controls.Add(flow);
    }

    public void LoadFromProfile(DeviceProfile p)
    {
        foreach (var rb in _rbInputTypes) rb.Checked = (int)rb.Tag! == p.Input1Type;
        if (!_rbInputTypes.Any(r => r.Checked)) _rbInputTypes[0].Checked = true;

        foreach (var rb in _rbConvTypes) rb.Checked = (int)rb.Tag! == p.Input1ConvType;
        if (!_rbConvTypes.Any(r => r.Checked)) _rbConvTypes[2].Checked = true;

        foreach (var rb in _rbDumpStyles) rb.Checked = (int)rb.Tag! == p.DumpModeStyle;
        if (!_rbDumpStyles.Any(r => r.Checked)) _rbDumpStyles[0].Checked = true;

        _chkBeep.Checked = p.Input1GoodBeep;
        _chkMaskOn.Checked = p.Input1MaskingOn;
        _chkPar26.Checked = p.Input1ParityCheck26;
        _chkZeroSuppress.Checked = p.ZeroSuppression;
    }

    public void SaveToProfile(DeviceProfile p)
    {
        p.Input1Type = (int)(_rbInputTypes.FirstOrDefault(r => r.Checked)?.Tag ?? 5);
        p.Input1ConvType = (int)(_rbConvTypes.FirstOrDefault(r => r.Checked)?.Tag ?? 3);
        p.DumpModeStyle = (int)(_rbDumpStyles.FirstOrDefault(r => r.Checked)?.Tag ?? 0);
        p.Input1GoodBeep = _chkBeep.Checked;
        p.Input1MaskingOn = _chkMaskOn.Checked;
        p.Input1ParityCheck26 = _chkPar26.Checked;
        p.ZeroSuppression = _chkZeroSuppress.Checked;
    }
}

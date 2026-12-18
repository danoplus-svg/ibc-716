using Ibc716Utility.Forms;
using Ibc716Utility.Models;

namespace Ibc716Utility.Controls;

/// <summary>
/// Reusable 3-mask x 5-row editor for both `sermask` (Serial Input Masking)
/// and `wiemasking` (Wiegand &amp; Magstripe Input Masking).
/// </summary>
public sealed class MaskTableEditorControl : UserControl
{
    private sealed class SingleMaskGroup
    {
        public Panel Group { get; }
        public NumericUpDown? NumInputLen { get; }
        public CheckBox[] IsConst { get; } = new CheckBox[5];
        public NumericUpDown[] Start { get; } = new NumericUpDown[5];
        public NumericUpDown[] Len { get; } = new NumericUpDown[5];
        public TextBox[] ValueHex { get; } = new TextBox[5];

        public SingleMaskGroup(string title, bool showInputLength, string? note)
        {
            Group = UiHelpers.MakeGroup(title, 560, showInputLength ? 285 : (string.IsNullOrEmpty(note) ? 245 : 272));
            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 5,
                RowCount = 6,
                AutoSize = false
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 65));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 95));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 95));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
            for (int r = 0; r < 5; r++)
                grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));

            grid.Controls.Add(UiHelpers.MakeLabel("Position", true), 0, 0);
            grid.Controls.Add(UiHelpers.MakeLabel("Constant", true), 1, 0);
            grid.Controls.Add(UiHelpers.MakeLabel("Start", true), 2, 0);
            grid.Controls.Add(UiHelpers.MakeLabel("Length", true), 3, 0);
            grid.Controls.Add(UiHelpers.MakeLabel("Value (hex)", true), 4, 0);

            for (int i = 0; i < 5; i++)
            {
                int rowIdx = i + 1;
                grid.Controls.Add(UiHelpers.MakeLabel($"#{i + 1}"), 0, rowIdx);
                IsConst[i] = new CheckBox { AutoSize = true, Anchor = AnchorStyles.Left };
                Start[i] = UiHelpers.MakeNum(0, 99, 0, 72);
                Len[i] = UiHelpers.MakeNum(0, 99, 0, 72);
                ValueHex[i] = UiHelpers.MakeHexBox(2, "00", 64);

                grid.Controls.Add(IsConst[i], 1, rowIdx);
                grid.Controls.Add(Start[i], 2, rowIdx);
                grid.Controls.Add(Len[i], 3, rowIdx);
                grid.Controls.Add(ValueHex[i], 4, rowIdx);
            }

            if (showInputLength)
            {
                var foot = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 34, Padding = new Padding(0, 4, 0, 0), FlowDirection = FlowDirection.LeftToRight };
                foot.Controls.Add(UiHelpers.MakeLabel("Input Length:"));
                NumInputLen = UiHelpers.MakeNum(0, 99, 0, 72);
                foot.Controls.Add(NumInputLen);
                Group.Controls.Add(grid);
                Group.Controls.Add(foot);
            }
            else if (!string.IsNullOrEmpty(note))
            {
                var lblNote = UiHelpers.MakeLabel(note);
                lblNote.AutoSize = false;
                lblNote.Height = 24;
                lblNote.Dock = DockStyle.Bottom;
                lblNote.ForeColor = UiHelpers.TextMuted;
                Group.Controls.Add(grid);
                Group.Controls.Add(lblNote);
            }
            else
            {
                Group.Controls.Add(grid);
            }
        }

        public void BindFrom(MaskTable t)
        {
            if (NumInputLen is not null)
                NumInputLen.Value = Math.Clamp(t.InputLength, 0, 99);
            for (int i = 0; i < 5 && i < t.Rows.Length; i++)
            {
                IsConst[i].Checked = t.Rows[i].IsConstant;
                Start[i].Value = Math.Clamp(t.Rows[i].Start, 0, 99);
                Len[i].Value = Math.Clamp(t.Rows[i].Length, 0, 99);
                ValueHex[i].Text = t.Rows[i].ConstantValueHex;
            }
        }

        public void BindTo(MaskTable t)
        {
            if (NumInputLen is not null)
                t.InputLength = (int)NumInputLen.Value;
            if (t.Rows.Length < 5)
                t.Rows = [new(), new(), new(), new(), new()];
            for (int i = 0; i < 5; i++)
            {
                t.Rows[i].IsConstant = IsConst[i].Checked;
                t.Rows[i].Start = (int)Start[i].Value;
                t.Rows[i].Length = (int)Len[i].Value;
                t.Rows[i].ConstantValueHex = ValueHex[i].Text.Trim().ToUpperInvariant().PadLeft(2, '0');
            }
        }
    }

    private readonly CheckBox? _chkMaskingOn;
    private readonly SingleMaskGroup _mask1;
    private readonly SingleMaskGroup _mask2;
    private readonly SingleMaskGroup _mask3;

    public MaskTableEditorControl(string screenTitle, bool isSerialMask)
    {
        Dock = DockStyle.Fill;
        AutoScroll = true;
        Padding = new Padding(14);
        BackColor = UiHelpers.CanvasBg;

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true
        };

        flow.Controls.Add(UiHelpers.MakeTitle(screenTitle));

        if (isSerialMask)
        {
            var spGrp = UiHelpers.MakeGroup("Special Functions", 540, 68);
            _chkMaskingOn = UiHelpers.MakeCheck("Masking On");
            _chkMaskingOn.Location = new Point(14, 42);
            spGrp.Controls.Add(_chkMaskingOn);
            flow.Controls.Add(spGrp);

            _mask1 = new SingleMaskGroup("Mask # 1 (default)", false, null);
            _mask2 = new SingleMaskGroup("Mask # 2 (v1.7+)", true, null);
            _mask3 = new SingleMaskGroup("Mask # 3 (v1.7+)", true, null);
        }
        else
        {
            _mask1 = new SingleMaskGroup("Input Mask # 1", false, "Note: Mask # 1 is used for Wiegand input format # 1 and also for Magstripe input.");
            _mask2 = new SingleMaskGroup("Input Mask # 2", false, "Note: Mask # 2 is used for Wiegand input format # 2 only.");
            _mask3 = new SingleMaskGroup("Input Mask # 3 (v1.94+)", false, "Note: Mask # 3 is used for Wiegand input format # 3 only.");
        }

        flow.Controls.Add(_mask1.Group);
        flow.Controls.Add(_mask2.Group);
        flow.Controls.Add(_mask3.Group);
        Controls.Add(flow);
    }

    public void BindFrom(MaskTable m1, MaskTable m2, MaskTable m3, bool maskingOn = false)
    {
        if (_chkMaskingOn is not null) _chkMaskingOn.Checked = maskingOn;
        _mask1.BindFrom(m1);
        _mask2.BindFrom(m2);
        _mask3.BindFrom(m3);
    }

    public bool BindTo(MaskTable m1, MaskTable m2, MaskTable m3)
    {
        _mask1.BindTo(m1);
        _mask2.BindTo(m2);
        _mask3.BindTo(m3);
        return _chkMaskingOn?.Checked ?? false;
    }
}

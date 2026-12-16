using Ibc716Utility.Models;

namespace Ibc716Utility.Forms;

public interface IProfileScreen
{
    void LoadFromProfile(DeviceProfile profile);
    void SaveToProfile(DeviceProfile profile);
}

/// <summary>
/// Modern light-industrial Windows 11 color palette and reusable WinForms components.
/// </summary>
internal static class UiHelpers
{
    // Color Palette
    public static readonly Color SidebarBg       = Color.FromArgb(24, 34, 48);
    public static readonly Color SidebarHover    = Color.FromArgb(37, 52, 74);
    public static readonly Color SidebarActive   = Color.FromArgb(30, 98, 180);
    public static readonly Color SidebarSection  = Color.FromArgb(132, 158, 192);

    public static readonly Color CanvasBg        = Color.FromArgb(243, 246, 250);
    public static readonly Color CardBg          = Color.White;
    public static readonly Color CardBorder      = Color.FromArgb(218, 225, 235);
    public static readonly Color HeaderBg        = Color.White;
    public static readonly Color PrimaryAccent   = Color.FromArgb(24, 98, 184);
    public static readonly Color SuccessAccent   = Color.FromArgb(22, 128, 76);
    public static readonly Color DangerAccent    = Color.FromArgb(186, 45, 52);
    public static readonly Color TextPrimary     = Color.FromArgb(26, 35, 48);
    public static readonly Color TextMuted       = Color.FromArgb(100, 114, 132);

    // Typography
    public static readonly Font TitleFont    = new("Segoe UI", 14.5f, FontStyle.Bold);
    public static readonly Font SubtitleFont = new("Segoe UI", 9.25f, FontStyle.Regular);
    public static readonly Font GroupFont    = new("Segoe UI Semibold", 9.75f, FontStyle.Bold);
    public static readonly Font BodyFont     = new("Segoe UI", 9.25f, FontStyle.Regular);
    public static readonly Font MonoFont     = new("Consolas", 9.75f, FontStyle.Regular);

    public static Panel MakePageHeader(string title, string? subtitle = null)
    {
        var pnl = new Panel
        {
            AutoSize = true,
            MinimumSize = new Size(680, subtitle is null ? 36 : 54),
            Margin = new Padding(0, 0, 0, 12),
            BackColor = Color.Transparent
        };
        var lblTitle = new Label
        {
            Text = title,
            Font = TitleFont,
            ForeColor = TextPrimary,
            AutoSize = true,
            Location = new Point(0, 0)
        };
        pnl.Controls.Add(lblTitle);

        if (!string.IsNullOrWhiteSpace(subtitle))
        {
            var lblSub = new Label
            {
                Text = subtitle,
                Font = SubtitleFont,
                ForeColor = TextMuted,
                AutoSize = true,
                Location = new Point(2, 28)
            };
            pnl.Controls.Add(lblSub);
        }
        return pnl;
    }

    public static Label MakeTitle(string text) => new()
    {
        Text = text,
        Font = TitleFont,
        ForeColor = TextPrimary,
        AutoSize = true,
        Margin = new Padding(2, 0, 4, 12)
    };

    /// <summary>Creates a clean bordered white card panel with a header strip.</summary>
    public static Panel MakeCard(string title, int width = 0, int height = 0)
    {
        var outer = new BorderedCardPanel
        {
            BackColor = CardBg,
            Padding = new Padding(14, 38, 14, 12),
            Margin = new Padding(0, 0, 12, 12),
            CardTitle = title
        };
        if (width > 0) outer.Width = width;
        if (height > 0) outer.Height = height;
        return outer;
    }

    // Backwards-compatible alias so existing screen builders get upgraded cards automatically!
    public static Panel MakeGroup(string title, int width = 0, int height = 0)
        => MakeCard(title, width, height > 0 ? height + 14 : 0);

    public static Button MakePrimaryButton(string text, int width = 150, int height = 34) =>
        MakeStyledButton(text, PrimaryAccent, Color.White, width, height);

    public static Button MakeSuccessButton(string text, int width = 150, int height = 34) =>
        MakeStyledButton(text, SuccessAccent, Color.White, width, height);

    public static Button MakeSecondaryButton(string text, int width = 120, int height = 32)
    {
        var b = MakeStyledButton(text, Color.White, TextPrimary, width, height);
        b.FlatAppearance.BorderSize = 1;
        b.FlatAppearance.BorderColor = CardBorder;
        b.FlatAppearance.MouseOverBackColor = Color.FromArgb(240, 244, 250);
        return b;
    }

    private static Button MakeStyledButton(string text, Color bg, Color fg, int width, int height)
    {
        var btn = new Button
        {
            Text = text,
            Width = width,
            Height = height,
            BackColor = bg,
            ForeColor = fg,
            Font = new Font("Segoe UI Semibold", 9.25f, FontStyle.Bold),
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderSize = 0;
        return btn;
    }

    public static NumericUpDown MakeNum(int min, int max, int value = 0, int width = 72) => new()
    {
        Minimum = min,
        Maximum = max,
        Value = Math.Clamp(value, min, max),
        Width = width,
        Font = BodyFont,
        BorderStyle = BorderStyle.FixedSingle
    };

    public static TextBox MakeHexBox(int maxLen, string text = "", int width = 84) => new()
    {
        MaxLength = maxLen,
        Text = text,
        Width = width,
        Font = MonoFont,
        CharacterCasing = CharacterCasing.Upper,
        BorderStyle = BorderStyle.FixedSingle
    };

    public static CheckBox MakeCheck(string text) => new()
    {
        Text = text,
        AutoSize = true,
        Font = BodyFont,
        ForeColor = TextPrimary,
        Margin = new Padding(3, 4, 8, 4)
    };

    public static RadioButton MakeRadio(string text) => new()
    {
        Text = text,
        AutoSize = true,
        Font = BodyFont,
        ForeColor = TextPrimary,
        Margin = new Padding(3, 4, 8, 4)
    };

    public static Label MakeLabel(string text, bool bold = false) => new()
    {
        Text = text,
        AutoSize = true,
        Font = bold ? GroupFont : BodyFont,
        ForeColor = bold ? TextPrimary : Color.FromArgb(45, 55, 70),
        TextAlign = ContentAlignment.MiddleLeft
    };
}

/// <summary>Crisp white card container with a subtle 1px border and clean header divider.</summary>
internal sealed class BorderedCardPanel : Panel
{
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string CardTitle { get; set; } = "";

    public BorderedCardPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);

        // Subtle card header tint
        using (var hdrBrush = new SolidBrush(Color.FromArgb(248, 250, 253)))
            g.FillRectangle(hdrBrush, 1, 1, Width - 2, 31);

        // Header divider & outer border
        using (var pen = new Pen(UiHelpers.CardBorder, 1f))
        {
            g.DrawRectangle(pen, rect);
            g.DrawLine(pen, 1, 32, Width - 2, 32);
        }

        // Accent bar on left of header
        using (var accentBrush = new SolidBrush(UiHelpers.PrimaryAccent))
            g.FillRectangle(accentBrush, 1, 1, 3, 31);

        if (!string.IsNullOrEmpty(CardTitle))
        {
            TextRenderer.DrawText(g, CardTitle, UiHelpers.GroupFont,
                new Rectangle(12, 6, Width - 20, 22),
                UiHelpers.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }
}

using System.ComponentModel;
using System.Drawing.Drawing2D;
using Ibc716Utility.Models;

namespace Ibc716Utility.Forms;

public interface IProfileScreen
{
    void LoadFromProfile(DeviceProfile profile);
    void SaveToProfile(DeviceProfile profile);
}

/// <summary>
/// Modern sleek Windows 11 color palette and custom anti-aliased WinForms components
/// (rounded elevated cards, pill buttons, and connected workspace sidebar tabs).
/// </summary>
internal static class UiHelpers
{
    // Refined Palette
    public static readonly Color SidebarBg       = Color.FromArgb(20, 30, 44);
    public static readonly Color SidebarBgBottom = Color.FromArgb(26, 39, 57);
    public static readonly Color SidebarHover    = Color.FromArgb(34, 49, 70);
    public static readonly Color SidebarSection  = Color.FromArgb(120, 148, 184);
    public static readonly Color SidebarText     = Color.FromArgb(206, 218, 234);

    public static readonly Color CanvasBg        = Color.FromArgb(238, 242, 247); // Connected workspace light grey
    public static readonly Color CardBg          = Color.White;
    public static readonly Color CardHeaderBg    = Color.FromArgb(248, 250, 253);
    public static readonly Color CardBorder      = Color.FromArgb(214, 222, 234);
    public static readonly Color CardShadow      = Color.FromArgb(224, 230, 240);
    public static readonly Color HeaderBg        = Color.White;

    public static readonly Color PrimaryAccent   = Color.FromArgb(37, 99, 235);   // Modern royal blue
    public static readonly Color PrimaryHover    = Color.FromArgb(29, 78, 216);
    public static readonly Color SuccessAccent   = Color.FromArgb(16, 140, 82);   // Crisp emerald
    public static readonly Color SuccessHover    = Color.FromArgb(13, 118, 69);
    public static readonly Color DangerAccent    = Color.FromArgb(205, 48, 56);
    public static readonly Color TextPrimary     = Color.FromArgb(22, 32, 46);
    public static readonly Color TextMuted       = Color.FromArgb(98, 112, 132);

    // Typography
    public static readonly Font TitleFont    = new("Segoe UI", 15f, FontStyle.Bold);
    public static readonly Font SubtitleFont = new("Segoe UI", 9.25f, FontStyle.Regular);
    public static readonly Font GroupFont    = new("Segoe UI Semibold", 9.75f, FontStyle.Bold);
    public static readonly Font BodyFont     = new("Segoe UI", 9.25f, FontStyle.Regular);
    public static readonly Font MonoFont     = new("Consolas", 9.75f, FontStyle.Regular);

    public static GraphicsPath CreateRoundedRect(Rectangle bounds, int radius)
    {
        int d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static GraphicsPath CreateLeftRoundedRect(Rectangle bounds, int radius)
    {
        int d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddLine(bounds.X + radius, bounds.Y, bounds.Right, bounds.Y);
        path.AddLine(bounds.Right, bounds.Y, bounds.Right, bounds.Bottom);
        path.AddLine(bounds.Right, bounds.Bottom, bounds.X + radius, bounds.Bottom);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static Label MakeTitle(string text) => new()
    {
        Text = text,
        Font = TitleFont,
        ForeColor = TextPrimary,
        AutoSize = true,
        Margin = new Padding(2, 0, 4, 14)
    };

    /// <summary>Creates a sleek rounded white card with soft elevation and header strip.</summary>
    public static Panel MakeCard(string title, int width = 0, int height = 0)
    {
        var outer = new BorderedCardPanel
        {
            BackColor = Color.Transparent,
            Padding = new Padding(16, 40, 16, 14),
            Margin = new Padding(0, 0, 14, 14),
            CardTitle = title
        };
        if (width > 0) outer.Width = width;
        if (height > 0) outer.Height = height;
        return outer;
    }

    public static Panel MakeGroup(string title, int width = 0, int height = 0)
        => MakeCard(title, width, height > 0 ? height + 16 : 0);

    public static Button MakePrimaryButton(string text, int width = 150, int height = 34) =>
        new ModernButton
        {
            Text = text,
            Width = width,
            Height = height,
            FillColor = PrimaryAccent,
            HoverColor = PrimaryHover,
            TextColor = Color.White,
            BorderColor = Color.Transparent
        };

    public static Button MakeSuccessButton(string text, int width = 150, int height = 34) =>
        new ModernButton
        {
            Text = text,
            Width = width,
            Height = height,
            FillColor = SuccessAccent,
            HoverColor = SuccessHover,
            TextColor = Color.White,
            BorderColor = Color.Transparent
        };

    public static Button MakeSecondaryButton(string text, int width = 120, int height = 32) =>
        new ModernButton
        {
            Text = text,
            Width = width,
            Height = height,
            FillColor = Color.White,
            HoverColor = Color.FromArgb(242, 246, 252),
            TextColor = TextPrimary,
            BorderColor = CardBorder
        };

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
        ForeColor = bold ? TextPrimary : Color.FromArgb(48, 60, 76),
        TextAlign = ContentAlignment.MiddleLeft
    };
}

/// <summary>
/// Crisp square white card container with clean 1px border and tinted header strip.
/// </summary>
internal sealed class BorderedCardPanel : Panel
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string CardTitle { get; set; } = "";

    public BorderedCardPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint
                 | ControlStyles.UserPaint
                 | ControlStyles.OptimizedDoubleBuffer
                 | ControlStyles.ResizeRedraw, true);
        BackColor = UiHelpers.CardBg;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var cardRect = new Rectangle(0, 0, Width - 1, Height - 1);

        // White card body
        using (var bgBrush = new SolidBrush(UiHelpers.CardBg))
            g.FillRectangle(bgBrush, ClientRectangle);

        // Header tint strip
        using (var hdrBrush = new SolidBrush(UiHelpers.CardHeaderBg))
            g.FillRectangle(hdrBrush, 1, 1, Width - 2, 33);

        // Header divider
        using (var divPen = new Pen(Color.FromArgb(226, 232, 240), 1f))
            g.DrawLine(divPen, 1, 34, Width - 2, 34);

        // Left vertical accent bar on header
        using (var accentBrush = new SolidBrush(UiHelpers.PrimaryAccent))
            g.FillRectangle(accentBrush, 1, 1, 3, 33);

        // Crisp 1px outer border
        using (var bdrPen = new Pen(UiHelpers.CardBorder, 1f))
            g.DrawRectangle(bdrPen, cardRect);

        if (!string.IsNullOrEmpty(CardTitle))
        {
            TextRenderer.DrawText(g, CardTitle, UiHelpers.GroupFont,
                new Rectangle(14, 7, Width - 22, 22),
                UiHelpers.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }
}

/// <summary>Crisp square modern flat button with smooth hover state.</summary>
internal sealed class ModernButton : Button
{
    private bool _hovered;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color FillColor { get; set; } = UiHelpers.PrimaryAccent;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color HoverColor { get; set; } = UiHelpers.PrimaryHover;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color TextColor { get; set; } = Color.White;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color BorderColor { get; set; } = Color.Transparent;

    public ModernButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint
                 | ControlStyles.UserPaint
                 | ControlStyles.OptimizedDoubleBuffer
                 | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Font = new Font("Segoe UI Semibold", 9.25f, FontStyle.Bold);
        Cursor = Cursors.Hand;
        UseMnemonic = false;
    }

    protected override void OnMouseEnter(EventArgs e) { _hovered = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hovered = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);

        var fill = !Enabled
            ? Color.FromArgb(200, 208, 218)
            : (_hovered ? HoverColor : FillColor);

        using (var bg = new SolidBrush(fill))
            g.FillRectangle(bg, ClientRectangle);

        if (BorderColor != Color.Transparent)
        {
            using var pen = new Pen(BorderColor, 1f);
            g.DrawRectangle(pen, rect);
        }

        var fg = Enabled ? TextColor : Color.FromArgb(120, 130, 142);
        TextRenderer.DrawText(g, Text, Font, ClientRectangle, fg,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }
}

/// <summary>
/// Connected square sidebar navigation tab:
/// When active, merges seamlessly into the workspace on the right with the exact workspace
/// light-grey color and a crisp vertical blue indicator bar on the left edge.
/// </summary>
internal sealed class SidebarTabButton : Control
{
    private bool _hovered;
    private bool _isActive;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool IsActive
    {
        get => _isActive;
        set
        {
            if (_isActive == value) return;
            _isActive = value;
            Invalidate();
        }
    }

    public SidebarTabButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint
                 | ControlStyles.UserPaint
                 | ControlStyles.OptimizedDoubleBuffer
                 | ControlStyles.ResizeRedraw
                 | ControlStyles.SupportsTransparentBackColor, true);
        Cursor = Cursors.Hand;
        Height = 35;
        Margin = new Padding(10, 1, 0, 1); // Flush to right edge of sidebar!
        BackColor = Color.Transparent;
    }

    protected override void OnMouseEnter(EventArgs e) { _hovered = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hovered = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;

        if (_isActive)
        {
            // Flush-right square connected tab matching workspace CanvasBg
            using (var bg = new SolidBrush(UiHelpers.CanvasBg))
                g.FillRectangle(bg, 0, 0, Width, Height);

            // Crisp left vertical accent bar
            using (var barBrush = new SolidBrush(UiHelpers.PrimaryAccent))
                g.FillRectangle(barBrush, 0, 0, 4, Height);

            using var boldFont = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold);
            TextRenderer.DrawText(g, Text, boldFont,
                new Rectangle(16, 0, Width - 20, Height),
                UiHelpers.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
        else
        {
            if (_hovered)
            {
                using var hoverBg = new SolidBrush(UiHelpers.SidebarHover);
                g.FillRectangle(hoverBg, 0, 0, Width - 8, Height);
            }

            using var regFont = new Font("Segoe UI", 9.25f, FontStyle.Regular);
            TextRenderer.DrawText(g, Text, regFont,
                new Rectangle(16, 0, Width - 20, Height),
                _hovered ? Color.White : UiHelpers.SidebarText,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }
}

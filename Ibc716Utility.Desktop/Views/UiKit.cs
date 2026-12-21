using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Ibc716Utility.Models;

namespace Ibc716Utility.Desktop.Views;

public interface IProfileView
{
    void LoadFromProfile(DeviceProfile profile);
    void SaveToProfile(DeviceProfile profile);
}

internal static class UiKit
{
    public static readonly IBrush SidebarBg       = new SolidColorBrush(Color.FromRgb(20, 30, 44));
    public static readonly IBrush SidebarHover    = new SolidColorBrush(Color.FromRgb(34, 49, 70));
    public static readonly IBrush SidebarSection  = new SolidColorBrush(Color.FromRgb(120, 148, 184));
    public static readonly IBrush SidebarText     = new SolidColorBrush(Color.FromRgb(206, 218, 234));

    public static readonly IBrush CanvasBg        = new SolidColorBrush(Color.FromRgb(238, 242, 247));
    public static readonly IBrush CardBg          = Brushes.White;
    public static readonly IBrush CardHeaderBg    = new SolidColorBrush(Color.FromRgb(248, 250, 253));
    public static readonly IBrush CardBorder      = new SolidColorBrush(Color.FromRgb(214, 222, 234));
    public static readonly IBrush DividerBrush    = new SolidColorBrush(Color.FromRgb(226, 232, 240));

    public static readonly IBrush PrimaryAccent   = new SolidColorBrush(Color.FromRgb(37, 99, 235));
    public static readonly IBrush SuccessAccent   = new SolidColorBrush(Color.FromRgb(16, 140, 82));
    public static readonly IBrush DangerAccent    = new SolidColorBrush(Color.FromRgb(205, 48, 56));
    public static readonly IBrush TextPrimary     = new SolidColorBrush(Color.FromRgb(22, 32, 46));
    public static readonly IBrush TextMuted       = new SolidColorBrush(Color.FromRgb(98, 112, 132));

    public static readonly FontFamily MonoFamily  = new("Consolas, Menlo, DejaVu Sans Mono, monospace");

    public static TextBlock MakeTitle(string text) => new()
    {
        Text = text,
        FontSize = 20,
        FontWeight = FontWeight.Bold,
        Foreground = TextPrimary,
        Margin = new Thickness(0, 0, 0, 14)
    };

    public static TextBlock MakeLabel(string text, bool bold = false) => new()
    {
        Text = text,
        FontSize = 13,
        FontWeight = bold ? FontWeight.SemiBold : FontWeight.Normal,
        Foreground = bold ? TextPrimary : new SolidColorBrush(Color.FromRgb(48, 60, 76)),
        VerticalAlignment = VerticalAlignment.Center
    };

    /// <summary>Creates a crisp square white card that auto-sizes cleanly to its content at any DPI.</summary>
    public static Border MakeCard(string title, Control body, double minWidth = 0)
    {
        var header = new Border
        {
            Background = CardHeaderBg,
            BorderBrush = DividerBrush,
            BorderThickness = new Thickness(0, 0, 0, 1),
            Child = new DockPanel
            {
                Children =
                {
                    new Border { Width = 3, Background = PrimaryAccent },
                    new TextBlock
                    {
                        Text = title,
                        FontSize = 13.5,
                        FontWeight = FontWeight.SemiBold,
                        Foreground = TextPrimary,
                        Padding = new Thickness(12, 8, 12, 8),
                        VerticalAlignment = VerticalAlignment.Center
                    }
                }
            }
        };

        var stack = new StackPanel();
        stack.Children.Add(header);
        stack.Children.Add(new Border
        {
            Padding = new Thickness(14, 12, 14, 14),
            Child = body
        });

        var card = new Border
        {
            Background = CardBg,
            BorderBrush = CardBorder,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(0),
            Margin = new Thickness(0, 0, 12, 12),
            Child = stack
        };
        if (minWidth > 0) card.MinWidth = minWidth;
        return card;
    }

    public static Button MakePrimaryButton(string text, double minWidth = 110) => new()
    {
        Content = text,
        MinWidth = minWidth,
        Height = 32,
        Background = PrimaryAccent,
        Foreground = Brushes.White,
        FontWeight = FontWeight.SemiBold,
        CornerRadius = new CornerRadius(0),
        HorizontalContentAlignment = HorizontalAlignment.Center,
        VerticalContentAlignment = VerticalAlignment.Center,
        Padding = new Thickness(12, 0)
    };

    public static Button MakeSuccessButton(string text, double minWidth = 135) => new()
    {
        Content = text,
        MinWidth = minWidth,
        Height = 32,
        Background = SuccessAccent,
        Foreground = Brushes.White,
        FontWeight = FontWeight.SemiBold,
        CornerRadius = new CornerRadius(0),
        HorizontalContentAlignment = HorizontalAlignment.Center,
        VerticalContentAlignment = VerticalAlignment.Center,
        Padding = new Thickness(14, 0)
    };

    public static Button MakeSecondaryButton(string text, double minWidth = 80) => new()
    {
        Content = text,
        MinWidth = minWidth,
        Height = 32,
        Background = Brushes.White,
        Foreground = TextPrimary,
        BorderBrush = CardBorder,
        BorderThickness = new Thickness(1),
        FontWeight = FontWeight.SemiBold,
        CornerRadius = new CornerRadius(0),
        HorizontalContentAlignment = HorizontalAlignment.Center,
        VerticalContentAlignment = VerticalAlignment.Center,
        Padding = new Thickness(12, 0)
    };

    public static NumericUpDown MakeNum(int min, int max, int value = 0, double width = 112) => new()
    {
        Minimum = min,
        Maximum = max,
        Value = Math.Clamp(value, min, max),
        Increment = 1,
        FormatString = "0",
        Width = Math.Max(width, 112),
        HorizontalAlignment = HorizontalAlignment.Left,
        Padding = new Thickness(6, 4, 4, 4),
        CornerRadius = new CornerRadius(0)
    };

    public static TextBox MakeHexBox(int maxLen, string text = "", double width = 84) => new()
    {
        MaxLength = maxLen,
        Text = text,
        Width = Math.Max(width, maxLen * 10 + 40),
        HorizontalAlignment = HorizontalAlignment.Left,
        Padding = new Thickness(8, 5, 8, 5),
        FontFamily = MonoFamily,
        CornerRadius = new CornerRadius(0)
    };

    public static CheckBox MakeCheck(string text) => new()
    {
        Content = text,
        FontSize = 13,
        Margin = new Thickness(0, 2, 8, 2)
    };

    public static RadioButton MakeRadio(string text, string groupName) => new()
    {
        Content = text,
        GroupName = groupName,
        FontSize = 13,
        Margin = new Thickness(0, 2, 12, 2)
    };

    public static ScrollViewer WrapScrollPage(Control content) => new()
    {
        Content = new Border
        {
            Padding = new Thickness(18, 16, 18, 18),
            Child = content
        }
    };
}

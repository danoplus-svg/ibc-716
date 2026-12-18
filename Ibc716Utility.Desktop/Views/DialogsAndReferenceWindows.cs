using System.Numerics;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Ibc716Utility.Comms;
using Ibc716Utility.Models;

namespace Ibc716Utility.Desktop.Views;

/// <summary>Load or Delete Profile dialog (`profilepop`).</summary>
public sealed class ProfilePickerWindow : Window
{
    private readonly ListBox _list;
    public string? SelectedProfile { get; private set; }

    public ProfilePickerWindow(IEnumerable<string> profiles, bool isDelete = false)
    {
        Title = isDelete ? "Delete Profile" : "Load Profile";
        Width = 360;
        Height = 400;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = UiKit.CanvasBg;

        var lbl = UiKit.MakeLabel(isDelete
            ? "Select a profile to delete (default cannot be deleted):"
            : "Double-click or select a profile to load:");
        lbl.Margin = new Thickness(0, 0, 0, 8);

        _list = new ListBox { ItemsSource = profiles.ToList(), Background = Brushes.White, BorderBrush = UiKit.CardBorder, BorderThickness = new Thickness(1) };
        if (_list.ItemCount > 0) _list.SelectedIndex = 0;
        _list.DoubleTapped += (_, _) =>
        {
            if (_list.SelectedItem is string s) { SelectedProfile = s; Close(s); }
        };

        var btnOk = UiKit.MakePrimaryButton(isDelete ? "Delete" : "Load", 90);
        if (isDelete) btnOk.Background = UiKit.DangerAccent;
        btnOk.Click += (_, _) => { SelectedProfile = _list.SelectedItem as string; Close(SelectedProfile); };

        var btnCancel = UiKit.MakeSecondaryButton("Cancel", 80);
        btnCancel.Click += (_, _) => Close(null);

        var btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8, Margin = new Thickness(0, 10, 0, 0) };
        btns.Children.Add(btnCancel); btns.Children.Add(btnOk);

        var dock = new DockPanel { Margin = new Thickness(14) };
        DockPanel.SetDock(lbl, Dock.Top);
        DockPanel.SetDock(btns, Dock.Bottom);
        dock.Children.Add(lbl); dock.Children.Add(btns); dock.Children.Add(_list);
        Content = dock;
    }
}

/// <summary>Save Profile As dialog (`saveprofile`).</summary>
public sealed class SaveProfileWindow : Window
{
    private readonly ListBox _list;
    private readonly TextBox _txtName;

    public SaveProfileWindow(IEnumerable<string> existing, string currentName)
    {
        Title = "Save Profile";
        Width = 400;
        Height = 420;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = UiKit.CanvasBg;

        var lbl = UiKit.MakeLabel("Select an existing profile to overwrite, or enter a new name:");
        lbl.Margin = new Thickness(0, 0, 0, 8);

        _txtName = new TextBox { Text = currentName, CornerRadius = new CornerRadius(0) };

        _list = new ListBox { ItemsSource = existing.ToList(), Background = Brushes.White, BorderBrush = UiKit.CardBorder, BorderThickness = new Thickness(1) };
        _list.SelectionChanged += (_, _) => { if (_list.SelectedItem is string s) _txtName.Text = s; };
        _list.DoubleTapped += (_, _) =>
        {
            if (_list.SelectedItem is string s) { _txtName.Text = s; Close(s); }
        };

        var btnSave = UiKit.MakePrimaryButton("Save Profile", 110);
        btnSave.Click += (_, _) =>
        {
            var n = (_txtName.Text ?? "").Trim();
            if (!string.IsNullOrWhiteSpace(n)) Close(n);
        };
        var btnCancel = UiKit.MakeSecondaryButton("Cancel", 80);
        btnCancel.Click += (_, _) => Close(null);

        var btns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
        btns.Children.Add(btnCancel); btns.Children.Add(btnSave);

        var bottom = new StackPanel { Spacing = 8, Margin = new Thickness(0, 10, 0, 0) };
        bottom.Children.Add(UiKit.MakeLabel("Profile Name:", true));
        bottom.Children.Add(_txtName);
        bottom.Children.Add(btns);

        var dock = new DockPanel { Margin = new Thickness(14) };
        DockPanel.SetDock(lbl, Dock.Top);
        DockPanel.SetDock(bottom, Dock.Bottom);
        dock.Children.Add(lbl); dock.Children.Add(bottom); dock.Children.Add(_list);
        Content = dock;
    }
}

/// <summary>Live Program 716 progress log window (`pgmform`).</summary>
public sealed class ProgramProgressWindow : Window
{
    private readonly TextBox _txtLog;
    private readonly Button _btnClose;
    private readonly CancellationTokenSource _cts = new();

    public ProgramProgressWindow()
    {
        Title = "Programming 716/718 Converter";
        Width = 560;
        Height = 400;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = UiKit.CanvasBg;

        _txtLog = new TextBox
        {
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            FontFamily = UiKit.MonoFamily,
            Background = Brushes.White,
            BorderBrush = UiKit.CardBorder,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(0)
        };

        _btnClose = UiKit.MakeSecondaryButton("Cancel", 95);
        _btnClose.HorizontalAlignment = HorizontalAlignment.Right;
        _btnClose.Margin = new Thickness(0, 10, 0, 0);
        _btnClose.Click += (_, _) =>
        {
            if (_btnClose.Content?.ToString() == "Cancel") _cts.Cancel();
            else Close();
        };

        var dock = new DockPanel { Margin = new Thickness(14) };
        DockPanel.SetDock(_btnClose, Dock.Bottom);
        dock.Children.Add(_btnClose);
        dock.Children.Add(_txtLog);
        Content = dock;
    }

    public async Task RunAsync(CommSettings settings, DeviceProfile profile)
    {
        void Append(string line) => Dispatcher.UIThread.Post(() =>
        {
            _txtLog.Text = (_txtLog.Text ?? "") + $"[{DateTime.Now:HH:mm:ss}] {line}{Environment.NewLine}";
            _txtLog.CaretIndex = _txtLog.Text.Length;
        });

        var log = new Progress<string>(Append);
        try
        {
            using var transport = new DeviceTransport();
            if (!transport.Open(settings, out var openMsg))
            {
                Append(openMsg);
                return;
            }
            Append(openMsg);

            var (ok, summary) = await new Ibc716Protocol(transport).ProgramConverterAsync(profile, log, _cts.Token);
            Append(ok ? $"SUCCESS: {summary}" : $"FAILED: {summary}");
        }
        catch (OperationCanceledException)
        {
            Append("Programming Stopped by user.");
        }
        catch (Exception ex)
        {
            Append($"Error downloading: {ex.Message}");
        }
        finally
        {
            Dispatcher.UIThread.Post(() => _btnClose.Content = "Close");
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _cts.Cancel();
        _cts.Dispose();
        base.OnClosed(e);
    }
}

/// <summary>716/718 &amp; 716R/718R Wiring Color Codes (`wiring`).</summary>
public sealed class WiringCodesWindow : Window
{
    private sealed record Wire(string Name, Color Swatch, string Signal);

    private static readonly Wire[] Std716 =
    [
        new("Red",    Colors.Red,         "+VDC"),
        new("Black",  Colors.Black,       "GND"),
        new("Brown",  Colors.SaddleBrown, "LED / F2F OUT"),
        new("Orange", Colors.DarkOrange,  "Media OUT"),
        new("White",  Colors.White,       "Data 1 IN / Mag Data IN"),
        new("Green",  Colors.ForestGreen, "Data 0 IN / Mag Clock IN"),
        new("Blue",   Colors.RoyalBlue,   "Data 1 OUT / Mag Data OUT"),
        new("Yellow", Colors.Gold,        "Data 0 OUT / Mag Clock OUT")
    ];

    private static readonly Wire[] Relay716R =
    [
        new("Red",    Colors.Red,         "+VDC"),
        new("Black",  Colors.Black,       "GND"),
        new("Brown",  Colors.SaddleBrown, "LED OUT"),
        new("White",  Colors.White,       "Data 1 IN / Mag Data IN"),
        new("Green",  Colors.ForestGreen, "Data 0 IN / Mag Clock IN"),
        new("Yellow", Colors.Gold,        "Relay Common"),
        new("Blue",   Colors.RoyalBlue,   "Relay Normally Open"),
        new("Orange", Colors.DarkOrange,  "Relay Normally Closed")
    ];

    public WiringCodesWindow()
    {
        Title = "Wiring Color Codes";
        Width = 760;
        Height = 400;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = UiKit.CanvasBg;

        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), Margin = new Thickness(14) };
        var c1 = BuildCard("716 / 718 WIRING COLOR CODES", Std716);
        var c2 = BuildCard("716R / 718R WIRING COLOR CODES", Relay716R);
        Grid.SetColumn(c1, 0);
        Grid.SetColumn(c2, 1);
        g.Children.Add(c1); g.Children.Add(c2);
        Content = g;
    }

    private static Border BuildCard(string title, Wire[] wires)
    {
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("36,72,*") };
        for (int i = 0; i < wires.Length; i++)
        {
            g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            var w = wires[i];
            var sw = new Border
            {
                Width = 26, Height = 14,
                Background = new SolidColorBrush(w.Swatch),
                BorderBrush = Brushes.Gray, BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 4, 8, 4)
            };
            var l1 = UiKit.MakeLabel(w.Name, true); l1.Margin = new Thickness(0, 4, 8, 4);
            var l2 = UiKit.MakeLabel(w.Signal); l2.Margin = new Thickness(0, 4, 0, 4);
            Grid.SetColumn(sw, 0); Grid.SetRow(sw, i);
            Grid.SetColumn(l1, 1); Grid.SetRow(l1, i);
            Grid.SetColumn(l2, 2); Grid.SetRow(l2, i);
            g.Children.Add(sw); g.Children.Add(l1); g.Children.Add(l2);
        }
        return UiKit.MakeCard(title, g);
    }
}

/// <summary>1–64 Bit Size Reference Table (`bitsize`).</summary>
public sealed class BitSizeTableWindow : Window
{
    public BitSizeTableWindow()
    {
        Title = "Bit Size Table (1–64 Bits)";
        Width = 580;
        Height = 560;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = UiKit.CanvasBg;

        var sb = new StringBuilder();
        sb.AppendLine($"{"Bits",4}   {"Max Unsigned (Dec)",26}   {"Max Value (Hex)"}");
        sb.AppendLine(new string('-', 62));
        for (int b = 1; b <= 64; b++)
        {
            var max = (BigInteger.One << b) - 1;
            sb.AppendLine($"{b,4}   {max,26:N0}   0x{max:X}");
        }

        Content = new TextBox
        {
            Text = sb.ToString(),
            IsReadOnly = true,
            FontFamily = UiKit.MonoFamily,
            FontSize = 13,
            Margin = new Thickness(12),
            Background = Brushes.White,
            BorderBrush = UiKit.CardBorder,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(0)
        };
    }
}

/// <summary>Converter Revisions (`Revisions`) and About (`about`) dialogs.</summary>
public sealed class InfoWindow : Window
{
    public InfoWindow(string title, string body, double width = 540, double height = 380)
    {
        Title = title;
        Width = width;
        Height = height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = UiKit.CanvasBg;

        var tb = new TextBox
        {
            Text = body,
            IsReadOnly = true,
            TextWrapping = TextWrapping.Wrap,
            Background = Brushes.White,
            BorderBrush = UiKit.CardBorder,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(12),
            CornerRadius = new CornerRadius(0)
        };

        var btnOk = UiKit.MakePrimaryButton("OK", 85);
        btnOk.HorizontalAlignment = HorizontalAlignment.Right;
        btnOk.Margin = new Thickness(0, 10, 0, 0);
        btnOk.Click += (_, _) => Close();

        var dock = new DockPanel { Margin = new Thickness(14) };
        DockPanel.SetDock(btnOk, Dock.Bottom);
        dock.Children.Add(btnOk);
        dock.Children.Add(tb);
        Content = dock;
    }
}

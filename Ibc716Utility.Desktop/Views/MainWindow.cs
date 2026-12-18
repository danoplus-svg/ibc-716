using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Ibc716Utility.Comms;
using Ibc716Utility.Data;
using Ibc716Utility.Models;

namespace Ibc716Utility.Desktop.Views;

/// <summary>
/// Cross-platform Avalonia MainWindow (Windows, macOS, Linux) with a dark slate sidebar
/// whose selected tab connects flush into the light-grey workspace.
/// </summary>
public sealed class MainWindow : Window
{
    private sealed class NavTab
    {
        public Border Container { get; }
        private readonly Border _accentBar;
        private readonly TextBlock _label;
        private bool _active;

        public event EventHandler? Clicked;

        public NavTab(string text)
        {
            _accentBar = new Border { Width = 4, Background = Brushes.Transparent };
            _label = new TextBlock
            {
                Text = text,
                FontSize = 13,
                Foreground = UiKit.SidebarText,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 0, 8, 0)
            };

            var dock = new DockPanel();
            DockPanel.SetDock(_accentBar, Dock.Left);
            dock.Children.Add(_accentBar);
            dock.Children.Add(_label);

            Container = new Border
            {
                Height = 35,
                Margin = new Thickness(10, 1, 0, 1), // Flush right -> connects directly to workspace!
                Background = Brushes.Transparent,
                Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
                Child = dock
            };

            Container.PointerEntered += (_, _) =>
            {
                if (!_active) { Container.Background = UiKit.SidebarHover; _label.Foreground = Brushes.White; }
            };
            Container.PointerExited += (_, _) =>
            {
                if (!_active) { Container.Background = Brushes.Transparent; _label.Foreground = UiKit.SidebarText; }
            };
            Container.PointerPressed += (_, _) => Clicked?.Invoke(this, EventArgs.Empty);
        }

        public void SetActive(bool active)
        {
            _active = active;
            Container.Background = active ? UiKit.CanvasBg : Brushes.Transparent;
            _accentBar.Background = active ? UiKit.PrimaryAccent : Brushes.Transparent;
            _label.Foreground = active ? UiKit.TextPrimary : UiKit.SidebarText;
            _label.FontWeight = active ? FontWeight.SemiBold : FontWeight.Normal;
        }
    }

    private readonly ProfileRepository _repo;
    private readonly DeviceTransport _termTransport = new();
    private CommSettings _commSettings;
    private DeviceProfile _currentProfile;

    private readonly Border _contentHost;
    private readonly ComboBox _cmbProfiles;
    private readonly Button _btnConnBadge;
    private readonly TextBlock _lblStatusLeft, _lblStatusRight;
    private readonly Dictionary<string, Control> _screens = new();
    private readonly Dictionary<string, NavTab> _tabs = new();
    private string _activeKey = "";
    private bool _suppressProfileCombo;

    public MainWindow(ProfileRepository repo)
    {
        _repo = repo;
        _commSettings = _repo.LoadSettings();
        _currentProfile = _repo.LoadProfile("default");

        Width = 1180;
        Height = 820;
        MinWidth = 960;
        MinHeight = 660;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = UiKit.CanvasBg;

        // Top Menu Bar
        var menu = new Menu { Background = new SolidColorBrush(Color.FromRgb(248, 250, 253)) };
        var mProf = new MenuItem { Header = "Profiles" };
        mProf.Items.Add(MakeMenu("Load Profile...", async () => await OnLoadProfileAsync()));
        mProf.Items.Add(MakeMenu("Save Profile", OnQuickSave));
        mProf.Items.Add(MakeMenu("Save Profile As...", async () => await OnSaveProfileAsAsync()));
        mProf.Items.Add(new Separator());
        mProf.Items.Add(MakeMenu("Delete Profile...", async () => await OnDeleteProfileAsync()));

        var mRef = new MenuItem { Header = "Reference" };
        mRef.Items.Add(MakeMenu("Wiring Color Codes (716/718 & 716R/718R)", () => new WiringCodesWindow().ShowDialog(this)));
        mRef.Items.Add(MakeMenu("Bit Size Table (1–64 Bits)", () => new BitSizeTableWindow().ShowDialog(this)));

        var mHelp = new MenuItem { Header = "Help" };
        mHelp.Items.Add(MakeMenu("Converter Revisions (v1.94–v2.1)", () => new InfoWindow(
            "716/718 Converter Revisions",
            """
            Version 2.1 (Cross-Platform .NET 10 + Avalonia)
            • Terminal bit highlighting with live bit/char counter and Copy Selected (Ctrl+C).
            • Save JPG screenshot button above the terminal.
            • New Line button in front of Send to move received data to a new row.
            • Control character display mode selector: Hex (0D), Decimal (13), or ASCII (CR).
            • Tighter terminal character spacing.

            Version 2.0 (Cross-Platform .NET 10 + Avalonia)
            • Cross-platform native desktop app for Windows, macOS, and Linux.
            • Embedded SQLite database replacing Access MDB / DAO 3.6.
            • Skia-rendered diagonal 2-character hex display in Terminal Mode.
            • 26 built-in Highpower / HID / Farpointe / AWID / Indala / Guardall card format presets.

            Version 1.99
            • Added support for serial to Wiegand bit simulation.

            Version 1.96
            • Added restart command (U) and 716 cloning support.

            Version 1.95
            • Added support for 250 bits of input and output.
            • Added support for Wieaba and Alpha Wie inputs.

            Version 1.94
            • Added zero suppression on serial outputs and 3rd Wiegand input format.
            """, 560, 440).ShowDialog(this)));
        mHelp.Items.Add(MakeMenu("About IBC 716/718 Utility", () => new InfoWindow(
            "About IBC 716/718 Converter Utility 2.1",
            $"""
            IBC 716/718 Converter Utility 2.1
            Cross-Platform .NET 10 + Avalonia Edition

            Original VB6 Utility: Updated 09/15/09
            Copyright 2006, International Bar Code (IBC, Inc.)

            SQLite Database:
            {_repo.DatabasePath}
            """, 520, 330).ShowDialog(this)));

        menu.Items.Add(mProf); menu.Items.Add(mRef); menu.Items.Add(mHelp);

        // Dark Slate Sidebar
        var sidebarBg = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops =
            [
                new GradientStop(Color.FromRgb(20, 30, 44), 0),
                new GradientStop(Color.FromRgb(26, 39, 57), 1)
            ]
        };

        var brandRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        brandRow.Children.Add(new TextBlock { Text = "IBC 716 / 718", FontSize = 18, FontWeight = FontWeight.Bold, Foreground = Brushes.White });
        brandRow.Children.Add(new Border
        {
            Background = UiKit.PrimaryAccent,
            Padding = new Thickness(7, 2),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock { Text = "2.1", FontSize = 11, FontWeight = FontWeight.Bold, Foreground = Brushes.White }
        });

        var brandPanel = new Border
        {
            Padding = new Thickness(16, 14, 14, 12),
            BorderBrush = new SolidColorBrush(Color.FromRgb(38, 54, 76)),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Child = new StackPanel
            {
                Spacing = 3,
                Children =
                {
                    brandRow,
                    new TextBlock { Text = "Converter Utility 2.1", FontSize = 11.5, Foreground = UiKit.SidebarSection }
                }
            }
        };

        var navStack = new StackPanel { Margin = new Thickness(0, 6, 0, 12) };
        AddSection(navStack, "GENERAL");
        AddTab(navStack, "comm", "Communications Setup");
        AddTab(navStack, "terminal", "Terminal Mode (Hex)");
        AddTab(navStack, "preprocess", "Preprocessors");
        AddTab(navStack, "utilities", "716 Utilities");
        AddTab(navStack, "flashdl", "Flash Download");

        AddSection(navStack, "716 SERIAL I/O");
        AddTab(navStack, "serial", "General Settings");
        AddTab(navStack, "sermask", "Input Masking");
        AddTab(navStack, "sertowie", "Serial to Wiegand");
        AddTab(navStack, "sertomag", "Serial to Mag");

        AddSection(navStack, "716 WIE / MAG INPUT");
        AddTab(navStack, "wiesetup", "General Settings");
        AddTab(navStack, "wiemaginput", "Input Options");
        AddTab(navStack, "wiemasking", "Input Masking");
        AddTab(navStack, "wietowie", "Wiegand Output");
        AddTab(navStack, "wiemagout", "Mag Output");

        var sidebarDock = new DockPanel();
        DockPanel.SetDock(brandPanel, Dock.Top);
        sidebarDock.Children.Add(brandPanel);
        sidebarDock.Children.Add(new ScrollViewer { Content = navStack });

        var sidebar = new Border
        {
            Width = 232,
            Background = sidebarBg,
            Child = sidebarDock
        };

        // Top Action Bar (right of sidebar)
        _cmbProfiles = new ComboBox { Width = 190, CornerRadius = new CornerRadius(0) };
        _cmbProfiles.SelectionChanged += (_, _) =>
        {
            if (_suppressProfileCombo || _cmbProfiles.SelectedItem is not string name) return;
            _currentProfile = _repo.LoadProfile(name);
            LoadProfileIntoScreens(_currentProfile);
            UpdateTitleAndStatus();
        };

        var btnSave = UiKit.MakeSecondaryButton("Save", 72); btnSave.Click += (_, _) => OnQuickSave();
        var btnSaveAs = UiKit.MakeSecondaryButton("Save As...", 88); btnSaveAs.Click += async (_, _) => await OnSaveProfileAsAsync();
        var btnWiring = UiKit.MakeSecondaryButton("Wiring", 74); btnWiring.Click += (_, _) => new WiringCodesWindow().ShowDialog(this);

        var leftTop = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        leftTop.Children.Add(UiKit.MakeLabel("Profile:", true));
        leftTop.Children.Add(_cmbProfiles);
        leftTop.Children.Add(btnSave);
        leftTop.Children.Add(btnSaveAs);
        leftTop.Children.Add(btnWiring);

        _btnConnBadge = UiKit.MakeSecondaryButton("●  COM1 · 115200 · 8N1", 205);
        _btnConnBadge.Foreground = UiKit.PrimaryAccent;
        _btnConnBadge.Background = new SolidColorBrush(Color.FromRgb(242, 247, 255));
        _btnConnBadge.BorderBrush = new SolidColorBrush(Color.FromRgb(196, 214, 246));
        _btnConnBadge.Click += (_, _) => NavigateTo("comm");

        var btnProgram = UiKit.MakeSuccessButton("▶  Program 716", 148);
        btnProgram.Click += async (_, _) => await OnProgram716Async();

        var rightTop = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        rightTop.Children.Add(_btnConnBadge);
        rightTop.Children.Add(btnProgram);

        var topBarDock = new DockPanel();
        DockPanel.SetDock(rightTop, Dock.Right);
        topBarDock.Children.Add(rightTop);
        topBarDock.Children.Add(leftTop);

        var topBar = new Border
        {
            Background = Brushes.White,
            BorderBrush = UiKit.CardBorder,
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(16, 10),
            Child = topBarDock
        };

        // Workspace host
        _contentHost = new Border { Background = UiKit.CanvasBg };

        var rightDock = new DockPanel();
        DockPanel.SetDock(topBar, Dock.Top);
        rightDock.Children.Add(topBar);
        rightDock.Children.Add(_contentHost);

        // Status Bar
        _lblStatusLeft = UiKit.MakeLabel(""); _lblStatusLeft.Foreground = UiKit.TextMuted; _lblStatusLeft.FontSize = 12;
        _lblStatusRight = UiKit.MakeLabel(""); _lblStatusRight.Foreground = UiKit.TextMuted; _lblStatusRight.FontSize = 12;
        var statusDock = new DockPanel();
        DockPanel.SetDock(_lblStatusRight, Dock.Right);
        statusDock.Children.Add(_lblStatusRight);
        statusDock.Children.Add(_lblStatusLeft);
        var statusBar = new Border
        {
            Background = Brushes.White,
            BorderBrush = UiKit.CardBorder,
            BorderThickness = new Thickness(0, 1, 0, 0),
            Padding = new Thickness(12, 4),
            Child = statusDock
        };

        var mainDock = new DockPanel();
        DockPanel.SetDock(menu, Dock.Top);
        DockPanel.SetDock(statusBar, Dock.Bottom);
        DockPanel.SetDock(sidebar, Dock.Left);
        mainDock.Children.Add(menu);
        mainDock.Children.Add(statusBar);
        mainDock.Children.Add(sidebar);
        mainDock.Children.Add(rightDock);
        Content = mainDock;

        InitScreens();
        RefreshProfileCombo();
        LoadProfileIntoScreens(_currentProfile);
        UpdateTitleAndStatus();
        NavigateTo("comm");
    }

    private static MenuItem MakeMenu(string header, Action action)
    {
        var item = new MenuItem { Header = header };
        item.Click += (_, _) => action();
        return item;
    }

    private static void AddSection(StackPanel stack, string title)
    {
        stack.Children.Add(new TextBlock
        {
            Text = title,
            FontSize = 11,
            FontWeight = FontWeight.Bold,
            Foreground = UiKit.SidebarSection,
            Margin = new Thickness(18, 14, 8, 4)
        });
    }

    private void AddTab(StackPanel stack, string key, string label)
    {
        var tab = new NavTab(label);
        tab.Clicked += (_, _) => NavigateTo(key);
        _tabs[key] = tab;
        stack.Children.Add(tab.Container);
    }

    private void InitScreens()
    {
        var comm = new CommSetupView();
        comm.LoadSettings(_commSettings);
        comm.SettingsChanged += (_, _) =>
        {
            comm.SaveSettings(_commSettings);
            _repo.SaveSettings(_commSettings);
            UpdateTitleAndStatus();
        };

        _screens["comm"] = comm;
        _screens["terminal"] = new TerminalModeView(_termTransport, GetLiveCommSettings);
        _screens["preprocess"] = new PreprocessView();
        _screens["utilities"] = new UtilitiesView(GetLiveCommSettings);
        _screens["flashdl"] = new FlashDownloadView(GetLiveCommSettings);
        _screens["serial"] = new SerialGeneralView();
        _screens["sermask"] = new SerialMaskView();
        _screens["sertowie"] = new SerialToWiegandView();
        _screens["sertomag"] = new SerialToMagView();
        _screens["wiesetup"] = new WieSetupView();
        _screens["wiemaginput"] = new WieMagInputView();
        _screens["wiemasking"] = new WieMaskingView();
        _screens["wietowie"] = new WieToWieView();
        _screens["wiemagout"] = new WieMagOutView();
    }

    private CommSettings GetLiveCommSettings()
    {
        if (_screens["comm"] is CommSetupView cs) cs.SaveSettings(_commSettings);
        return _commSettings;
    }

    private void NavigateTo(string key)
    {
        if (_activeKey == "terminal" && key != "terminal" && _screens["terminal"] is TerminalModeView oldTerm)
            oldTerm.DeactivateTerminal();

        _activeKey = key;
        _contentHost.Child = _screens[key];
        foreach (var (k, tab) in _tabs) tab.SetActive(k == key);

        if (key == "terminal" && _screens[key] is TerminalModeView term)
            term.ActivateTerminal();
    }

    private void RefreshProfileCombo()
    {
        _suppressProfileCombo = true;
        try
        {
            var names = _repo.ListProfileNames();
            _cmbProfiles.ItemsSource = names;
            int idx = names.FindIndex(n => string.Equals(n, _currentProfile.ProfileName, StringComparison.OrdinalIgnoreCase));
            _cmbProfiles.SelectedIndex = idx >= 0 ? idx : 0;
        }
        finally { _suppressProfileCombo = false; }
    }

    private void LoadProfileIntoScreens(DeviceProfile p)
    {
        foreach (var c in _screens.Values)
            if (c is IProfileView v) v.LoadFromProfile(p);
    }

    private void CollectProfileFromScreens(DeviceProfile p)
    {
        foreach (var c in _screens.Values)
            if (c is IProfileView v) v.SaveToProfile(p);
    }

    private void UpdateTitleAndStatus()
    {
        Title = $"IBC 716/718 Converter Utility 2.1  —  Profile: {_currentProfile.ProfileName}";
        _lblStatusLeft.Text = $"Profile: {_currentProfile.ProfileName}  |  SQLite: {_repo.DatabasePath}";
        string conn = _commSettings.IsSerial
            ? $"{(_commSettings.ComPortName is { Length: > 0 } p ? p : "No Port")} · {_commSettings.BaudRate} · {_commSettings.ParityDescription}"
            : $"TCP · {_commSettings.IpAddress}:{_commSettings.RemotePort}";
        _btnConnBadge.Content = $"●  {conn}";
        _lblStatusRight.Text = conn;
    }

    private async Task OnLoadProfileAsync()
    {
        var dlg = new ProfilePickerWindow(_repo.ListProfileNames());
        var selected = await dlg.ShowDialog<string?>(this);
        if (!string.IsNullOrWhiteSpace(selected))
        {
            _currentProfile = _repo.LoadProfile(selected);
            LoadProfileIntoScreens(_currentProfile);
            RefreshProfileCombo();
            UpdateTitleAndStatus();
        }
    }

    private void OnQuickSave()
    {
        CollectProfileFromScreens(_currentProfile);
        _repo.SaveProfile(_currentProfile);
        RefreshProfileCombo();
        UpdateTitleAndStatus();
        _lblStatusLeft.Text = $"Saved profile '{_currentProfile.ProfileName}' at {DateTime.Now:HH:mm:ss}";
    }

    private async Task OnSaveProfileAsAsync()
    {
        CollectProfileFromScreens(_currentProfile);
        var dlg = new SaveProfileWindow(_repo.ListProfileNames(), _currentProfile.ProfileName);
        var name = await dlg.ShowDialog<string?>(this);
        if (!string.IsNullOrWhiteSpace(name))
        {
            _currentProfile.ProfileName = name;
            _repo.SaveProfile(_currentProfile);
            RefreshProfileCombo();
            UpdateTitleAndStatus();
        }
    }

    private async Task OnDeleteProfileAsync()
    {
        var dlg = new ProfilePickerWindow(_repo.ListProfileNames(), isDelete: true);
        var selected = await dlg.ShowDialog<string?>(this);
        if (!string.IsNullOrWhiteSpace(selected) && !string.Equals(selected, "default", StringComparison.OrdinalIgnoreCase))
        {
            _repo.DeleteProfile(selected);
            if (string.Equals(_currentProfile.ProfileName, selected, StringComparison.OrdinalIgnoreCase))
            {
                _currentProfile = _repo.LoadProfile("default");
                LoadProfileIntoScreens(_currentProfile);
            }
            RefreshProfileCombo();
            UpdateTitleAndStatus();
        }
    }

    private async Task OnProgram716Async()
    {
        if (_activeKey == "terminal" && _screens["terminal"] is TerminalModeView term)
            term.DeactivateTerminal();

        CollectProfileFromScreens(_currentProfile);
        var settings = GetLiveCommSettings();
        _repo.SaveSettings(settings);

        var pgm = new ProgramProgressWindow();
        pgm.Show(this);
        await pgm.RunAsync(settings, _currentProfile);
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        if (_screens["terminal"] is TerminalModeView term) term.DeactivateTerminal();
        _termTransport.Dispose();
        _repo.SaveSettings(GetLiveCommSettings());
        base.OnClosing(e);
    }
}

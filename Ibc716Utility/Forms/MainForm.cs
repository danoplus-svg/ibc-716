using System.Drawing.Drawing2D;
using Ibc716Utility.Comms;
using Ibc716Utility.Data;
using Ibc716Utility.Models;

namespace Ibc716Utility.Forms;

/// <summary>
/// Modernized shell combining VB6 `main716` and `commandmenu` with a sleek dark sidebar
/// whose selected tab connects seamlessly into the light-grey workspace.
/// </summary>
public sealed class MainForm : Form
{
    private readonly ProfileRepository _repo;
    private readonly DeviceTransport _terminalTransport = new();
    private CommSettings _commSettings;
    private DeviceProfile _currentProfile;

    private readonly Panel _contentHost;
    private readonly ComboBox _cmbProfiles;
    private readonly Button _btnConnBadge;
    private readonly StatusStrip _statusStrip;
    private readonly ToolStripStatusLabel _lblProfileStatus;
    private readonly ToolStripStatusLabel _lblCommStatus;

    private readonly Dictionary<string, Control> _screens = new();
    private readonly Dictionary<string, SidebarTabButton> _navTabs = new();
    private string _activeKey = "";
    private bool _suppressProfileCombo;

    private const int SidebarWidth = 232;

    public MainForm(ProfileRepository repo)
    {
        _repo = repo;
        _commSettings = _repo.LoadSettings();
        _currentProfile = _repo.LoadProfile("default");

        Width = 1180;
        Height = 820;
        MinimumSize = new Size(960, 660);
        StartPosition = FormStartPosition.CenterScreen;
        Font = UiHelpers.BodyFont;
        BackColor = UiHelpers.CanvasBg;

        // Clean MenuStrip
        var menu = new MenuStrip
        {
            BackColor = Color.FromArgb(248, 250, 253),
            Padding = new Padding(6, 2, 0, 2)
        };

        var mProfiles = new ToolStripMenuItem("Profiles");
        mProfiles.DropDownItems.Add(MakeMenuItem("Load Profile...", (_, _) => OnLoadProfile()));
        mProfiles.DropDownItems.Add(MakeMenuItem("Save Profile", (_, _) => OnQuickSaveProfile()));
        mProfiles.DropDownItems.Add(MakeMenuItem("Save Profile As...", (_, _) => OnSaveProfileAs()));
        mProfiles.DropDownItems.Add(new ToolStripSeparator());
        mProfiles.DropDownItems.Add(MakeMenuItem("Delete Profile...", (_, _) => OnDeleteProfile()));

        var mReference = new ToolStripMenuItem("Reference");
        mReference.DropDownItems.Add(MakeMenuItem("Wiring Color Codes (716/718 & 716R/718R)", (_, _) => { using var f = new WiringCodesForm(); f.ShowDialog(this); }));
        mReference.DropDownItems.Add(MakeMenuItem("Bit Size Table (1–64 bits)", (_, _) => { using var f = new BitSizeTableForm(); f.ShowDialog(this); }));

        var mHelp = new ToolStripMenuItem("Help");
        mHelp.DropDownItems.Add(MakeMenuItem("User Guide (RTF Help)", (_, _) => { using var f = new HelpForm(); f.ShowDialog(this); }));
        mHelp.DropDownItems.Add(MakeMenuItem("Converter Revisions (v1.94–v1.99)", (_, _) => { using var f = new RevisionsForm(); f.ShowDialog(this); }));
        mHelp.DropDownItems.Add(new ToolStripSeparator());
        mHelp.DropDownItems.Add(MakeMenuItem("About IBC 716/718 Utility", (_, _) => { using var f = new AboutForm(_repo.DatabasePath); f.ShowDialog(this); }));

        menu.Items.AddRange([mProfiles, mReference, mHelp]);

        // Modern Top Action Bar (sits above the workspace, right of the dark sidebar)
        var topBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 58,
            BackColor = UiHelpers.HeaderBg,
            Padding = new Padding(16, 11, 16, 11)
        };
        topBar.Paint += (_, e) =>
        {
            using var pen = new Pen(UiHelpers.CardBorder, 1f);
            e.Graphics.DrawLine(pen, 0, topBar.Height - 1, topBar.Width, topBar.Height - 1);
        };

        var leftTop = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            Width = 540,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.Transparent
        };

        var lblProf = UiHelpers.MakeLabel("Profile:", true);
        lblProf.Margin = new Padding(0, 8, 8, 0);

        _cmbProfiles = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 190,
            Font = UiHelpers.BodyFont,
            Margin = new Padding(0, 5, 10, 0)
        };
        _cmbProfiles.SelectedIndexChanged += (_, _) =>
        {
            if (_suppressProfileCombo || _cmbProfiles.SelectedItem is not string name) return;
            _currentProfile = _repo.LoadProfile(name);
            LoadProfileIntoAllScreens(_currentProfile);
            UpdateTitleAndStatus();
        };

        var btnSave = UiHelpers.MakeSecondaryButton("Save", 72, 32);
        btnSave.Margin = new Padding(0, 1, 6, 0);
        btnSave.Click += (_, _) => OnQuickSaveProfile();

        var btnSaveAs = UiHelpers.MakeSecondaryButton("Save As...", 88, 32);
        btnSaveAs.Margin = new Padding(0, 1, 6, 0);
        btnSaveAs.Click += (_, _) => OnSaveProfileAs();

        var btnWiring = UiHelpers.MakeSecondaryButton("Wiring", 74, 32);
        btnWiring.Margin = new Padding(0, 1, 0, 0);
        btnWiring.Click += (_, _) => { using var f = new WiringCodesForm(); f.ShowDialog(this); };

        leftTop.Controls.AddRange([lblProf, _cmbProfiles, btnSave, btnSaveAs, btnWiring]);

        var rightTop = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Color.Transparent
        };

        var btnProgram = UiHelpers.MakeSuccessButton("▶  Program 716", 152, 34);
        btnProgram.Margin = new Padding(8, 0, 0, 0);
        btnProgram.Click += (_, _) => _ = OnProgram716Async();

        _btnConnBadge = UiHelpers.MakeSecondaryButton("●  COM1 · 115200 · 8N1", 208, 34);
        if (_btnConnBadge is ModernButton mb)
        {
            mb.TextColor = UiHelpers.PrimaryAccent;
            mb.FillColor = Color.FromArgb(242, 247, 255);
            mb.HoverColor = Color.FromArgb(230, 240, 255);
            mb.BorderColor = Color.FromArgb(196, 214, 246);
        }
        _btnConnBadge.Click += (_, _) => NavigateTo("comm");

        rightTop.Controls.AddRange([btnProgram, _btnConnBadge]);

        topBar.Controls.Add(leftTop);
        topBar.Controls.Add(rightTop);

        // Sleek Dark Slate Navigation Sidebar (zero right padding so active tab connects flush to workspace!)
        var sidebar = new Panel
        {
            Dock = DockStyle.Left,
            Width = SidebarWidth,
            BackColor = UiHelpers.SidebarBg,
            Padding = new Padding(0, 12, 0, 10)
        };
        sidebar.Paint += (_, e) =>
        {
            using var brush = new LinearGradientBrush(
                sidebar.ClientRectangle,
                UiHelpers.SidebarBg,
                UiHelpers.SidebarBgBottom,
                LinearGradientMode.Vertical);
            e.Graphics.FillRectangle(brush, sidebar.ClientRectangle);
        };

        var brandPanel = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Color.Transparent, Padding = new Padding(16, 4, 14, 8) };
        brandPanel.Paint += (_, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            // Subtle bottom divider under brand
            using var div = new Pen(Color.FromArgb(38, 54, 76), 1f);
            g.DrawLine(div, 16, brandPanel.Height - 1, brandPanel.Width - 16, brandPanel.Height - 1);

            // Sleek "2.0" pill badge
            var badgeRect = new Rectangle(154, 7, 36, 20);
            using var badgePath = UiHelpers.CreateRoundedRect(badgeRect, 10);
            using var badgeBg = new SolidBrush(UiHelpers.PrimaryAccent);
            g.FillPath(badgeBg, badgePath);
            TextRenderer.DrawText(g, "2.0", new Font("Segoe UI Semibold", 8f, FontStyle.Bold),
                badgeRect, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        };
        brandPanel.Controls.Add(new Label
        {
            Text = "IBC 716 / 718",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 13.5f, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(16, 4),
            BackColor = Color.Transparent
        });
        brandPanel.Controls.Add(new Label
        {
            Text = "Converter Utility 2.0",
            ForeColor = UiHelpers.SidebarSection,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
            AutoSize = true,
            Location = new Point(17, 32),
            BackColor = Color.Transparent
        });

        var navFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 6, 0, 10)
        };

        AddNavHeader(navFlow, "GENERAL");
        AddNavButton(navFlow, "comm", "Communications Setup");
        AddNavButton(navFlow, "terminal", "Terminal Mode (Hex)");
        AddNavButton(navFlow, "preprocess", "Preprocessors");
        AddNavButton(navFlow, "utilities", "716 Utilities");
        AddNavButton(navFlow, "flashdl", "Flash Download");

        AddNavHeader(navFlow, "716 SERIAL I/O");
        AddNavButton(navFlow, "serial", "General Settings");
        AddNavButton(navFlow, "sermask", "Input Masking");
        AddNavButton(navFlow, "sertowie", "Serial to Wiegand");
        AddNavButton(navFlow, "sertomag", "Serial to Mag");

        AddNavHeader(navFlow, "716 WIE / MAG INPUT");
        AddNavButton(navFlow, "wiesetup", "General Settings");
        AddNavButton(navFlow, "wiemaginput", "Input Options");
        AddNavButton(navFlow, "wiemasking", "Input Masking");
        AddNavButton(navFlow, "wietowie", "Wiegand Output");
        AddNavButton(navFlow, "wiemagout", "Mag Output");

        sidebar.Controls.Add(navFlow);
        sidebar.Controls.Add(brandPanel);

        // Main Workspace Host (flush against the sidebar's active tab!)
        _contentHost = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UiHelpers.CanvasBg,
            Padding = new Padding(8, 6, 8, 6)
        };

        _statusStrip = new StatusStrip
        {
            BackColor = Color.White,
            SizingGrip = false
        };
        _lblProfileStatus = new ToolStripStatusLabel { Spring = true, TextAlign = ContentAlignment.MiddleLeft, ForeColor = UiHelpers.TextMuted };
        _lblCommStatus = new ToolStripStatusLabel { TextAlign = ContentAlignment.MiddleRight, ForeColor = UiHelpers.TextMuted };
        _statusStrip.Items.AddRange([_lblProfileStatus, _lblCommStatus]);

        Controls.Add(_contentHost);
        Controls.Add(topBar);
        Controls.Add(sidebar);
        Controls.Add(_statusStrip);
        Controls.Add(menu);
        MainMenuStrip = menu;

        InitializeScreens();
        RefreshProfileCombo();
        LoadProfileIntoAllScreens(_currentProfile);
        UpdateTitleAndStatus();
        NavigateTo("comm");
    }

    private static ToolStripMenuItem MakeMenuItem(string text, EventHandler onClick)
    {
        var item = new ToolStripMenuItem(text);
        item.Click += onClick;
        return item;
    }

    private void AddNavHeader(FlowLayoutPanel flow, string text)
    {
        flow.Controls.Add(new Label
        {
            Text = text,
            ForeColor = UiHelpers.SidebarSection,
            Font = new Font("Segoe UI Semibold", 7.75f, FontStyle.Bold),
            AutoSize = true,
            BackColor = Color.Transparent,
            Margin = new Padding(18, 14, 4, 4)
        });
    }

    private void AddNavButton(FlowLayoutPanel flow, string key, string label)
    {
        var tab = new SidebarTabButton
        {
            Text = label,
            Width = SidebarWidth - 10 // Left margin 10px, right margin 0px -> connects flush to workspace!
        };
        tab.Click += (_, _) => NavigateTo(key);
        _navTabs[key] = tab;
        flow.Controls.Add(tab);
    }

    private void InitializeScreens()
    {
        var commScreen = new CommSetupScreen();
        commScreen.LoadSettings(_commSettings);
        commScreen.SettingsChanged += (_, _) =>
        {
            commScreen.SaveSettings(_commSettings);
            _repo.SaveSettings(_commSettings);
            UpdateTitleAndStatus();
            MessageBox.Show(this, "Communications settings saved.", "Communications Setup", MessageBoxButtons.OK, MessageBoxIcon.Information);
        };

        _screens["comm"] = commScreen;
        _screens["terminal"] = new TerminalModeScreen(_terminalTransport, GetLiveCommSettings);
        _screens["preprocess"] = new PreprocessScreen();
        _screens["utilities"] = new UtilitiesScreen(GetLiveCommSettings);
        _screens["flashdl"] = new FlashDownloadScreen(GetLiveCommSettings);
        _screens["serial"] = new SerialGeneralScreen();
        _screens["sermask"] = new SerialMaskScreen();
        _screens["sertowie"] = new SerialToWiegandScreen();
        _screens["sertomag"] = new SerialToMagScreen();
        _screens["wiesetup"] = new WieSetupScreen();
        _screens["wiemaginput"] = new WieMagInputScreen();
        _screens["wiemasking"] = new WieMaskingScreen();
        _screens["wietowie"] = new WieToWieScreen();
        _screens["wiemagout"] = new WieMagOutScreen();

        foreach (var ctrl in _screens.Values)
            ctrl.BackColor = UiHelpers.CanvasBg;
    }

    private void RefreshProfileCombo()
    {
        _suppressProfileCombo = true;
        try
        {
            _cmbProfiles.Items.Clear();
            foreach (var name in _repo.ListProfileNames())
                _cmbProfiles.Items.Add(name);
            int idx = _cmbProfiles.FindStringExact(_currentProfile.ProfileName);
            if (idx >= 0) _cmbProfiles.SelectedIndex = idx;
        }
        finally
        {
            _suppressProfileCombo = false;
        }
    }

    private CommSettings GetLiveCommSettings()
    {
        if (_screens["comm"] is CommSetupScreen cs)
            cs.SaveSettings(_commSettings);
        return _commSettings;
    }

    private void NavigateTo(string key)
    {
        if (_activeKey == "terminal" && key != "terminal" && _screens["terminal"] is TerminalModeScreen oldTerm)
            oldTerm.DeactivateTerminal();

        _activeKey = key;
        _contentHost.Controls.Clear();
        var ctrl = _screens[key];
        ctrl.Dock = DockStyle.Fill;
        _contentHost.Controls.Add(ctrl);

        foreach (var (k, tab) in _navTabs)
            tab.IsActive = k == key;

        if (key == "terminal" && ctrl is TerminalModeScreen term)
            term.ActivateTerminal();
    }

    private void LoadProfileIntoAllScreens(DeviceProfile profile)
    {
        foreach (var ctrl in _screens.Values)
            if (ctrl is IProfileScreen ps)
                ps.LoadFromProfile(profile);
    }

    private void CollectProfileFromAllScreens(DeviceProfile profile)
    {
        foreach (var ctrl in _screens.Values)
            if (ctrl is IProfileScreen ps)
                ps.SaveToProfile(profile);
    }

    private void UpdateTitleAndStatus()
    {
        Text = $"IBC 716/718 Converter Utility 2.0  —  Profile: {_currentProfile.ProfileName}";
        _lblProfileStatus.Text = $"Profile: {_currentProfile.ProfileName}  |  SQLite: {_repo.DatabasePath}";
        string connSummary = _commSettings.IsSerial
            ? $"{_commSettings.ComPortName} · {_commSettings.BaudRate} · {_commSettings.ParityDescription}"
            : $"TCP · {_commSettings.IpAddress}:{_commSettings.RemotePort}";
        _btnConnBadge.Text = $"●  {connSummary}";
        _lblCommStatus.Text = connSummary;
    }

    private void OnLoadProfile()
    {
        using var dlg = new LoadProfileDialog(_repo.ListProfileNames());
        if (dlg.ShowDialog(this) == DialogResult.OK && dlg.SelectedProfile is not null)
        {
            _currentProfile = _repo.LoadProfile(dlg.SelectedProfile);
            LoadProfileIntoAllScreens(_currentProfile);
            RefreshProfileCombo();
            UpdateTitleAndStatus();
        }
    }

    private void OnQuickSaveProfile()
    {
        CollectProfileFromAllScreens(_currentProfile);
        _repo.SaveProfile(_currentProfile);
        RefreshProfileCombo();
        UpdateTitleAndStatus();
        _lblProfileStatus.Text = $"Saved profile '{_currentProfile.ProfileName}' at {DateTime.Now:HH:mm:ss}";
    }

    private void OnSaveProfileAs()
    {
        CollectProfileFromAllScreens(_currentProfile);
        using var dlg = new SaveProfileDialog(_repo.ListProfileNames(), _currentProfile.ProfileName);
        if (dlg.ShowDialog(this) == DialogResult.OK)
        {
            _currentProfile.ProfileName = dlg.ProfileName;
            _repo.SaveProfile(_currentProfile);
            RefreshProfileCombo();
            UpdateTitleAndStatus();
        }
    }

    private void OnDeleteProfile()
    {
        using var dlg = new LoadProfileDialog(_repo.ListProfileNames(), isDeleteMode: true);
        if (dlg.ShowDialog(this) == DialogResult.OK && dlg.SelectedProfile is not null)
        {
            if (string.Equals(dlg.SelectedProfile, "default", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(this, "The 'default' profile cannot be deleted.", "Delete Profile", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (MessageBox.Show(this, $"Delete profile '{dlg.SelectedProfile}'?", "Delete Profile",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                _repo.DeleteProfile(dlg.SelectedProfile);
                if (string.Equals(_currentProfile.ProfileName, dlg.SelectedProfile, StringComparison.OrdinalIgnoreCase))
                {
                    _currentProfile = _repo.LoadProfile("default");
                    LoadProfileIntoAllScreens(_currentProfile);
                }
                RefreshProfileCombo();
                UpdateTitleAndStatus();
            }
        }
    }

    private async Task OnProgram716Async()
    {
        if (_activeKey == "terminal" && _screens["terminal"] is TerminalModeScreen term)
            term.DeactivateTerminal();

        CollectProfileFromAllScreens(_currentProfile);
        var settings = GetLiveCommSettings();
        _repo.SaveSettings(settings);

        using var pgm = new ProgramProgressForm();
        pgm.Show(this);
        await pgm.RunAsync(settings, _currentProfile);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_screens["terminal"] is TerminalModeScreen term)
            term.DeactivateTerminal();
        _terminalTransport.Dispose();
        _repo.SaveSettings(GetLiveCommSettings());
        base.OnFormClosing(e);
    }
}

namespace Automute;

public partial class Form1 : Form
{
    private readonly FocusMonitor _focusMonitor = new();
    private AppSettings _settings = null!;
    private NotifyIcon _trayIcon = null!;
    private ComboBox _cboTarget = null!;
    private ListBox _lstMute = null!;
    private ListBox _lstDontMute = null!;
    private Button _btnRefresh = null!;
    private Button _btnToggle = null!;
    private Button _btnMoveDown = null!;
    private Button _btnMoveUp = null!;
    private Label _lblStatus = null!;

    private bool _monitoring;
    private HashSet<int> _targetPids = new();
    private string _targetProcessName = "";
    private List<int> _mutedPids = new();
    private bool _isMuted;

    public Form1()
    {
        InitializeComponent();
        LoadAppIcon();
        _settings = AppSettings.Load();
        BuildUI();
        SetupTrayIcon();
        RefreshAppList();
    }

    private void LoadAppIcon()
    {
        var stream = typeof(Form1).Assembly.GetManifestResourceStream("app.ico");
        if (stream != null)
            Icon = new Icon(stream);
    }

    private void BuildUI()
    {
        Text = "Focusmute";
        ClientSize = new Size(420, 570);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        // Target app selection
        var lblTarget = new Label { Text = "Focus app (your game):", Location = new Point(15, 15), AutoSize = true };
        _cboTarget = new ComboBox
        {
            Location = new Point(15, 38),
            Size = new Size(295, 25),
            DropDownStyle = ComboBoxStyle.DropDownList
        };

        _btnRefresh = new Button { Text = "Refresh", Location = new Point(320, 36), Size = new Size(80, 27) };
        _btnRefresh.Click += (_, _) => RefreshAppList();

        // Mute list (top)
        var lblMute = new Label { Text = "Mute these apps:", Location = new Point(15, 75), AutoSize = true };
        _lstMute = new ListBox
        {
            Location = new Point(15, 95),
            Size = new Size(385, 150),
            SelectionMode = SelectionMode.MultiExtended
        };

        // Shuttle buttons — centered between the two lists, side by side
        _btnMoveDown = new Button
        {
            Text = "\u25BC",
            Location = new Point(155, 252),
            Size = new Size(50, 30),
            Font = new Font(Font.FontFamily, 12)
        };
        _btnMoveDown.Click += (_, _) => MoveSelected(_lstMute, _lstDontMute);

        _btnMoveUp = new Button
        {
            Text = "\u25B2",
            Location = new Point(215, 252),
            Size = new Size(50, 30),
            Font = new Font(Font.FontFamily, 12)
        };
        _btnMoveUp.Click += (_, _) => MoveSelected(_lstDontMute, _lstMute);

        // Don't mute list (bottom)
        var lblDontMute = new Label { Text = "Don't mute these apps:", Location = new Point(15, 290), AutoSize = true };
        _lstDontMute = new ListBox
        {
            Location = new Point(15, 310),
            Size = new Size(385, 150),
            SelectionMode = SelectionMode.MultiExtended
        };

        // Start/Stop
        _btnToggle = new Button
        {
            Text = "Start",
            Location = new Point(15, 475),
            Size = new Size(385, 40),
            Font = new Font(Font.FontFamily, 11, FontStyle.Bold)
        };
        _btnToggle.Click += (_, _) => ToggleMonitoring();

        _lblStatus = new Label
        {
            Text = "Stopped",
            Location = new Point(15, 525),
            Size = new Size(385, 30),
            ForeColor = Color.Gray
        };

        Controls.AddRange([lblTarget, _cboTarget, _btnRefresh,
            lblMute, _lstMute, _btnMoveDown, _btnMoveUp,
            lblDontMute, _lstDontMute,
            _btnToggle, _lblStatus]);
    }

    private void MoveSelected(ListBox from, ListBox to)
    {
        if (from.SelectedItems.Count == 0) return;
        var items = from.SelectedItems.Cast<AppEntry>().ToList();
        foreach (var item in items)
        {
            from.Items.Remove(item);
            to.Items.Add(item);
        }
        SortListBox(to);
        SaveCurrentState();
    }

    private static void SortListBox(ListBox lb)
    {
        var items = lb.Items.Cast<AppEntry>().OrderBy(e => e.ProcessName).ToList();
        lb.Items.Clear();
        foreach (var item in items)
            lb.Items.Add(item);
    }

    private void SetupTrayIcon()
    {
        var contextMenu = new ContextMenuStrip();
        contextMenu.Items.Add("Show", null, (_, _) => ShowFromTray());
        contextMenu.Items.Add("Quit", null, (_, _) => QuitApp());

        _trayIcon = new NotifyIcon
        {
            Icon = Icon,
            Text = "Focusmute",
            ContextMenuStrip = contextMenu,
            Visible = false
        };
        _trayIcon.DoubleClick += (_, _) => ShowFromTray();
    }

    private void RefreshAppList()
    {
        var sessions = AudioManager.GetAudioSessions();
        var currentPid = Environment.ProcessId;

        _cboTarget.Items.Clear();
        _lstMute.Items.Clear();
        _lstDontMute.Items.Clear();

        var muteSet = new HashSet<string>(_settings.MuteList, StringComparer.OrdinalIgnoreCase);
        var dontMuteSet = new HashSet<string>(_settings.DontMuteList, StringComparer.OrdinalIgnoreCase);

        foreach (var s in sessions.OrderBy(s => s.ProcessName))
        {
            if (s.ProcessId == currentPid) continue;
            var entry = new AppEntry(s.ProcessId, s.ProcessName);
            _cboTarget.Items.Add(entry);

            if (dontMuteSet.Contains(s.ProcessName))
                _lstDontMute.Items.Add(entry);
            else
                _lstMute.Items.Add(entry);
        }

        // Restore target selection
        if (_settings.TargetProcessName != null)
        {
            for (int i = 0; i < _cboTarget.Items.Count; i++)
            {
                if (((AppEntry)_cboTarget.Items[i]).ProcessName
                    .Equals(_settings.TargetProcessName, StringComparison.OrdinalIgnoreCase))
                {
                    _cboTarget.SelectedIndex = i;
                    break;
                }
            }
        }
        if (_cboTarget.SelectedIndex == -1 && _cboTarget.Items.Count > 0)
            _cboTarget.SelectedIndex = 0;
    }

    private void SaveCurrentState()
    {
        _settings.TargetProcessName = (_cboTarget.SelectedItem as AppEntry)?.ProcessName;
        _settings.MuteList = _lstMute.Items.Cast<AppEntry>().Select(e => e.ProcessName).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        _settings.DontMuteList = _lstDontMute.Items.Cast<AppEntry>().Select(e => e.ProcessName).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        _settings.Save();
    }

    private void ToggleMonitoring()
    {
        if (_monitoring)
            StopMonitoring();
        else
            StartMonitoring();
    }

    private void StartMonitoring()
    {
        if (_cboTarget.SelectedItem is not AppEntry target) return;

        SaveCurrentState();

        _targetProcessName = target.ProcessName.ToLower();
        _targetPids = new HashSet<int> { target.ProcessId };

        foreach (AppEntry item in _cboTarget.Items)
        {
            if (item.ProcessName.Equals(target.ProcessName, StringComparison.OrdinalIgnoreCase))
                _targetPids.Add(item.ProcessId);
        }

        _monitoring = true;
        _btnToggle.Text = "Stop";
        _cboTarget.Enabled = false;
        _lstMute.Enabled = false;
        _lstDontMute.Enabled = false;
        _btnMoveUp.Enabled = false;
        _btnMoveDown.Enabled = false;
        _btnRefresh.Enabled = false;
        _lblStatus.Text = "Monitoring...";
        _lblStatus.ForeColor = Color.Green;

        _focusMonitor.Start(OnFocusChanged);

        var current = FocusMonitor.GetCurrentForeground();
        if (current.HasValue)
            OnFocusChanged(current.Value.pid, current.Value.name);
    }

    private void StopMonitoring()
    {
        _monitoring = false;
        _focusMonitor.Dispose();

        if (_isMuted)
        {
            AudioManager.UnmuteByPids(_mutedPids);
            _mutedPids.Clear();
            _isMuted = false;
        }

        _btnToggle.Text = "Start";
        _cboTarget.Enabled = true;
        _lstMute.Enabled = true;
        _lstDontMute.Enabled = true;
        _btnMoveUp.Enabled = true;
        _btnMoveDown.Enabled = true;
        _btnRefresh.Enabled = true;
        _lblStatus.Text = "Stopped";
        _lblStatus.ForeColor = Color.Gray;
    }

    private void OnFocusChanged(int pid, string processName)
    {
        if (!_monitoring) return;

        bool isTarget = _targetPids.Contains(pid) ||
                        processName.Equals(_targetProcessName, StringComparison.OrdinalIgnoreCase);

        if (isTarget && !_isMuted)
        {
            // Build the set of PIDs to NOT mute: target + don't-mute list
            var excludePids = new HashSet<int>(_targetPids);
            var dontMuteNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            // Read from UI on UI thread
            try
            {
                Invoke(() =>
                {
                    foreach (AppEntry item in _lstDontMute.Items)
                        dontMuteNames.Add(item.ProcessName);
                });
            }
            catch { }

            // Find PIDs for don't-mute names from current audio sessions
            var sessions = AudioManager.GetAudioSessions();
            foreach (var s in sessions)
            {
                if (dontMuteNames.Contains(s.ProcessName))
                    excludePids.Add(s.ProcessId);
            }

            AudioManager.MuteAllExcept(excludePids, out _mutedPids);
            _isMuted = true;
            BeginInvoke(() =>
            {
                _lblStatus.Text = "Game focused — others muted";
                _lblStatus.ForeColor = Color.OrangeRed;
            });
        }
        else if (!isTarget && _isMuted)
        {
            AudioManager.UnmuteByPids(_mutedPids);
            _mutedPids.Clear();
            _isMuted = false;
            BeginInvoke(() =>
            {
                _lblStatus.Text = "Monitoring...";
                _lblStatus.ForeColor = Color.Green;
            });
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            SaveCurrentState();
            Hide();
            _trayIcon.Visible = true;
            _trayIcon.ShowBalloonTip(1000, "Focusmute", "Running in the system tray.", ToolTipIcon.Info);
        }
        else
        {
            base.OnFormClosing(e);
        }
    }

    private void ShowFromTray()
    {
        Show();
        WindowState = FormWindowState.Normal;
        BringToFront();
        _trayIcon.Visible = false;
    }

    private void QuitApp()
    {
        SaveCurrentState();
        if (_monitoring) StopMonitoring();
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        Application.Exit();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _focusMonitor.Dispose();
        base.OnFormClosed(e);
    }
}

public record AppEntry(int ProcessId, string ProcessName)
{
    public override string ToString() => $"{ProcessName} (PID: {ProcessId})";
}

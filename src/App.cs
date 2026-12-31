using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Yoruldum FPS Limiter")]
[assembly: AssemblyProduct("Yoruldum FPS Limiter")]
[assembly: AssemblyVersion("1.3.0.0")]

public class MainForm : Form
{
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    const int DarkTitleBar = 20;
    const int GameExitDelay = 5;
    static readonly int[] Presets = { 30, 60, 120, 144 };

    static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "yoruldum-fps-limiter");
    public static readonly string SavePath = Path.Combine(Folder, "previous-settings.txt");
    public static readonly string SettingsPath = Path.Combine(Folder, "settings.txt");

    readonly LimiterGroup limiters;
    readonly Settings settings;
    readonly Dot dot = new Dot();
    readonly Label status = new Label(), hint = new Label(), footer = new Label();
    readonly LinkLabel update = new LinkLabel(), copy = new LinkLabel();
    readonly TextBox input = new TextBox();
    readonly RoundButton[] presets = new RoundButton[Presets.Length];
    readonly RoundButton apply, remove;
    readonly Switch onlyFiveM = new Switch(), autostart = new Switch();
    readonly NotifyIcon tray = new NotifyIcon();
    readonly ToolStripMenuItem trayApply, trayRemove;
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 1000 };

    bool startHidden, isArmed, isGameOn, isUpdateChecked, isSettingAutostart;
    int applied, missedChecks, copiedTicks;
    string lastError;

    public MainForm(LimiterGroup limiters, Settings settings, bool startHidden)
    {
        this.limiters = limiters;
        this.settings = settings;
        this.startHidden = startHidden;
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = Program.Title;
        Icon = new Icon(Resource("app.ico"));
        Font = new Font("Segoe UI", 10);
        BackColor = Theme.Background;
        ForeColor = Theme.TextColor;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(360, 460);

        Card state = new Card();
        state.SetBounds(20, 20, 320, 68);
        dot.SetBounds(16, 21, 10, 10);
        status.SetBounds(32, 12, 216, 26);
        status.Font = new Font("Segoe UI Semibold", 12);
        status.TextAlign = ContentAlignment.MiddleLeft;
        hint.SetBounds(33, 38, 216, 18);
        hint.Font = new Font("Segoe UI", 8.25f);
        hint.ForeColor = Theme.Muted;
        PictureBox logo = new PictureBox { Image = Image.FromStream(Resource("logo.png")), SizeMode = PictureBoxSizeMode.Zoom };
        logo.SetBounds(256, 12, 52, 44);
        state.Controls.AddRange(new Control[] { dot, status, hint, logo });
        Controls.Add(state);

        Card number = new Card();
        number.SetBounds(20, 100, 320, 76);
        input.SetBounds(100, 12, 120, 48);
        input.Font = new Font("Segoe UI Semibold", 26);
        input.TextAlign = HorizontalAlignment.Center;
        input.BorderStyle = BorderStyle.None;
        input.BackColor = Theme.Surface;
        input.ForeColor = Theme.TextColor;
        input.MaxLength = 4;
        input.AccessibleName = "FPS";
        input.KeyPress += delegate(object sender, KeyPressEventArgs e) { e.Handled = !char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar); };
        input.TextChanged += delegate { ShowPresets(); };
        input.Leave += delegate { SetInput(ReadInput()); };
        number.Controls.Add(input);
        RoundButton less = MakeButton(number, "−", 14, 16, 44, 44, Theme.Raised);
        RoundButton more = MakeButton(number, "+", 262, 16, 44, 44, Theme.Raised);
        less.AccessibleName = Lang.T("Azalt", "Decrease");
        more.AccessibleName = Lang.T("Artır", "Increase");
        less.Font = more.Font = new Font("Segoe UI", 14);
        less.Click += delegate { SetInput(ReadInput() - 1); };
        more.Click += delegate { SetInput(ReadInput() + 1); };
        Controls.Add(number);

        for (int i = 0; i < Presets.Length; i++)
        {
            int fps = Presets[i];
            presets[i] = MakeButton(this, fps.ToString(), 20 + i * 82, 188, 74, 36, Theme.Surface);
            presets[i].Click += delegate { SetInput(fps); };
        }

        apply = MakeButton(this, Lang.T("Sınırla", "Apply limit"), 20, 240, 320, 44, Theme.Accent);
        apply.Font = new Font("Segoe UI Semibold", 11);
        remove = MakeButton(this, Lang.T("Sınırı kaldır", "Remove limit"), 20, 290, 320, 34, Theme.Background);
        remove.ForeColor = Theme.Muted;
        apply.Click += delegate { Run(Apply); };
        remove.Click += delegate { Run(RemoveLimit); };
        AcceptButton = apply;
        ActiveControl = apply;

        onlyFiveM.Text = Lang.T("Yalnızca FiveM açıkken sınırla", "Limit only while FiveM is running");
        onlyFiveM.SetBounds(20, 340, 320, 30);
        onlyFiveM.Checked = settings.OnlyFiveM;
        onlyFiveM.CheckedChanged += delegate { Run(ChangeOnlyFiveM); };
        autostart.Text = Lang.T("Windows ile başlat", "Start with Windows");
        autostart.SetBounds(20, 374, 320, 30);
        autostart.CheckedChanged += delegate { if (!isSettingAutostart) Run(ChangeAutostart); };
        Controls.Add(onlyFiveM);
        Controls.Add(autostart);

        footer.SetBounds(20, 426, 180, 20);
        footer.Font = update.Font = copy.Font = new Font("Segoe UI", 8.25f);
        footer.ForeColor = Theme.Muted;
        footer.Text = limiters.Brands + " · " + Info.Version;
        update.SetBounds(20, 426, 180, 20);
        update.LinkColor = update.ActiveLinkColor = Theme.AccentText;
        update.Visible = false;
        update.LinkClicked += delegate { Run(OpenUpdatePage); };
        copy.SetBounds(200, 426, 140, 20);
        copy.TextAlign = ContentAlignment.TopRight;
        copy.LinkColor = copy.ActiveLinkColor = Theme.Muted;
        copy.LinkBehavior = update.LinkBehavior = LinkBehavior.HoverUnderline;
        copy.LinkClicked += delegate { Run(CopyInfo); };
        ShowCopyText(false);
        Controls.Add(footer);
        Controls.Add(update);
        Controls.Add(copy);

        ContextMenuStrip menu = new ContextMenuStrip();
        menu.Items.Add(Lang.T("Göster", "Show"), null, delegate { ShowWindow(); });
        menu.Items.Add(new ToolStripSeparator());
        trayApply = new ToolStripMenuItem(Lang.T("Sınırla", "Apply limit"), null, delegate { Run(Apply); });
        trayRemove = new ToolStripMenuItem(Lang.T("Sınırı kaldır", "Remove limit"), null, delegate { Run(RemoveLimit); });
        menu.Items.Add(trayApply);
        menu.Items.Add(trayRemove);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(Lang.T("Çıkış", "Exit"), null, delegate { Close(); });
        tray.Icon = Icon;
        tray.ContextMenuStrip = menu;
        tray.MouseClick += delegate(object sender, MouseEventArgs e) { if (e.Button == MouseButtons.Left) ShowWindow(); };
        tray.Visible = true;

        ResumeLayout(false);
        PerformLayout();

        try { limiters.Undo(); }
        catch (Exception error) { lastError = error.Message; }
        try
        {
            if (Autostart.IsOn())
            {
                Autostart.Set(true);
                SetAutostartSwitch(true);
            }
        }
        catch (Exception error) { lastError = error.Message; }

        SetInput(settings.Fps);
        isArmed = settings.Armed && (settings.OnlyFiveM || startHidden);
        ShowState();
        timer.Tick += delegate { Tick(); };
        timer.Start();
    }

    static Stream Resource(string name)
    {
        return Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
    }

    static RoundButton MakeButton(Control parent, string text, int x, int y, int width, int height, Color color)
    {
        RoundButton button = new RoundButton { Text = text, BackColor = color, ForeColor = Theme.TextColor, Cursor = Cursors.Hand };
        button.SetBounds(x, y, width, height);
        parent.Controls.Add(button);
        return button;
    }

    int ReadInput()
    {
        int fps;
        return int.TryParse(input.Text, out fps) ? fps : settings.Fps;
    }

    void SetInput(int fps)
    {
        input.Text = Math.Min(Math.Max(fps, limiters.Min), limiters.Max).ToString();
    }

    void ShowPresets()
    {
        for (int i = 0; i < presets.Length; i++)
            if (presets[i] != null) presets[i].IsSelected = input.Text == Presets[i].ToString();
    }

    void Apply()
    {
        SetInput(ReadInput());
        settings.Fps = ReadInput();
        SetArmed(true);
        applied = 0;
        Sync();
    }

    void RemoveLimit()
    {
        SetArmed(false);
        applied = 0;
        limiters.Remove();
    }

    void SetArmed(bool armed)
    {
        isArmed = settings.Armed = armed;
        settings.Save();
    }

    void ChangeOnlyFiveM()
    {
        settings.OnlyFiveM = onlyFiveM.Checked;
        settings.Save();
        Sync();
    }

    void ChangeAutostart()
    {
        try { Autostart.Set(autostart.Checked); }
        finally { SetAutostartSwitch(Autostart.IsOn()); }
    }

    void SetAutostartSwitch(bool on)
    {
        isSettingAutostart = true;
        autostart.Checked = on;
        isSettingAutostart = false;
    }

    bool Sync()
    {
        int wanted = isArmed && (!settings.OnlyFiveM || isGameOn) ? settings.Fps : 0;
        if (wanted == applied) return false;
        applied = wanted;
        if (wanted != 0) limiters.Limit(wanted);
        else limiters.Undo();
        return true;
    }

    void Tick()
    {
        if (copiedTicks > 0 && --copiedTicks == 0) ShowCopyText(false);
        if (!isUpdateChecked)
        {
            isUpdateChecked = true;
            ThreadPool.QueueUserWorkItem(delegate { ReportUpdate(Updates.FindNewer()); });
        }

        bool wasGameOn = isGameOn;
        if (Game.IsRunning())
        {
            missedChecks = 0;
            isGameOn = true;
        }
        else if (isGameOn && ++missedChecks >= GameExitDelay) isGameOn = false;

        try
        {
            if (Sync() || wasGameOn != isGameOn) ShowState();
        }
        catch (Exception error)
        {
            lastError = error.Message;
            ShowState();
            tray.ShowBalloonTip(5000, Text, error.Message, ToolTipIcon.Warning);
        }
    }

    void ReportUpdate(string version)
    {
        if (version == null) return;
        try
        {
            BeginInvoke((Action)delegate
            {
                update.Text = Lang.T("Yeni sürüm " + version + " · indir", "Version " + version + " is out · download");
                update.Visible = true;
                footer.Visible = false;
                if (!Visible) tray.ShowBalloonTip(5000, Text, update.Text, ToolTipIcon.Info);
            });
        }
        catch (InvalidOperationException) { }
    }

    void OpenUpdatePage()
    {
        using (Process.Start(Updates.Page)) { }
    }

    void CopyInfo()
    {
        Clipboard.SetText(Info.Report(status.Text, lastError));
        ShowCopyText(true);
        copiedTicks = 3;
    }

    void ShowCopyText(bool isCopied)
    {
        copy.Text = isCopied ? Lang.T("Kopyalandı", "Copied") : Lang.T("Bilgileri kopyala", "Copy details");
    }

    void ShowState()
    {
        int current = 0;
        bool canRemove = isArmed;
        try
        {
            current = limiters.Current();
            canRemove |= limiters.CanRemove();
        }
        catch (Exception error) { lastError = error.Message; }

        if (applied != 0 && current != applied)
            SetStatus(Theme.Failed, Lang.T("Sınır tam açılamadı", "Limit not fully applied"), Lang.T("Bilgileri kopyalayıp bize iletin", "Copy the details and send them to us"));
        else if (applied != 0)
            SetStatus(Theme.On, Lang.T("Sınır açık: ", "Limit on: ") + current + " FPS", limiters.Brands == "AMD"
                ? Lang.T("Program kapanınca sınır kalkar", "Closing the program removes the limit")
                : Lang.T("Oyun zaten açıktıysa yeniden başlatın", "Restart the game if it was already open"));
        else if (isArmed)
            SetStatus(Theme.Waiting, Lang.T("FiveM bekleniyor", "Waiting for FiveM"), Lang.T("Açılınca sınır: ", "Limit when it starts: ") + settings.Fps + " FPS");
        else if (current != 0)
            SetStatus(Theme.On, Lang.T("Sınır açık: ", "Limit on: ") + current + " FPS", Lang.T("Sürücüde önceden ayarlanmış", "Already set in the driver"));
        else
            SetStatus(Theme.Muted, Lang.T("Sınır kapalı", "Limit off"), Lang.T("FPS seçip Sınırla'ya basın", "Pick an FPS and click Apply limit"));

        remove.Enabled = trayRemove.Enabled = canRemove;
        tray.Text = Text + "\n" + status.Text;
    }

    void SetStatus(Color color, string title, string text)
    {
        dot.ForeColor = color;
        status.Text = title;
        hint.Text = text;
    }

    void Run(Action action)
    {
        try
        {
            action();
        }
        catch (Exception error)
        {
            lastError = error.Message;
            ShowState();
            MessageBox.Show(this, error.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        ShowState();
    }

    public void ShowWindow()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    protected override void SetVisibleCore(bool value)
    {
        if (startHidden)
        {
            startHidden = false;
            if (!IsHandleCreated) CreateHandle();
            value = false;
        }
        base.SetVisibleCore(value);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int on = 1;
        DwmSetWindowAttribute(Handle, DarkTitleBar, ref on, sizeof(int));
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (WindowState != FormWindowState.Minimized) return;
        Hide();
        if (settings.TrayTipShown) return;
        settings.TrayTipShown = true;
        settings.Save();
        tray.ShowBalloonTip(5000, Text, Lang.T("Program saatin yanında çalışmaya devam ediyor.", "The program keeps running next to the clock."), ToolTipIcon.Info);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (e.CloseReason != CloseReason.UserClosing || !isGameOn || applied == 0) return;
        string question = Lang.T("FiveM açık. Programı kapatırsanız FPS sınırı kalkar. Kapatılsın mı?",
            "FiveM is running. Closing the program removes the FPS limit. Close it?");
        if (MessageBox.Show(this, question, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            e.Cancel = true;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        timer.Stop();
        tray.Visible = false;
        try
        {
            limiters.Undo();
        }
        catch (Exception error)
        {
            if (e.CloseReason != CloseReason.WindowsShutDown)
                MessageBox.Show(this, error.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        base.OnFormClosed(e);
    }
}

public static class Program
{
    public const string Title = "Yoruldum FPS Limiter";
    const uint AnyProcess = 0xFFFFFFFF;

    [DllImport("user32.dll")]
    static extern bool AllowSetForegroundWindow(uint process);

    [STAThread]
    public static void Main(string[] args)
    {
        bool isTray = Array.IndexOf(args, Autostart.Argument) >= 0;
        bool isFirst;
        using (new Mutex(true, "yoruldum-fps-limiter", out isFirst))
        using (EventWaitHandle showRequest = new EventWaitHandle(false, EventResetMode.AutoReset, "yoruldum-fps-limiter-show"))
        {
            if (!isFirst)
            {
                AllowSetForegroundWindow(AnyProcess);
                if (!isTray) showRequest.Set();
                return;
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                Open(showRequest, isTray);
            }
            catch (Exception error)
            {
                ShowFatal(error);
            }
            finally
            {
                LimiterGroup.Close();
            }
        }
    }

    static void Open(EventWaitHandle showRequest, bool isTray)
    {
        MainForm form = new MainForm(new LimiterGroup(MainForm.SavePath), new Settings(MainForm.SettingsPath), isTray);
        RegisteredWaitHandle wait = ThreadPool.RegisterWaitForSingleObject(showRequest, delegate
        {
            try { form.BeginInvoke((Action)form.ShowWindow); }
            catch (InvalidOperationException) { }
        }, null, Timeout.Infinite, false);
        try { Application.Run(form); }
        finally { wait.Unregister(null); }
    }

    static void ShowFatal(Exception error)
    {
        string question = error.Message + "\n\n" + Lang.T("Bize iletmek için sistem bilgileri kopyalansın mı?", "Copy your system details so you can send them to us?");
        if (MessageBox.Show(question, Title, MessageBoxButtons.YesNo, MessageBoxIcon.Error) != DialogResult.Yes) return;
        try { Clipboard.SetText(Info.Report(Lang.T("Program açılamadı", "The program could not start"), error.Message)); }
        catch (ExternalException) { }
    }
}

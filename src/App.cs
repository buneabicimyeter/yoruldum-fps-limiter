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
[assembly: AssemblyVersion("1.2.0.0")]

public class MainForm : Form
{
    static readonly Color Background = ColorTranslator.FromHtml("#0b0b0d");
    static readonly Color Surface = ColorTranslator.FromHtml("#1b1b20");
    static readonly Color TextColor = ColorTranslator.FromHtml("#f5f5f7");
    static readonly Color Muted = ColorTranslator.FromHtml("#9a9aa3");
    static readonly Color Accent = ColorTranslator.FromHtml("#6d6bff");
    static readonly int[] Presets = { 30, 60, 120, 144 };

    public static readonly string SavePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "yoruldum-fps-limiter", "previous-settings.txt");

    readonly LimiterGroup limiters;
    readonly Label status = new Label();
    readonly NumericUpDown input = new NumericUpDown();
    readonly Button apply, remove;

    public MainForm(LimiterGroup limiters)
    {
        this.limiters = limiters;
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Text = Program.Title;
        using (Stream icon = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico")) Icon = new Icon(icon);
        Font = new Font("Segoe UI", 10);
        BackColor = Background;
        ForeColor = TextColor;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(320, 284);

        status.SetBounds(20, 18, 280, 24);
        status.Font = new Font("Segoe UI Semibold", 11);

        input.SetBounds(20, 54, 280, 40);
        input.Font = new Font("Segoe UI Semibold", 18);
        input.TextAlign = HorizontalAlignment.Center;
        input.BorderStyle = BorderStyle.FixedSingle;
        input.BackColor = Surface;
        input.ForeColor = TextColor;
        input.Minimum = limiters.Min;
        input.Maximum = limiters.Max;
        Controls.Add(status);
        Controls.Add(input);

        for (int i = 0; i < Presets.Length; i++)
        {
            int fps = Presets[i];
            Button preset = MakeButton(fps.ToString(), 20 + i * 72, 106, 64, 32, Surface);
            preset.Click += delegate { SetInput(fps); };
        }

        apply = MakeButton(Lang.T("Sınırla", "Apply limit"), 20, 154, 280, 38, Accent);
        remove = MakeButton(Lang.T("Sınırı kaldır", "Remove limit"), 20, 200, 280, 30, Background);
        remove.ForeColor = Muted;
        apply.Click += delegate { Run(delegate { limiters.Limit((int)input.Value); }); };
        remove.Click += delegate { Run(limiters.Remove); };
        Label note = new Label { ForeColor = Muted, Font = new Font("Segoe UI", 8.25f), TextAlign = ContentAlignment.MiddleCenter };
        note.SetBounds(20, 236, 280, 36);
        note.Text = limiters.Brands + Lang.T(" · oyun açıksa yeniden başlat", " · restart the game if it is open");
        if (limiters.Brands == "AMD") note.Text = "AMD";
        note.Text += "\n" + Lang.T("Program kapanınca sınır kalkar", "Closing the program removes the limit");
        Controls.Add(note);
        AcceptButton = apply;
        ResumeLayout(false);
        PerformLayout();

        int current = limiters.Current();
        SetInput(current != 0 ? current : 60);
        // Saved settings at startup mean the last run was killed before it could undo the limit.
        // A failure is not fatal: the status line still shows the limit and it can be removed by hand.
        try { limiters.Undo(); }
        catch (Exception) { }
        ShowState();
    }

    Button MakeButton(string text, int x, int y, int width, int height, Color color)
    {
        Button button = new Button { Text = text, BackColor = color, FlatStyle = FlatStyle.Flat };
        button.SetBounds(x, y, width, height);
        button.FlatAppearance.BorderSize = 0;
        Controls.Add(button);
        return button;
    }

    void SetInput(int fps)
    {
        input.Value = Math.Min(Math.Max(fps, limiters.Min), limiters.Max);
    }

    void ShowState()
    {
        int current = limiters.Current();
        status.Text = current != 0 ? Lang.T("Sınır açık: ", "Limit on: ") + current + " FPS" : Lang.T("Sınır kapalı", "Limit off");
        status.ForeColor = current != 0 ? TextColor : Muted;
        remove.Enabled = limiters.CanRemove();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        try
        {
            limiters.Undo();
        }
        catch (Exception error)
        {
            // A dialog would hold up Windows shutdown; the next start retries.
            if (e.CloseReason != CloseReason.WindowsShutDown)
                MessageBox.Show(this, error.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        base.OnFormClosed(e);
    }

    void Run(Action action)
    {
        try
        {
            action();
        }
        catch (Exception error)
        {
            MessageBox.Show(this, error.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        ShowState();
    }
}

public static class Program
{
    public const string Title = "Yoruldum FPS Limiter";

    [DllImport("user32.dll")]
    static extern bool ShowWindow(IntPtr window, int command);
    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr window);
    const int Restore = 9;

    static void ShowRunning()
    {
        Process self = Process.GetCurrentProcess();
        foreach (Process other in Process.GetProcessesByName(self.ProcessName))
        {
            if (other.Id == self.Id || other.MainWindowHandle == IntPtr.Zero) continue;
            ShowWindow(other.MainWindowHandle, Restore);
            SetForegroundWindow(other.MainWindowHandle);
        }
    }

    [STAThread]
    public static void Main()
    {
        bool isFirst;
        using (new Mutex(true, "yoruldum-fps-limiter", out isFirst))
        {
            if (!isFirst)
            {
                ShowRunning();
                return;
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                Application.Run(new MainForm(new LimiterGroup(MainForm.SavePath)));
            }
            catch (Exception error)
            {
                MessageBox.Show(error.Message, Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                LimiterGroup.Close();
            }
        }
    }
}

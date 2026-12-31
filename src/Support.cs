using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

public class Settings
{
    readonly string path;
    public int Fps = 60;
    public bool OnlyFiveM = true, Armed, TrayTipShown;

    public Settings(string path)
    {
        this.path = path;
        try
        {
            if (!File.Exists(path)) return;
            foreach (string line in File.ReadAllLines(path))
            {
                string[] parts = line.Split('=');
                if (parts.Length != 2) continue;
                int number;
                if (parts[0] == "fps" && int.TryParse(parts[1], out number)) Fps = number;
                if (parts[0] == "only-fivem") OnlyFiveM = parts[1] == "1";
                if (parts[0] == "armed") Armed = parts[1] == "1";
                if (parts[0] == "tray-tip-shown") TrayTipShown = parts[1] == "1";
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllLines(path, new[]
            {
                "fps=" + Fps,
                "only-fivem=" + (OnlyFiveM ? 1 : 0),
                "armed=" + (Armed ? 1 : 0),
                "tray-tip-shown=" + (TrayTipShown ? 1 : 0),
            });
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}

public static class Game
{
    public static bool IsRunning()
    {
        bool found = false;
        foreach (Process process in Process.GetProcesses())
        {
            using (process)
            {
                try { found |= IsFiveM(process.ProcessName); }
                catch (InvalidOperationException) { }
            }
        }
        return found;
    }

    static bool IsFiveM(string name)
    {
        return name.Equals("FiveM", StringComparison.OrdinalIgnoreCase)
            || name.StartsWith("FiveM_", StringComparison.OrdinalIgnoreCase) && name.EndsWith("GTAProcess", StringComparison.OrdinalIgnoreCase);
    }
}

public static class Autostart
{
    public const string Argument = "--tray";
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string Name = "Yoruldum FPS Limiter";

    static string Command
    {
        get { return "\"" + Application.ExecutablePath + "\" " + Argument; }
    }

    public static bool IsOn()
    {
        using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey))
            return key != null && key.GetValue(Name) != null;
    }

    public static void Set(bool on)
    {
        using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey))
        {
            if (on) key.SetValue(Name, Command);
            else key.DeleteValue(Name, false);
        }
    }
}

public static class Updates
{
    public const string Page = "https://github.com/buneabicimyeter/yoruldum-fps-limiter/releases/latest";
    const string Api = "https://api.github.com/repos/buneabicimyeter/yoruldum-fps-limiter/releases/latest";

    public static string FindNewer()
    {
        try
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(Api);
            request.UserAgent = "yoruldum-fps-limiter";
            request.Timeout = 10000;
            using (WebResponse response = request.GetResponse())
            using (StreamReader reader = new StreamReader(response.GetResponseStream()))
                return NewerThan(Info.Version, reader.ReadToEnd());
        }
        catch (Exception)
        {
            return null;
        }
    }

    public static string NewerThan(string current, string json)
    {
        Match match = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"v?(\\d+\\.\\d+\\.\\d+)\"");
        if (!match.Success) return null;
        return new Version(match.Groups[1].Value) > new Version(current) ? match.Groups[1].Value : null;
    }
}

public static class Info
{
    public static string Version
    {
        get { return Assembly.GetExecutingAssembly().GetName().Version.ToString(3); }
    }

    public static string Report(string state, string error)
    {
        StringBuilder text = new StringBuilder();
        text.AppendLine("Yoruldum FPS Limiter " + Version);
        text.AppendLine(Windows());
        foreach (string card in Cards()) text.AppendLine(card);
        text.AppendLine(Lang.T("Durum: ", "Status: ") + state);
        text.Append(Lang.T("Son hata: ", "Last error: ") + (error ?? Lang.T("yok", "none")));
        string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return profile.Length == 0 ? text.ToString() : text.ToString().Replace(profile, "%USERPROFILE%");
    }

    static string Windows()
    {
        using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
        {
            if (key == null) return "Windows";
            string build = key.GetValue("CurrentBuildNumber") as string;
            int number;
            int.TryParse(build, out number);
            return "Windows " + (number >= 22000 ? "11 " : "10 ") + key.GetValue("DisplayVersion") + " (" + build + ")";
        }
    }

    static List<string> Cards()
    {
        List<string> cards = new List<string>();
        using (RegistryKey root = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}"))
        {
            if (root == null) return cards;
            foreach (string name in root.GetSubKeyNames())
            {
                if (!Regex.IsMatch(name, "^\\d{4}$")) continue;
                using (RegistryKey card = root.OpenSubKey(name))
                    if (card != null && card.GetValue("DriverDesc") != null)
                        cards.Add(card.GetValue("DriverDesc") + " · " + card.GetValue("DriverVersion"));
            }
        }
        return cards;
    }
}

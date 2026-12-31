using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

public class DriverException : Exception
{
    public DriverException(string message) : base(message) { }
}

public abstract class Limiter
{
    public string Key, Brand;
    public int Min, Max;

    public abstract int Current();
    public abstract void Limit(int fps);

    public abstract string Save();
    public abstract string OffState();
    public abstract void Restore(string state);
}

public class LimiterGroup
{
    readonly List<Limiter> limiters = new List<Limiter>();
    readonly string savePath;
    public int Min = 0, Max = int.MaxValue;

    public LimiterGroup(string savePath)
    {
        this.savePath = savePath;
        List<string> errors = new List<string>();
        foreach (Func<List<Limiter>> open in new Func<List<Limiter>>[] { Amd.Open, Nvidia.Open, Intel.Open })
        {
            try { limiters.AddRange(open()); }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
            catch (DriverException error) { errors.Add(error.Message); }
        }
        if (limiters.Count == 0)
        {
            errors.Insert(0, Lang.T("FPS sınırını destekleyen bir ekran kartı bulunamadı. Ekran kartı sürücünüzü güncelleyip yeniden deneyin.",
                "No graphics card that supports an FPS limit was found. Update your graphics driver and try again."));
            throw new DriverException(string.Join("\n", errors));
        }
        foreach (Limiter limiter in limiters)
        {
            Min = Math.Max(Min, limiter.Min);
            Max = Math.Min(Max, limiter.Max);
        }
    }

    public static void Close()
    {
        Amd.Close();
        Nvidia.Close();
        Intel.Close();
    }

    public string Brands
    {
        get
        {
            List<string> brands = new List<string>();
            foreach (Limiter limiter in limiters)
                if (!brands.Contains(limiter.Brand)) brands.Add(limiter.Brand);
            return string.Join(" + ", brands);
        }
    }

    public int Current()
    {
        int fps = limiters[0].Current();
        foreach (Limiter limiter in limiters)
            if (limiter.Current() != fps) return 0;
        return fps;
    }

    public bool CanRemove()
    {
        if (File.Exists(savePath)) return true;
        foreach (Limiter limiter in limiters)
            if (limiter.Current() != 0) return true;
        return false;
    }

    public void Limit(int fps)
    {
        Dictionary<string, string> saved = ReadSaved();
        foreach (Limiter limiter in limiters)
            if (!saved.ContainsKey(limiter.Key)) saved[limiter.Key] = limiter.Save();
        WriteSaved(saved);
        ForEach(delegate(Limiter limiter) { limiter.Limit(fps); });
    }

    public void Remove()
    {
        Dictionary<string, string> saved = ReadSaved();
        try
        {
            ForEach(delegate(Limiter limiter)
            {
                string state;
                if (saved.TryGetValue(limiter.Key, out state)) limiter.Restore(state);
                else if (limiter.Current() != 0) limiter.Restore(limiter.OffState());
                saved.Remove(limiter.Key);
            });
        }
        finally
        {
            WriteSaved(saved);
        }
    }

    // Puts back only what this program changed; a limit the user set elsewhere is left alone.
    public void Undo()
    {
        if (File.Exists(savePath)) Remove();
    }

    void ForEach(Action<Limiter> action)
    {
        List<string> errors = new List<string>();
        foreach (Limiter limiter in limiters)
        {
            try { action(limiter); }
            catch (DriverException error) { errors.Add(limiter.Brand + ": " + error.Message); }
        }
        if (errors.Count > 0) throw new DriverException(string.Join("\n", errors));
    }

    Dictionary<string, string> ReadSaved()
    {
        Dictionary<string, string> saved = new Dictionary<string, string>();
        if (!File.Exists(savePath)) return saved;
        foreach (string line in File.ReadAllLines(savePath))
        {
            int split = line.IndexOf('=');
            if (split > 0) saved[line.Substring(0, split)] = line.Substring(split + 1);
        }
        return saved;
    }

    void WriteSaved(Dictionary<string, string> saved)
    {
        if (saved.Count == 0)
        {
            if (File.Exists(savePath)) File.Delete(savePath);
            return;
        }
        List<string> lines = new List<string>();
        foreach (KeyValuePair<string, string> entry in saved) lines.Add(entry.Key + "=" + entry.Value);
        Directory.CreateDirectory(Path.GetDirectoryName(savePath));
        File.WriteAllLines(savePath, lines);
    }
}

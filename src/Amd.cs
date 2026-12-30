using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

public class ChillState
{
    public bool Chill, AntiLag, Boost;
    public int Min, Max;

    public override string ToString()
    {
        return string.Join(" ", new object[] { Chill, Min, Max, AntiLag, Boost });
    }

    public static ChillState Parse(string text)
    {
        string[] parts = text.Trim().Split(' ');
        return new ChillState
        {
            Chill = bool.Parse(parts[0]), Min = int.Parse(parts[1]), Max = int.Parse(parts[2]),
            AntiLag = bool.Parse(parts[3]), Boost = bool.Parse(parts[4]),
        };
    }
}

public class Amd : Limiter
{
    [DllImport("amdadlx64.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern int ADLXQueryFullVersion(out ulong version);
    [DllImport("amdadlx64.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern int ADLXInitialize(ulong version, out IntPtr system);
    [DllImport("amdadlx64.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern int ADLXTerminate();

    delegate int GetPtr(IntPtr self, out IntPtr result);
    delegate int GetPtrFor(IntPtr self, IntPtr gpu, out IntPtr result);
    delegate int GetPtrAt(IntPtr self, uint index, out IntPtr result);
    delegate uint GetSize(IntPtr self);
    delegate int GetBool(IntPtr self, out byte value);
    delegate int SetBool(IntPtr self, byte value);
    delegate int GetInt(IntPtr self, out int value);
    delegate int SetInt(IntPtr self, int value);
    delegate int GetRange(IntPtr self, out IntRange range);
    delegate int ReleaseFn(IntPtr self);

    [StructLayout(LayoutKind.Sequential)]
    struct IntRange { public int Min, Max, Step; }

    const int Release = 1;
    const int SystemGetGpus = 1, SystemGet3D = 7;
    const int ListSize = 3, ListAt = 11;
    const int SettingsGetAntiLag = 3, SettingsGetChill = 4, SettingsGetBoost = 5;
    const int Supported = 3, Enabled = 4;
    const int ChillRange = 5, ChillGetMin = 6, ChillGetMax = 7, ChillSetEnabled = 8, ChillSetMin = 9, ChillSetMax = 10;
    const int AntiLagSetEnabled = 5, BoostSetEnabled = 7;

    IntPtr chill, antiLag, boost;
    static bool isOpen;

    static T Fn<T>(IntPtr self, int slot)
    {
        IntPtr table = Marshal.ReadIntPtr(self);
        return (T)(object)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(table, slot * IntPtr.Size), typeof(T));
    }

    static void Check(int result, string step)
    {
        if (result < 0 || result > 2) throw new DriverException(step + " (ADLX " + result + ")");
    }

    static void Free(IntPtr item)
    {
        if (item != IntPtr.Zero) Fn<ReleaseFn>(item, Release)(item);
    }

    public static List<Limiter> Open()
    {
        List<Limiter> found = new List<Limiter>();
        IntPtr system, gpus, settings;
        ulong version;
        if (ADLXQueryFullVersion(out version) != 0 || ADLXInitialize(version, out system) != 0) return found;
        isOpen = true;

        Check(Fn<GetPtr>(system, SystemGetGpus)(system, out gpus), Lang.T("Ekran kartı okunamadı", "Could not read the graphics card"));
        Check(Fn<GetPtr>(system, SystemGet3D)(system, out settings), Lang.T("Grafik ayarları okunamadı", "Could not read the graphics settings"));

        uint count = Fn<GetSize>(gpus, ListSize)(gpus);
        for (uint i = 0; i < count; i++)
        {
            IntPtr gpu;
            if (Fn<GetPtrAt>(gpus, ListAt)(gpus, i, out gpu) != 0) continue;
            IntPtr chill = GetFeature(settings, SettingsGetChill, gpu);
            if (chill != IntPtr.Zero)
            {
                Amd limiter = new Amd
                {
                    Key = "amd" + i, Brand = "AMD", chill = chill,
                    antiLag = GetFeature(settings, SettingsGetAntiLag, gpu),
                    boost = GetFeature(settings, SettingsGetBoost, gpu),
                };
                IntRange range;
                Check(Fn<GetRange>(chill, ChillRange)(chill, out range), Lang.T("FPS aralığı okunamadı", "Could not read the FPS range"));
                limiter.Min = range.Min;
                limiter.Max = range.Max;
                found.Add(limiter);
            }
            Free(gpu);
        }
        Free(settings);
        Free(gpus);
        return found;
    }

    public static void Close()
    {
        if (isOpen) ADLXTerminate();
        isOpen = false;
    }

    static IntPtr GetFeature(IntPtr settings, int slot, IntPtr gpu)
    {
        IntPtr item;
        byte supported;
        if (Fn<GetPtrFor>(settings, slot)(settings, gpu, out item) != 0) return IntPtr.Zero;
        if (Fn<GetBool>(item, Supported)(item, out supported) == 0 && supported != 0) return item;
        Free(item);
        return IntPtr.Zero;
    }

    static bool IsOn(IntPtr item)
    {
        byte enabled;
        if (item == IntPtr.Zero) return false;
        Check(Fn<GetBool>(item, Enabled)(item, out enabled), Lang.T("Ayar okunamadı", "Could not read a setting"));
        return enabled != 0;
    }

    public override int Current()
    {
        ChillState now = Read();
        return now.Chill && now.Min == now.Max ? now.Max : 0;
    }

    public override string Save()
    {
        return Read().ToString();
    }

    public override string OffState()
    {
        ChillState state = Read();
        state.Chill = false;
        return state.ToString();
    }

    ChillState Read()
    {
        ChillState state = new ChillState { Chill = IsOn(chill), AntiLag = IsOn(antiLag), Boost = IsOn(boost) };
        Check(Fn<GetInt>(chill, ChillGetMin)(chill, out state.Min), Lang.T("Sınır okunamadı", "Could not read the limit"));
        Check(Fn<GetInt>(chill, ChillGetMax)(chill, out state.Max), Lang.T("Sınır okunamadı", "Could not read the limit"));
        return state;
    }

    void SetRange(int min, int max)
    {
        if (max >= Read().Min)
        {
            Check(Fn<SetInt>(chill, ChillSetMax)(chill, max), Lang.T("Sınır ayarlanamadı", "Could not set the limit"));
            Check(Fn<SetInt>(chill, ChillSetMin)(chill, min), Lang.T("Sınır ayarlanamadı", "Could not set the limit"));
        }
        else
        {
            Check(Fn<SetInt>(chill, ChillSetMin)(chill, min), Lang.T("Sınır ayarlanamadı", "Could not set the limit"));
            Check(Fn<SetInt>(chill, ChillSetMax)(chill, max), Lang.T("Sınır ayarlanamadı", "Could not set the limit"));
        }
    }

    public override void Limit(int fps)
    {
        Check(Fn<SetBool>(chill, ChillSetEnabled)(chill, 1), Lang.T("Sınır açılamadı", "Could not turn on the limit"));
        SetRange(fps, fps);
        ChillState now = Read();
        if (!now.Chill || now.Min != fps || now.Max != fps) throw new DriverException(Lang.T("Sürücü sınırı kabul etmedi.", "The driver did not accept the limit."));
    }

    public override void Restore(string state)
    {
        ChillState old = ChillState.Parse(state);
        Check(Fn<SetBool>(chill, ChillSetEnabled)(chill, 1), Lang.T("Eski ayar yüklenemedi", "Could not restore the old settings"));
        SetRange(old.Min, old.Max);
        if (!old.Chill) Check(Fn<SetBool>(chill, ChillSetEnabled)(chill, 0), Lang.T("Sınır kapatılamadı", "Could not turn off the limit"));
        if (old.AntiLag && antiLag != IntPtr.Zero) Check(Fn<SetBool>(antiLag, AntiLagSetEnabled)(antiLag, 1), Lang.T("Anti-Lag geri açılamadı", "Could not turn Anti-Lag back on"));
        if (old.Boost && boost != IntPtr.Zero) Check(Fn<SetBool>(boost, BoostSetEnabled)(boost, 1), Lang.T("Boost geri açılamadı", "Could not turn Boost back on"));
        if (Read().ToString() != old.ToString()) throw new DriverException(Lang.T("Eski ayarlar tam yüklenemedi.", "The old settings were not fully restored."));
    }
}

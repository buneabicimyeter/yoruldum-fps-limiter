using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

public class Intel : Limiter
{
    [StructLayout(LayoutKind.Sequential)]
    struct InitArgs
    {
        public uint Size;
        public byte Version;
        public uint AppVersion, Flags, SupportedVersion;
        public Guid ApplicationId;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct FeatureCaps
    {
        public uint Size;
        public byte Version;
        public uint Count;
        public IntPtr Details;
    }

    [StructLayout(LayoutKind.Explicit, Size = 72)]
    struct FeatureDetails
    {
        [FieldOffset(0)] public int Feature;
        [FieldOffset(4)] public int ValueType;
        [FieldOffset(12)] public int Min;
        [FieldOffset(16)] public int Max;
    }

    [StructLayout(LayoutKind.Explicit, Size = 56)]
    struct FeatureValue
    {
        [FieldOffset(0)] public uint Size;
        [FieldOffset(4)] public byte Version;
        [FieldOffset(8)] public int Feature;
        [FieldOffset(16)] public IntPtr ApplicationName;
        [FieldOffset(24)] public byte ApplicationNameLength;
        [FieldOffset(25)] public byte IsSet;
        [FieldOffset(28)] public int ValueType;
        [FieldOffset(32)] public byte Enable;
        [FieldOffset(36)] public int Value;
        [FieldOffset(40)] public int CustomSize;
        [FieldOffset(48)] public IntPtr Custom;
    }

    [DllImport("ControlLib.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern uint ctlInit(ref InitArgs args, out IntPtr api);
    [DllImport("ControlLib.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern uint ctlClose(IntPtr api);
    [DllImport("ControlLib.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern uint ctlEnumerateDevices(IntPtr api, ref uint count, [In, Out] IntPtr[] devices);
    [DllImport("ControlLib.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern uint ctlGetSupported3DCapabilities(IntPtr device, ref FeatureCaps caps);
    [DllImport("ControlLib.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern uint ctlGetSet3DFeature(IntPtr device, ref FeatureValue value);

    const int FrameLimit = 2, TypeInt = 2, TypeUInt = 3;
    const uint ApiVersion = 1 << 16 | 1;
    const uint NoPermission = 0x40000006;

    static IntPtr api;
    IntPtr device;
    int valueType;

    static void Check(uint result)
    {
        if (result < 0xFFFF) return;
        if (result == NoPermission)
            throw new DriverException(Lang.T("Sürücü izin vermedi. Programı yönetici olarak çalıştırın.", "The driver denied access. Run the program as administrator."));
        throw new DriverException(Lang.T("Sürücü ayarı yapılamadı", "The driver setting failed") + " (IGCL 0x" + result.ToString("X8") + ")");
    }

    public static List<Limiter> Open()
    {
        List<Limiter> found = new List<Limiter>();
        InitArgs args = new InitArgs { AppVersion = ApiVersion };
        args.Size = (uint)Marshal.SizeOf(args);
        if (ctlInit(ref args, out api) >= 0xFFFF)
        {
            api = IntPtr.Zero;
            return found;
        }

        uint count = 0;
        if (ctlEnumerateDevices(api, ref count, null) >= 0xFFFF || count == 0) return found;
        IntPtr[] devices = new IntPtr[count];
        Check(ctlEnumerateDevices(api, ref count, devices));
        for (int i = 0; i < count; i++)
        {
            FeatureDetails details;
            if (!FindFrameLimit(devices[i], out details)) continue;
            found.Add(new Intel
            {
                Key = "intel" + i, Brand = "Intel", device = devices[i], valueType = details.ValueType,
                Min = details.Min, Max = details.Max,
            });
        }
        return found;
    }

    public static void Close()
    {
        if (api != IntPtr.Zero) ctlClose(api);
        api = IntPtr.Zero;
    }

    static bool FindFrameLimit(IntPtr device, out FeatureDetails details)
    {
        details = new FeatureDetails();
        FeatureCaps caps = new FeatureCaps();
        caps.Size = (uint)Marshal.SizeOf(caps);
        if (ctlGetSupported3DCapabilities(device, ref caps) >= 0xFFFF || caps.Count == 0) return false;

        int size = Marshal.SizeOf(typeof(FeatureDetails));
        int bytes = size * (int)caps.Count;
        caps.Details = Marshal.AllocHGlobal(bytes);
        try
        {
            Marshal.Copy(new byte[bytes], 0, caps.Details, bytes);
            if (ctlGetSupported3DCapabilities(device, ref caps) >= 0xFFFF) return false;
            for (int i = 0; i < caps.Count && i < bytes / size; i++)
            {
                details = (FeatureDetails)Marshal.PtrToStructure(IntPtr.Add(caps.Details, i * size), typeof(FeatureDetails));
                bool isInteger = details.ValueType == TypeInt || details.ValueType == TypeUInt;
                if (details.Feature == FrameLimit && isInteger && details.Max > 0) return true;
            }
            return false;
        }
        finally
        {
            Marshal.FreeHGlobal(caps.Details);
        }
    }

    FeatureValue NewValue()
    {
        FeatureValue value = new FeatureValue { Feature = FrameLimit, ValueType = valueType };
        value.Size = (uint)Marshal.SizeOf(value);
        return value;
    }

    FeatureValue Read()
    {
        FeatureValue value = NewValue();
        Check(ctlGetSet3DFeature(device, ref value));
        return value;
    }

    public override int Current()
    {
        FeatureValue now = Read();
        return now.Enable != 0 ? now.Value : 0;
    }

    public override string Save()
    {
        FeatureValue now = Read();
        return (now.Enable != 0 ? "on " : "off ") + now.Value;
    }

    public override string OffState()
    {
        return "off " + Read().Value;
    }

    public override void Limit(int fps)
    {
        Restore("on " + fps);
    }

    public override void Restore(string state)
    {
        string[] parts = state.Split(' ');
        FeatureValue value = NewValue();
        value.IsSet = 1;
        value.Enable = (byte)(parts[0] == "on" ? 1 : 0);
        value.Value = Math.Min(Math.Max(int.Parse(parts[1]), Min), Max);
        Check(ctlGetSet3DFeature(device, ref value));
        if (Current() != (value.Enable != 0 ? value.Value : 0))
            throw new DriverException(Lang.T("Sürücü ayarı kabul etmedi.", "The driver did not accept the setting."));
    }
}

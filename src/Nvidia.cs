using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

public class Nvidia : Limiter
{
    [DllImport("nvapi64.dll", EntryPoint = "nvapi_QueryInterface", CallingConvention = CallingConvention.Cdecl)]
    static extern IntPtr QueryInterface(uint id);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    delegate int Call();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    delegate int CallOut(out IntPtr session);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    delegate int CallSession(IntPtr session);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    delegate int CallProfile(IntPtr session, out IntPtr profile);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    delegate int CallGet(IntPtr session, IntPtr profile, uint id, IntPtr setting);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    delegate int CallSet(IntPtr session, IntPtr profile, IntPtr setting);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    delegate int CallDelete(IntPtr session, IntPtr profile, uint id);

    const uint IdInitialize = 0x0150e828, IdUnload = 0xd22bdd7e;
    const uint IdCreateSession = 0x0694d52e, IdDestroySession = 0xdad9cff8, IdLoad = 0x375dbd6b, IdSave = 0xfcbc7e14;
    const uint IdGlobalProfile = 0x617bff9f, IdSet = 0x577dd202, IdGet = 0x73bf8338, IdDelete = 0xe4a26362;
    const uint FrameLimit = 0x10835002;
    const int NoPrivilege = -137, SettingNotFound = -160;

    const int SettingSize = 12320;
    const int OffsetId = 4100, OffsetType = 4104, OffsetLocation = 4108, OffsetIsPredefined = 4112, OffsetValue = 8220;

    const string Unset = "unset";
    static bool isOpen;

    static T Fn<T>(uint id)
    {
        IntPtr pointer = QueryInterface(id);
        if (pointer == IntPtr.Zero) throw new DriverException(Lang.T("NVIDIA sürücüsü çok eski.", "The NVIDIA driver is too old."));
        return (T)(object)Marshal.GetDelegateForFunctionPointer(pointer, typeof(T));
    }

    static void Check(int result)
    {
        if (result == 0) return;
        if (result == NoPrivilege)
            throw new DriverException(Lang.T("Sürücü izin vermedi. Programı yönetici olarak çalıştırın.", "The driver denied access. Run the program as administrator."));
        throw new DriverException(Lang.T("Sürücü ayarı yapılamadı", "The driver setting failed") + " (NVAPI " + result + ")");
    }

    public static List<Limiter> Open()
    {
        List<Limiter> found = new List<Limiter>();
        if (Fn<Call>(IdInitialize)() != 0) return found;
        isOpen = true;
        Nvidia limiter = new Nvidia { Key = "nvidia", Brand = "NVIDIA", Min = 20, Max = 1000 };
        limiter.Current();
        found.Add(limiter);
        return found;
    }

    public static void Close()
    {
        if (isOpen) Fn<Call>(IdUnload)();
        isOpen = false;
    }

    static void InProfile(Action<IntPtr, IntPtr> action)
    {
        IntPtr session, profile;
        Check(Fn<CallOut>(IdCreateSession)(out session));
        try
        {
            Check(Fn<CallSession>(IdLoad)(session));
            Check(Fn<CallProfile>(IdGlobalProfile)(session, out profile));
            action(session, profile);
        }
        finally
        {
            Fn<CallSession>(IdDestroySession)(session);
        }
    }

    static IntPtr NewSetting()
    {
        IntPtr setting = Marshal.AllocHGlobal(SettingSize);
        Marshal.Copy(new byte[SettingSize], 0, setting, SettingSize);
        Marshal.WriteInt32(setting, SettingSize | 1 << 16);
        return setting;
    }

    public override string Save()
    {
        string state = Unset;
        InProfile(delegate(IntPtr session, IntPtr profile)
        {
            IntPtr setting = NewSetting();
            try
            {
                int result = Fn<CallGet>(IdGet)(session, profile, FrameLimit, setting);
                if (result == SettingNotFound) return;
                Check(result);
                bool isOwn = Marshal.ReadInt32(setting, OffsetLocation) == 0 && Marshal.ReadInt32(setting, OffsetIsPredefined) == 0;
                if (isOwn) state = Marshal.ReadInt32(setting, OffsetValue).ToString();
            }
            finally
            {
                Marshal.FreeHGlobal(setting);
            }
        });
        return state;
    }

    public override string OffState()
    {
        return Unset;
    }

    public override int Current()
    {
        string state = Save();
        return state == Unset ? 0 : int.Parse(state);
    }

    public override void Limit(int fps)
    {
        Restore(fps.ToString());
    }

    public override void Restore(string state)
    {
        InProfile(delegate(IntPtr session, IntPtr profile)
        {
            if (state == Unset)
            {
                int result = Fn<CallDelete>(IdDelete)(session, profile, FrameLimit);
                if (result != SettingNotFound) Check(result);
            }
            else
            {
                IntPtr setting = NewSetting();
                try
                {
                    Marshal.WriteInt32(setting, OffsetId, (int)FrameLimit);
                    Marshal.WriteInt32(setting, OffsetType, 0);
                    Marshal.WriteInt32(setting, OffsetValue, int.Parse(state));
                    Check(Fn<CallSet>(IdSet)(session, profile, setting));
                }
                finally
                {
                    Marshal.FreeHGlobal(setting);
                }
            }
            Check(Fn<CallSession>(IdSave)(session));
        });
        if (Save() != state) throw new DriverException(Lang.T("Sürücü ayarı kabul etmedi.", "The driver did not accept the setting."));
    }
}

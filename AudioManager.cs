using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Automute
{
    public class AudioSessionInfo
    {
        public int ProcessId { get; }
        public string ProcessName { get; }
        public string DisplayName { get; }

        public AudioSessionInfo(int processId, string processName, string displayName)
        {
            ProcessId = processId;
            ProcessName = processName;
            DisplayName = displayName;
        }
    }

    public static class AudioManager
    {
        [ComImport]
        [Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumerator { }

        [ComImport]
        [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            int EnumAudioEndpoints(int dataFlow, int stateMask, out IMMDeviceCollection devices);
            int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice device);
        }

        [ComImport]
        [Guid("D666063F-1587-4E43-81F1-B948E807363F")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
        }

        [ComImport]
        [Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceCollection
        {
            int GetCount(out int count);
            int Item(int index, out IMMDevice device);
        }

        [ComImport]
        [Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionManager2
        {
            int NotImpl1();
            int NotImpl2();
            int GetSessionEnumerator(out IAudioSessionEnumerator sessionEnum);
        }

        [ComImport]
        [Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionEnumerator
        {
            int GetCount(out int count);
            int GetSession(int index, out IAudioSessionControl session);
        }

        [ComImport]
        [Guid("F4B1A599-7266-4319-A8CA-E70ACB11E8CD")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionControl
        {
            int NotImpl1();
            int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string name);
        }

        [ComImport]
        [Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioSessionControl2
        {
            int GetState(out int state);
            int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string name);
            int SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string name, ref Guid eventContext);
            int GetIconPath([MarshalAs(UnmanagedType.LPWStr)] out string path);
            int SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string path, ref Guid eventContext);
            int GetGroupingParam(out Guid groupingParam);
            int SetGroupingParam(ref Guid groupingParam, ref Guid eventContext);
            int RegisterAudioSessionNotification(IntPtr client);
            int UnregisterAudioSessionNotification(IntPtr client);
            int GetSessionIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string id);
            int GetSessionInstanceIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string id);
            int GetProcessId(out int processId);
            int IsSystemSoundsSession();
            int SetDuckingPreference(bool optOut);
        }

        [ComImport]
        [Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ISimpleAudioVolume
        {
            int SetMasterVolume(float level, ref Guid eventContext);
            int GetMasterVolume(out float level);
            int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid eventContext);
            int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
        }

        private static readonly Guid IID_IAudioSessionManager2 = new Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F");

        private static IAudioSessionManager2 GetSessionManager()
        {
            var enumerator = (IMMDeviceEnumerator)new MMDeviceEnumerator();
            enumerator.GetDefaultAudioEndpoint(0, 0, out var device);
            var iid = IID_IAudioSessionManager2;
            device.Activate(ref iid, 0x17, IntPtr.Zero, out var obj);
            return obj as IAudioSessionManager2;
        }

        public static List<AudioSessionInfo> GetAudioSessions()
        {
            var results = new List<AudioSessionInfo>();
            var seen = new HashSet<int>();
            var mgr = GetSessionManager();
            if (mgr == null) return results;

            mgr.GetSessionEnumerator(out var sessionEnum);
            sessionEnum.GetCount(out int count);

            for (int i = 0; i < count; i++)
            {
                try
                {
                    sessionEnum.GetSession(i, out var ctl);
                    var ctl2 = (IAudioSessionControl2)ctl;
                    ctl2.GetProcessId(out int pid);
                    if (pid == 0 || !seen.Add(pid)) continue;

                    var proc = Process.GetProcessById(pid);
                    results.Add(new AudioSessionInfo(pid, proc.ProcessName, proc.ProcessName));
                }
                catch { }
            }
            return results;
        }

        public static void SetMuteByProcessId(int processId, bool mute)
        {
            var mgr = GetSessionManager();
            if (mgr == null) return;

            mgr.GetSessionEnumerator(out var sessionEnum);
            sessionEnum.GetCount(out int count);

            var ctx = Guid.Empty;
            for (int i = 0; i < count; i++)
            {
                try
                {
                    sessionEnum.GetSession(i, out var ctl);
                    var ctl2 = (IAudioSessionControl2)ctl;
                    ctl2.GetProcessId(out int pid);
                    if (pid == processId)
                    {
                        var vol = (ISimpleAudioVolume)ctl;
                        vol.SetMute(mute, ref ctx);
                    }
                }
                catch { }
            }
        }

        public static void MuteAllExcept(HashSet<int> excludePids, out List<int> mutedPids)
        {
            mutedPids = new List<int>();
            var mgr = GetSessionManager();
            if (mgr == null) return;

            mgr.GetSessionEnumerator(out var sessionEnum);
            sessionEnum.GetCount(out int count);

            var ctx = Guid.Empty;
            for (int i = 0; i < count; i++)
            {
                try
                {
                    sessionEnum.GetSession(i, out var ctl);
                    var ctl2 = (IAudioSessionControl2)ctl;
                    ctl2.GetProcessId(out int pid);
                    if (pid == 0 || excludePids.Contains(pid)) continue;

                    var vol = (ISimpleAudioVolume)ctl;
                    vol.GetMute(out bool alreadyMuted);
                    if (!alreadyMuted)
                    {
                        vol.SetMute(true, ref ctx);
                        mutedPids.Add(pid);
                    }
                }
                catch { }
            }
        }

        public static void UnmuteByPids(List<int> pids)
        {
            var mgr = GetSessionManager();
            if (mgr == null) return;

            mgr.GetSessionEnumerator(out var sessionEnum);
            sessionEnum.GetCount(out int count);

            var pidSet = new HashSet<int>(pids);
            var ctx = Guid.Empty;
            for (int i = 0; i < count; i++)
            {
                try
                {
                    sessionEnum.GetSession(i, out var ctl);
                    var ctl2 = (IAudioSessionControl2)ctl;
                    ctl2.GetProcessId(out int pid);
                    if (pidSet.Contains(pid))
                    {
                        var vol = (ISimpleAudioVolume)ctl;
                        vol.SetMute(false, ref ctx);
                    }
                }
                catch { }
            }
        }
    }
}

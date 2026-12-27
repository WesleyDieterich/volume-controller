using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace VolumeController
{
    public sealed class CoreAudioVolumeService : IDisposable
    {
        private const uint ClsCtxAll = 0x17;

        private readonly object _syncRoot = new object();
        private readonly Guid _appEventContext = Guid.NewGuid();
        private readonly VolumeCallback _volumeCallback;
        private readonly DeviceNotificationClient _deviceNotificationClient;

        private IMMDeviceEnumerator _deviceEnumerator;
        private IMMDevice _currentDevice;
        private IAudioEndpointVolume _endpointVolume;
        private bool _disposed;

        public event Action<int, bool> VolumeChanged;
        public event Action AudioDeviceChanged;

        public CoreAudioVolumeService()
        {
            _volumeCallback = new VolumeCallback(OnEndpointVolumeNotified);
            _deviceNotificationClient = new DeviceNotificationClient(OnDefaultAudioDeviceChanged);
            Initialize();
        }

        private void Initialize()
        {
            lock (_syncRoot)
            {
                try
                {
                    _deviceEnumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
                    _deviceEnumerator.RegisterEndpointNotificationCallback(_deviceNotificationClient);
                    AttachDefaultEndpointLocked();
                }
                catch
                {
                    // Sem dispositivo de audio disponivel no momento.
                }
            }
        }

        public int? GetMasterVolumePercent()
        {
            lock (_syncRoot)
            {
                if (_disposed)
                {
                    return null;
                }

                if (_endpointVolume == null)
                {
                    AttachDefaultEndpointLocked();
                }

                if (_endpointVolume == null)
                {
                    return null;
                }

                try
                {
                    float scalar;
                    int hr = _endpointVolume.GetMasterVolumeLevelScalar(out scalar);
                    if (hr == 0)
                    {
                        return ScalarToPercent(scalar);
                    }
                }
                catch
                {
                    DetachEndpointLocked();
                }

                return null;
            }
        }

        public bool SetMasterVolumePercent(int percent)
        {
            int clamped = AppSettings.Clamp(percent, 0, 100);
            float scalar = clamped / 100f;

            lock (_syncRoot)
            {
                if (_disposed)
                {
                    return false;
                }

                if (_endpointVolume == null)
                {
                    AttachDefaultEndpointLocked();
                }

                if (_endpointVolume == null)
                {
                    return false;
                }

                try
                {
                    Guid context = _appEventContext;
                    int hr = _endpointVolume.SetMasterVolumeLevelScalar(scalar, ref context);
                    return hr == 0;
                }
                catch
                {
                    DetachEndpointLocked();
                    return false;
                }
            }
        }

        public void RefreshDevice()
        {
            lock (_syncRoot)
            {
                if (_disposed)
                {
                    return;
                }

                AttachDefaultEndpointLocked();
            }
        }

        private void AttachDefaultEndpointLocked()
        {
            DetachEndpointLocked();

            if (_deviceEnumerator == null)
            {
                return;
            }

            try
            {
                IMMDevice device;
                int hr = _deviceEnumerator.GetDefaultAudioEndpoint(EDataFlow.Render, ERole.Multimedia, out device);
                if (hr != 0 || device == null)
                {
                    return;
                }

                Guid iidAudioEndpointVolume = typeof(IAudioEndpointVolume).GUID;
                object obj;
                hr = device.Activate(ref iidAudioEndpointVolume, ClsCtxAll, IntPtr.Zero, out obj);
                IAudioEndpointVolume endpointVolume = obj as IAudioEndpointVolume;
                if (hr != 0 || endpointVolume == null)
                {
                    Marshal.ReleaseComObject(device);
                    return;
                }

                _currentDevice = device;
                _endpointVolume = endpointVolume;
                _endpointVolume.RegisterControlChangeNotify(_volumeCallback);
            }
            catch
            {
                DetachEndpointLocked();
            }
        }

        private void DetachEndpointLocked()
        {
            if (_endpointVolume != null)
            {
                try
                {
                    _endpointVolume.UnregisterControlChangeNotify(_volumeCallback);
                }
                catch
                {
                }

                try
                {
                    Marshal.ReleaseComObject(_endpointVolume);
                }
                catch
                {
                }

                _endpointVolume = null;
            }

            if (_currentDevice != null)
            {
                try
                {
                    Marshal.ReleaseComObject(_currentDevice);
                }
                catch
                {
                }

                _currentDevice = null;
            }
        }

        private void OnEndpointVolumeNotified(Guid eventContext, float masterVolumeScalar)
        {
            if (_disposed)
            {
                return;
            }

            bool isSelfChange = eventContext == _appEventContext;
            int percent = ScalarToPercent(masterVolumeScalar);

            ThreadPool.QueueUserWorkItem(delegate
            {
                if (!_disposed)
                {
                    Action<int, bool> handler = VolumeChanged;
                    if (handler != null)
                    {
                        handler(percent, isSelfChange);
                    }
                }
            });
        }

        private void OnDefaultAudioDeviceChanged(EDataFlow flow, ERole role)
        {
            if (_disposed || flow != EDataFlow.Render || role != ERole.Multimedia)
            {
                return;
            }

            ThreadPool.QueueUserWorkItem(delegate
            {
                if (_disposed)
                {
                    return;
                }

                RefreshDevice();
                Action handler = AudioDeviceChanged;
                if (handler != null)
                {
                    handler();
                }
            });
        }

        private static int ScalarToPercent(float scalar)
        {
            int rounded = (int)Math.Round(scalar * 100f, MidpointRounding.AwayFromZero);
            return AppSettings.Clamp(rounded, 0, 100);
        }

        public void Dispose()
        {
            lock (_syncRoot)
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
                DetachEndpointLocked();

                if (_deviceEnumerator != null)
                {
                    try
                    {
                        _deviceEnumerator.UnregisterEndpointNotificationCallback(_deviceNotificationClient);
                    }
                    catch
                    {
                    }

                    try
                    {
                        Marshal.ReleaseComObject(_deviceEnumerator);
                    }
                    catch
                    {
                    }

                    _deviceEnumerator = null;
                }
            }
        }

        private sealed class VolumeCallback : IAudioEndpointVolumeCallback
        {
            private readonly Action<Guid, float> _onNotified;

            public VolumeCallback(Action<Guid, float> onNotified)
            {
                _onNotified = onNotified;
            }

            public int OnNotify(IntPtr pNotify)
            {
                if (pNotify != IntPtr.Zero)
                {
                    AudioVolumeNotificationData data =
                        (AudioVolumeNotificationData)Marshal.PtrToStructure(pNotify, typeof(AudioVolumeNotificationData));
                    _onNotified(data.EventContext, data.MasterVolume);
                }

                return 0;
            }
        }

        private sealed class DeviceNotificationClient : IMMNotificationClient
        {
            private readonly Action<EDataFlow, ERole> _onDefaultChanged;

            public DeviceNotificationClient(Action<EDataFlow, ERole> onDefaultChanged)
            {
                _onDefaultChanged = onDefaultChanged;
            }

            public void OnDeviceStateChanged(string deviceId, uint newState) { }
            public void OnDeviceAdded(string pwstrDeviceId) { }
            public void OnDeviceRemoved(string deviceId) { }

            public void OnDefaultDeviceChanged(EDataFlow flow, ERole role, string defaultDeviceId)
            {
                _onDefaultChanged(flow, role);
            }

            public void OnPropertyValueChanged(string pwstrDeviceId, PropertyKey key) { }
        }

        private enum EDataFlow
        {
            Render = 0,
            Capture = 1,
            All = 2
        }

        private enum ERole
        {
            Console = 0,
            Multimedia = 1,
            Communications = 2
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PropertyKey
        {
            public Guid FormatId;
            public uint PropertyId;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct AudioVolumeNotificationData
        {
            public Guid EventContext;
            public int Muted;
            public float MasterVolume;
            public uint Channels;
        }

        [ComImport]
        [Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumeratorComObject
        {
        }

        [ComImport]
        [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            [PreserveSig]
            int EnumAudioEndpoints(EDataFlow dataFlow, uint dwStateMask, out IntPtr ppDevices);

            [PreserveSig]
            int GetDefaultAudioEndpoint(EDataFlow dataFlow, ERole role, out IMMDevice ppEndpoint);

            [PreserveSig]
            int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string pwstrId, out IMMDevice ppDevice);

            [PreserveSig]
            int RegisterEndpointNotificationCallback(IMMNotificationClient pClient);

            [PreserveSig]
            int UnregisterEndpointNotificationCallback(IMMNotificationClient pClient);
        }

        [ComImport]
        [Guid("7991EEC9-7E89-4D85-8390-6C703CEC60C0")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMNotificationClient
        {
            void OnDeviceStateChanged([MarshalAs(UnmanagedType.LPWStr)] string deviceId, uint newState);
            void OnDeviceAdded([MarshalAs(UnmanagedType.LPWStr)] string pwstrDeviceId);
            void OnDeviceRemoved([MarshalAs(UnmanagedType.LPWStr)] string deviceId);
            void OnDefaultDeviceChanged(EDataFlow flow, ERole role, [MarshalAs(UnmanagedType.LPWStr)] string defaultDeviceId);
            void OnPropertyValueChanged([MarshalAs(UnmanagedType.LPWStr)] string pwstrDeviceId, PropertyKey key);
        }

        [ComImport]
        [Guid("D666063F-1587-4E43-81F1-B948E807363F")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            [PreserveSig]
            int Activate(
                ref Guid iid,
                uint dwClsCtx,
                IntPtr pActivationParams,
                [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);

            [PreserveSig]
            int OpenPropertyStore(uint stgmAccess, out IntPtr ppProperties);

            [PreserveSig]
            int GetId([MarshalAs(UnmanagedType.LPWStr)] out string ppstrId);

            [PreserveSig]
            int GetState(out uint pdwState);
        }

        [ComImport]
        [Guid("5CDF2C82-841E-4546-9722-0CF74078229A")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioEndpointVolume
        {
            [PreserveSig]
            int RegisterControlChangeNotify(IAudioEndpointVolumeCallback pNotify);

            [PreserveSig]
            int UnregisterControlChangeNotify(IAudioEndpointVolumeCallback pNotify);

            [PreserveSig]
            int GetChannelCount(out uint pnChannelCount);

            [PreserveSig]
            int SetMasterVolumeLevel(float fLevelDB, ref Guid pguidEventContext);

            [PreserveSig]
            int SetMasterVolumeLevelScalar(float fLevel, ref Guid pguidEventContext);

            [PreserveSig]
            int GetMasterVolumeLevel(out float pfLevelDB);

            [PreserveSig]
            int GetMasterVolumeLevelScalar(out float pfLevel);

            [PreserveSig]
            int SetChannelVolumeLevel(uint nChannel, float fLevelDB, ref Guid pguidEventContext);

            [PreserveSig]
            int SetChannelVolumeLevelScalar(uint nChannel, float fLevel, ref Guid pguidEventContext);

            [PreserveSig]
            int GetChannelVolumeLevel(uint nChannel, out float pfLevelDB);

            [PreserveSig]
            int GetChannelVolumeLevelScalar(uint nChannel, out float pfLevel);

            [PreserveSig]
            int SetMute([MarshalAs(UnmanagedType.Bool)] bool bMute, ref Guid pguidEventContext);

            [PreserveSig]
            int GetMute([MarshalAs(UnmanagedType.Bool)] out bool pbMute);

            [PreserveSig]
            int GetVolumeStepInfo(out uint pnStep, out uint pnStepCount);

            [PreserveSig]
            int VolumeStepUp(ref Guid pguidEventContext);

            [PreserveSig]
            int VolumeStepDown(ref Guid pguidEventContext);

            [PreserveSig]
            int QueryHardwareSupport(out uint pdwHardwareSupportMask);

            [PreserveSig]
            int GetVolumeRange(out float pflVolumeMindB, out float pflVolumeMaxdB, out float pflVolumeIncrementdB);
        }

        [ComImport]
        [Guid("657804FA-D6AD-4496-8A60-352752AF4F89")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioEndpointVolumeCallback
        {
            [PreserveSig]
            int OnNotify(IntPtr pNotify);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Media;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using System.Xml.Serialization;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("ProcBell")]
[assembly: System.Reflection.AssemblyProduct("ProcBell")]
[assembly: System.Reflection.AssemblyVersion("0.9.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("0.9.0.0")]

namespace ProcBell
{
    internal static class Program
    {
        private const string MutexName = "ProcBell_SingleInstance_Mutex";
        internal const string ShowEventName = "ProcBell_ShowSettings_Event";

        [STAThread]
        private static void Main(string[] args)
        {
            NativeMethods.TryEnableDpiAwareness();

            bool createdNew;
            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    try
                    {
                        using (EventWaitHandle showEvent = EventWaitHandle.OpenExisting(ShowEventName))
                        {
                            showEvent.Set();
                        }
                    }
                    catch
                    {
                    }
                    return;
                }

                bool silent = false;
                if (args != null)
                {
                    for (int i = 0; i < args.Length; i++)
                    {
                        if (string.Equals(args[i], "--silent", StringComparison.OrdinalIgnoreCase))
                        {
                            silent = true;
                            break;
                        }
                    }
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayAppContext(silent));
            }
        }
    }

    internal static class NativeMethods
    {
        private const uint TH32CS_SNAPPROCESS = 0x00000002;
        private static readonly IntPtr INVALID_HANDLE_VALUE = new IntPtr(-1);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct PROCESSENTRY32W
        {
            public uint dwSize;
            public uint cntUsage;
            public uint th32ProcessID;
            public IntPtr th32DefaultHeapID;
            public uint th32ModuleID;
            public uint cntThreads;
            public uint th32ParentProcessID;
            public int pcPriClassBase;
            public uint dwFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szExeFile;
        }

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        public static void TryBringToFront(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return;
            try
            {
                SetForegroundWindow(hwnd);
            }
            catch
            {
            }
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr CreateToolhelp32Snapshot(uint dwFlags, uint th32ProcessID);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool Process32FirstW(IntPtr hSnapshot, ref PROCESSENTRY32W lppe);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool Process32NextW(IntPtr hSnapshot, ref PROCESSENTRY32W lppe);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetProcessWorkingSetSize(IntPtr proc, IntPtr min, IntPtr max);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public static void TrySetTitleBarTheme(IntPtr hwnd, ThemePalette palette)
        {
            if (hwnd == IntPtr.Zero) return;
            try
            {
                int value = palette.IsDark ? 1 : 0;
                if (DwmSetWindowAttribute(hwnd, 20, ref value, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(hwnd, 19, ref value, sizeof(int));
                }

                // Windows 11: reset the explicit caption color when returning to dark mode.
                const int DWMWA_CAPTION_COLOR = 35;
                const int DWMWA_COLOR_DEFAULT = -1;
                int caption = palette.IsDark ? DWMWA_COLOR_DEFAULT : ColorTranslator.ToWin32(palette.Surface);
                DwmSetWindowAttribute(hwnd, DWMWA_CAPTION_COLOR, ref caption, sizeof(int));
            }
            catch
            {
            }
        }

        public static bool IsWindowsDarkMode()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", false))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("AppsUseLightTheme");
                        if (val is int) return ((int)val) == 0;
                    }
                }
            }
            catch
            {
            }
            return false;
        }

        public static void TryEnableDpiAwareness()
        {
            try
            {
                SetProcessDPIAware();
            }
            catch
            {
            }
        }

        public static void TrimMemory()
        {
            try
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                SetProcessWorkingSetSize(GetCurrentProcess(), new IntPtr(-1), new IntPtr(-1));
            }
            catch
            {
            }
        }

        public static HashSet<string> GetRunningProcessNames()
        {
            HashSet<string> result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            IntPtr snap = CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS, 0);
            if (snap == IntPtr.Zero || snap == INVALID_HANDLE_VALUE)
            {
                return result;
            }

            try
            {
                PROCESSENTRY32W pe = new PROCESSENTRY32W();
                pe.dwSize = (uint)Marshal.SizeOf(typeof(PROCESSENTRY32W));
                if (Process32FirstW(snap, ref pe))
                {
                    do
                    {
                        if (!string.IsNullOrEmpty(pe.szExeFile))
                        {
                            string name = Path.GetFileNameWithoutExtension(pe.szExeFile);
                            if (!string.IsNullOrEmpty(name))
                            {
                                result.Add(name);
                            }
                        }
                    }
                    while (Process32NextW(snap, ref pe));
                }
            }
            finally
            {
                CloseHandle(snap);
            }

            return result;
        }
    }

    [XmlRoot("ProcBellConfig")]
    public class AppConfig
    {
        public const int DefaultVolume = 50;
        public const int MaxCardSeconds = 3600;

        public List<string> RegisteredApps { get; set; }
        public List<SoundItem> RegisteredSounds { get; set; }
        public List<AlarmItem> Alarms { get; set; }
        public string ThemeMode { get; set; }
        public int WindowWidth { get; set; }
        public int WindowHeight { get; set; }
        public bool WindowMaximized { get; set; }
        public int Volume { get; set; }
        public bool UseFixedCardDuration { get; set; }
        public int CardSeconds { get; set; }
        public bool ContinueSoundAfterCard { get; set; }
        public string AlertScreen { get; set; }
        public static readonly string[] AlertCorners = { "BottomRight", "BottomLeft", "TopRight", "TopLeft" };
        public string AlertCorner { get; set; }

        public AppConfig()
        {
            RegisteredApps = new List<string>();
            RegisteredSounds = new List<SoundItem>();
            Alarms = new List<AlarmItem>();
            ThemeMode = "System";
            WindowWidth = 792;
            WindowHeight = 520;
            Volume = DefaultVolume;
            CardSeconds = 10;
            AlertScreen = string.Empty;
            AlertCorner = AlertCorners[0];
        }

        public void Normalize()
        {
            if (WindowWidth < 664 || WindowWidth > 32767) WindowWidth = 792;
            if (WindowHeight < 420 || WindowHeight > 32767) WindowHeight = 520;
            if (RegisteredApps == null) RegisteredApps = new List<string>();
            if (RegisteredSounds == null) RegisteredSounds = new List<SoundItem>();
            if (Alarms == null) Alarms = new List<AlarmItem>();
            if (!string.Equals(ThemeMode, "Light", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(ThemeMode, "Dark", StringComparison.OrdinalIgnoreCase))
            {
                ThemeMode = "System";
            }
            if (Volume < 0) Volume = 0;
            if (Volume > 100) Volume = 100;
            if (CardSeconds < 1 || CardSeconds > MaxCardSeconds) CardSeconds = 10;
            if (AlertScreen == null) AlertScreen = string.Empty;
            if (Array.IndexOf(AlertCorners, AlertCorner) < 0) AlertCorner = AlertCorners[0];

            for (int i = 0; i < Alarms.Count; i++)
            {
                Alarms[i].Normalize();
            }
        }

        public void RelinkSound(SoundItem sound, string path)
        {
            string oldPath = sound.FilePath;
            foreach (AlarmItem alarm in Alarms)
            {
                if (!string.Equals(alarm.SoundType, "Preset", StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(alarm.SoundValue, oldPath, StringComparison.OrdinalIgnoreCase))
                    alarm.SoundValue = path;
            }

            if (RegisteredSounds.Any(s => s != sound && string.Equals(s.FilePath, path, StringComparison.OrdinalIgnoreCase)))
                RegisteredSounds.Remove(sound);
            else
            {
                if (sound.Name == Path.GetFileNameWithoutExtension(oldPath))
                    sound.Name = Path.GetFileNameWithoutExtension(path);
                sound.FilePath = path;
            }
        }
    }

    public class SoundItem
    {
        public string Name { get; set; }
        public string FilePath { get; set; }

        public SoundItem()
        {
            Name = string.Empty;
            FilePath = string.Empty;
        }

        public SoundItem(string name, string filePath)
        {
            Name = name;
            FilePath = filePath;
        }

        public override string ToString()
        {
            return Name;
        }
    }

    public class AlarmItem
    {
        public string Id { get; set; }
        public string Label { get; set; }
        public int Hour { get; set; }
        public int Minute { get; set; }
        // 0:Sun, 1:Mon, 2:Tue, 3:Wed, 4:Thu, 5:Fri, 6:Sat
        public bool[] Days { get; set; }
        // Keep legacy ALL/single values. Windows executable names cannot contain '|'.
        public string TargetApp { get; set; }

        public string[] GetTargets()
        {
            if (string.IsNullOrEmpty(TargetApp) || string.Equals(TargetApp, "ALL", StringComparison.OrdinalIgnoreCase))
                return new string[0];
            return TargetApp.Split('|');
        }

        public void SetTargets(string[] targets)
        {
            TargetApp = targets.Length == 0 ? "ALL" : string.Join("|", targets);
        }

        public bool IsTargetRunning(List<string> registered, HashSet<string> running)
        {
            string[] targets = GetTargets();
            return targets.Length == 0 ? running.Overlaps(registered) : running.Overlaps(targets);
        }
        public string SoundType { get; set; }
        public string SoundValue { get; set; }
        public int Volume { get; set; }
        public string CardMode { get; set; }
        public string PlaybackMode { get; set; }
        public int CardSeconds { get; set; }
        public bool ContinueSoundAfterCard { get; set; }
        public bool Enabled { get; set; }

        public AlarmItem()
        {
            Id = Guid.NewGuid().ToString("N");
            Label = string.Empty;
            Hour = 12;
            Minute = 0;
            Days = new bool[] { true, true, true, true, true, true, true };
            TargetApp = "ALL";
            SoundType = "Preset";
            SoundValue = Chimes.Default;
            Volume = -1;
            CardMode = "Default";
            PlaybackMode = "Once";
            CardSeconds = 10;
            Enabled = true;
        }

        public AlarmItem Duplicate()
        {
            AlarmItem copy = (AlarmItem)MemberwiseClone();
            copy.Id = Guid.NewGuid().ToString("N");
            copy.Days = (bool[])Days.Clone();
            return copy;
        }

        public void Normalize()
        {
            if (string.IsNullOrEmpty(Id)) Id = Guid.NewGuid().ToString("N");
            if (Label == null) Label = string.Empty;
            if (Hour < 0 || Hour > 23) Hour = 12;
            if (Minute < 0 || Minute > 59) Minute = 0;
            if (Days == null || Days.Length != 7)
            {
                Days = new bool[] { true, true, true, true, true, true, true };
            }
            if (string.IsNullOrEmpty(TargetApp)) TargetApp = "ALL";
            if (string.IsNullOrEmpty(SoundType) || string.IsNullOrEmpty(SoundValue)) SoundType = "Preset";
            if (string.Equals(SoundType, "Preset", StringComparison.OrdinalIgnoreCase))
                SoundValue = Chimes.Find(SoundValue).Key;
            if (Volume < -1) Volume = -1;
            if (Volume > 100) Volume = 100;
            if (PlaybackMode != "Timed" && PlaybackMode != "Manual") PlaybackMode = "Once";
            if (!string.Equals(CardMode, "Auto", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(CardMode, "Fixed", StringComparison.OrdinalIgnoreCase))
            {
                CardMode = "Default";
            }
            if (CardSeconds < 1 || CardSeconds > AppConfig.MaxCardSeconds) CardSeconds = 10;
        }

        public int GetEffectiveVolume(AppConfig config)
        {
            if (Volume >= 0 && Volume <= 100) return Volume;
            return config != null ? config.Volume : AppConfig.DefaultVolume;
        }

        public void GetEffectiveCardSettings(AppConfig config, out bool fixedDuration, out int cardSeconds, out bool continueSound)
        {
            if (string.Equals(CardMode, "Auto", StringComparison.OrdinalIgnoreCase))
            {
                fixedDuration = false;
                cardSeconds = 10;
                continueSound = false;
                return;
            }
            if (string.Equals(CardMode, "Fixed", StringComparison.OrdinalIgnoreCase))
            {
                fixedDuration = true;
                cardSeconds = CardSeconds;
                continueSound = ContinueSoundAfterCard;
                return;
            }
            fixedDuration = config != null && config.UseFixedCardDuration;
            cardSeconds = config != null ? config.CardSeconds : 10;
            continueSound = fixedDuration && config != null && config.ContinueSoundAfterCard;
        }

        public string GetDaysText()
        {
            string[] names = new string[] { "日", "月", "火", "水", "木", "金", "土" };
            List<string> active = new List<string>();
            for (int i = 0; i < 7; i++)
            {
                if (Days[i]) active.Add(names[i]);
            }

            if (active.Count == 7) return "毎日";
            if (active.Count == 0) return "なし";
            if (!Days[0] && Days[1] && Days[2] && Days[3] && Days[4] && Days[5] && !Days[6]) return "平日";
            if (Days[0] && !Days[1] && !Days[2] && !Days[3] && !Days[4] && !Days[5] && Days[6]) return "土日";
            return string.Join(",", active.ToArray());
        }
    }

    internal static class ConfigStore
    {
        public const string AppName = "ProcBell";
        private const string StartupRegKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        private static string ConfigPath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    AppName,
                    "config.xml");
            }
        }

        public static AppConfig Load()
        {
            try
            {
                if (File.Exists(ConfigPath))
                {
                    XmlSerializer xs = new XmlSerializer(typeof(AppConfig));
                    using (FileStream fs = File.OpenRead(ConfigPath))
                    {
                        AppConfig cfg = xs.Deserialize(fs) as AppConfig;
                        if (cfg != null)
                        {
                            cfg.Normalize();
                            return cfg;
                        }
                    }
                }
            }
            catch
            {
            }

            return new AppConfig();
        }

        public static void Save(AppConfig config)
        {
            try
            {
                string dir = Path.GetDirectoryName(ConfigPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string tmpPath = ConfigPath + ".tmp";
                XmlSerializer xs = new XmlSerializer(typeof(AppConfig));
                using (FileStream fs = File.Create(tmpPath))
                {
                    xs.Serialize(fs, config);
                }

                if (File.Exists(ConfigPath))
                {
                    File.Delete(ConfigPath);
                }
                File.Move(tmpPath, ConfigPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "設定の保存に失敗しました:\n" + ex.Message,
                    AppName,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }

        public static bool IsStartupEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(StartupRegKey, false))
                {
                    return key != null && key.GetValue(AppName) != null;
                }
            }
            catch
            {
                return false;
            }
        }

        public static void SetStartup(bool enable)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(StartupRegKey, true))
                {
                    if (key == null) return;
                    if (enable)
                    {
                        key.SetValue(AppName, string.Format("\"{0}\" --silent", Application.ExecutablePath));
                    }
                    else
                    {
                        key.DeleteValue(AppName, false);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "スタートアップ設定の変更に失敗しました:\n" + ex.Message,
                    AppName,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }
    }

    internal static class SoundHelper
    {
        public const string FileFilter = "音声ファイル (*.wav;*.mp3)|*.wav;*.mp3|WAV (*.wav)|*.wav|MP3 (*.mp3)|*.mp3";

        public static bool IsMissing(string type, string path)
        {
            return !string.Equals(type, "Preset", StringComparison.OrdinalIgnoreCase) && !File.Exists(path);
        }

        private static AudioPlayback _previewPlayer;
        private static Action _previewStopped;

        public static string GetPresetDisplayName(string preset)
        {
            return Chimes.Find(preset).Name;
        }

        public static void PlayPreset(string name)
        {
            switch (name)
            {
                case "Asterisk":
                    SystemSounds.Asterisk.Play();
                    break;
                case "Hand":
                    SystemSounds.Hand.Play();
                    break;
                case "Beep":
                    SystemSounds.Beep.Play();
                    break;
                default:
                    SystemSounds.Exclamation.Play();
                    break;
            }
        }

        public static void StopPreview()
        {
            Action stopped = _previewStopped;
            _previewStopped = null;
            if (_previewPlayer != null)
            {
                try
                {
                    _previewPlayer.Dispose();
                }
                catch
                {
                }
                _previewPlayer = null;
            }
            if (stopped != null) stopped();
        }

        public static void TestSound(string soundType, string soundValue, int volumePercent, Action onStopped)
        {
            StopPreview();
            _previewStopped = onStopped;

            if (string.Equals(soundType, "Preset", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    _previewPlayer = AudioPlayback.PlayPreset(soundValue, volumePercent, StopPreview);
                }
                catch
                {
                    StopPreview();
                    SystemSounds.Exclamation.Play();
                }
                return;
            }

            if (string.IsNullOrEmpty(soundValue) || !File.Exists(soundValue))
            {
                StopPreview();
                MessageBox.Show(
                    "音源が見つかりません",
                    ConfigStore.AppName,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            try
            {
                _previewPlayer = AudioPlayback.PlayFile(soundValue, volumePercent, delegate(string err)
                {
                    StopPreview();
                    MessageBox.Show(
                        "音声ファイルの再生に失敗しました:\n" + err,
                        ConfigStore.AppName,
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }, onEnded: StopPreview);
            }
            catch (Exception ex)
            {
                StopPreview();
                MessageBox.Show(
                    "音声ファイルの再生に失敗しました:\n" + ex.Message,
                    ConfigStore.AppName,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private static string GetAudioPrefix(string filePath)
        {
            if (!string.IsNullOrEmpty(filePath) &&
                string.Equals(Path.GetExtension(filePath), ".mp3", StringComparison.OrdinalIgnoreCase))
            {
                return "MP3: ";
            }
            return "WAV: ";
        }

        public static string GetDisplayLabel(AppConfig config, string soundType, string soundValue)
        {
            if (string.Equals(soundType, "Preset", StringComparison.OrdinalIgnoreCase))
            {
                return GetPresetDisplayName(soundValue);
            }

            string prefix = GetAudioPrefix(soundValue);
            if (config != null && config.RegisteredSounds != null)
            {
                for (int i = 0; i < config.RegisteredSounds.Count; i++)
                {
                    if (string.Equals(config.RegisteredSounds[i].FilePath, soundValue, StringComparison.OrdinalIgnoreCase))
                    {
                        return prefix + config.RegisteredSounds[i].Name;
                    }
                }
            }

            if (string.IsNullOrEmpty(soundValue)) return "(未設定)";
            return prefix + Path.GetFileName(soundValue);
        }
    }

    internal sealed class TrayAppContext : ApplicationContext
    {
        private readonly AppConfig _config;
        private readonly Icon _appIcon;
        private readonly NotifyIcon _trayIcon;
        private readonly System.Windows.Forms.Timer _checkTimer;
        private readonly HashSet<string> _lastTriggered = new HashSet<string>();
        private readonly EventWaitHandle _showEvent;
        private readonly RegisteredWaitHandle _showWaitHandle;
        private readonly Control _marshalControl;
        private long _lastMinute = -1;
        private SettingsForm _settingsForm;
        private bool _isExiting;
        // null: monitoring, MaxValue: manual resume, otherwise a UTC deadline.
        private DateTime? _pauseUntil;

        public TrayAppContext(bool silent)
        {
            _config = ConfigStore.Load();
            Theme.Mode = _config.ThemeMode;
            _appIcon = LoadAppIcon();

            _marshalControl = new Control();
            IntPtr unusedHandle = _marshalControl.Handle;
            _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, Program.ShowEventName);
            _showWaitHandle = ThreadPool.RegisterWaitForSingleObject(_showEvent, delegate
            {
                if (_isExiting) return;
                try
                {
                    if (_marshalControl.IsHandleCreated && !_marshalControl.IsDisposed)
                    {
                        _marshalControl.BeginInvoke((Action)OpenSettings);
                    }
                }
                catch
                {
                }
            }, null, -1, false);

            var menu = new TrayMenu { Font = BellWindow.Body };
            ToolStripMenuItem openItem = new ToolStripMenuItem("設定を開く");
            openItem.Font = BellWindow.BodyBold;
            openItem.Click += delegate { OpenSettings(); };

            var pauseItem = new ToolStripMenuItem("一時停止");
            pauseItem.DropDownItems.Add("30分", null, delegate { SetPause(DateTime.UtcNow.AddMinutes(30)); });
            pauseItem.DropDownItems.Add("1時間", null, delegate { SetPause(DateTime.UtcNow.AddHours(1)); });
            pauseItem.DropDownItems.Add("今日いっぱい", null, delegate { SetPause(DateTime.Today.AddDays(1).ToUniversalTime()); });
            pauseItem.DropDownItems.Add("手動で再開するまで", null, delegate { SetPause(DateTime.MaxValue); });
            var resumeItem = new ToolStripMenuItem("今すぐ再開");
            resumeItem.Click += delegate { SetPause(null); };

            ToolStripMenuItem exitItem = new ToolStripMenuItem("終了");
            exitItem.Click += delegate { ExitApp(); };

            menu.Items.Add(openItem);
            ToolStripMenuItem stopItem = new ToolStripMenuItem("アラームを停止");
            stopItem.Click += delegate { AlertForm.CloseAll(); };
            menu.Items.Add(stopItem);
            menu.Items.Add(resumeItem);
            menu.Items.Add(pauseItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(exitItem);
            openItem.Tag = Symbol.Settings;
            stopItem.Tag = Symbol.Stop;
            resumeItem.Tag = Symbol.Play;
            pauseItem.Tag = Symbol.Pause;
            exitItem.Tag = Symbol.Power;
            menu.AttachSubmenu(pauseItem);
            BellWindow.StyleMenu(menu, 202);
            menu.Opening += delegate
            {
                resumeItem.Visible = _pauseUntil.HasValue;
                pauseItem.Text = _pauseUntil.HasValue ? "停止期間を変更" : "一時停止";
                stopItem.Visible = AlertForm.HasActiveAlerts;
            };

            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = _appIcon;
            _trayIcon.ContextMenuStrip = menu;
            _trayIcon.Visible = true;
            _trayIcon.DoubleClick += delegate { OpenSettings(); };
            UpdateTrayTooltip();

            _checkTimer = new System.Windows.Forms.Timer();
            _checkTimer.Tick += OnCheckTick;
            SystemEvents.TimeChanged += OnClockChanged;
            SystemEvents.PowerModeChanged += OnPowerModeChanged;
            RefreshSchedule();

            if (!silent)
            {
                OpenSettings();
            }
            else
            {
                NativeMethods.TrimMemory();
            }
        }

        private static Icon LoadAppIcon()
        {
            try
            {
                Icon extracted = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (extracted != null) return extracted;
            }
            catch
            {
            }
            return (Icon)SystemIcons.Application.Clone();
        }

        private string PauseStatus()
        {
            if (!_pauseUntil.HasValue) return null;
            if (_pauseUntil == DateTime.MaxValue) return "一時停止中";
            return _pauseUntil.Value.ToLocalTime().ToString("HH:mm") + " まで停止中";
        }

        private void SetPause(DateTime? until)
        {
            _pauseUntil = until;
            RefreshSchedule();
            UpdateTrayTooltip();
            if (_settingsForm != null && !_settingsForm.IsDisposed)
            {
                _settingsForm.RefreshStatus();
            }
        }

        private void UpdateTrayTooltip()
        {
            string text;
            if (_pauseUntil.HasValue)
            {
                text = "ProcBell（" + PauseStatus() + "）";
            }
            else
            {
                int enabledCount = 0;
                for (int i = 0; i < _config.Alarms.Count; i++)
                {
                    if (_config.Alarms[i].Enabled) enabledCount++;
                }
                text = string.Format("ProcBell（監視中: 有効アラーム {0}件）", enabledCount);
            }
            if (text.Length > 63) text = text.Substring(0, 63);
            _trayIcon.Text = text;
        }

        private void OpenSettings()
        {
            if (_settingsForm != null && !_settingsForm.IsDisposed)
            {
                if (_settingsForm.WindowState == FormWindowState.Minimized)
                {
                    _settingsForm.WindowState = FormWindowState.Normal;
                }
                _settingsForm.BringToFront();
                _settingsForm.Activate();
                NativeMethods.TryBringToFront(_settingsForm.Handle);
                return;
            }

            _settingsForm = new SettingsForm(_config, _appIcon, OnConfigUpdated, ExitApp, PauseStatus);
            _settingsForm.FormClosed += delegate
            {
                SoundHelper.StopPreview();
                _settingsForm = null;
                if (_isExiting) return;
                UpdateTrayTooltip();
                NativeMethods.TrimMemory();
            };
            _settingsForm.Show();
            _settingsForm.Activate();
            NativeMethods.TryBringToFront(_settingsForm.Handle);
        }

        private void OnConfigUpdated()
        {
            Theme.Mode = _config.ThemeMode;
            ConfigStore.Save(_config);
            UpdateTrayTooltip();
            RefreshSchedule();
        }

        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Resume) OnClockChanged(sender, e);
        }

        private void OnClockChanged(object sender, EventArgs e)
        {
            if (_isExiting) return;
            try { _marshalControl.BeginInvoke((Action)RefreshSchedule); }
            catch (InvalidOperationException) { } // Window already destroyed during shutdown.
        }

        private void RefreshSchedule()
        {
            if (_isExiting) return;
            if (_pauseUntil == DateTime.MaxValue)
            {
                _checkTimer.Stop();
                return;
            }
            if (_pauseUntil.HasValue)
            {
                double remaining = (_pauseUntil.Value - DateTime.UtcNow).TotalMilliseconds;
                if (remaining <= 0)
                {
                    SetPause(null);
                    return;
                }
                _checkTimer.Interval = (int)Math.Min(int.MaxValue, Math.Ceiling(remaining));
                _checkTimer.Start();
                return;
            }
            if (_config.RegisteredApps.Count == 0 || !_config.Alarms.Any(a => a.Enabled))
            {
                _checkTimer.Stop();
                return;
            }
            // Recheck the current minute after startup, edits, resume or a clock change.
            _checkTimer.Interval = 100;
            _checkTimer.Start();
        }

        private void OnCheckTick(object sender, EventArgs e)
        {
            if (_isExiting || !_checkTimer.Enabled) return;
            if (_pauseUntil.HasValue)
            {
                RefreshSchedule();
                return;
            }
            DateTime now = DateTime.Now;
            long minute = now.Ticks / TimeSpan.TicksPerMinute;
            if (_lastMinute != minute)
            {
                _lastMinute = minute;
                _lastTriggered.Clear();
            }

            int dayIndex = (int)now.DayOfWeek;
            HashSet<string> running = null;
            bool pending = false;

            for (int i = 0; i < _config.Alarms.Count; i++)
            {
                AlarmItem alarm = _config.Alarms[i];
                if (!alarm.Enabled) continue;
                if (alarm.Hour != now.Hour || alarm.Minute != now.Minute) continue;
                if (alarm.Days == null || alarm.Days.Length != 7 || !alarm.Days[dayIndex]) continue;
                if (_lastTriggered.Contains(alarm.Id)) continue;
                if (running == null) running = NativeMethods.GetRunningProcessNames();
                if (!alarm.IsTargetRunning(_config.RegisteredApps, running))
                {
                    pending = true;
                    continue;
                }
                _lastTriggered.Add(alarm.Id);
                TriggerAlarm(alarm);
            }

            // Only poll each second while waiting for an app in a matching minute.
            // Include time spent preparing audio so a slow file cannot skip a minute.
            long remaining = (minute + 1) * TimeSpan.TicksPerMinute - DateTime.Now.Ticks;
            int delay = (int)Math.Min(60000, Math.Max(1, Math.Ceiling(remaining / (double)TimeSpan.TicksPerMillisecond)));
            _checkTimer.Interval = pending ? Math.Min(1000, delay) : delay;
        }

        private void TriggerAlarm(AlarmItem alarm)
        {
            SoundHelper.StopPreview();
            AlertForm alert = new AlertForm(alarm, _appIcon, _config);
            alert.FormClosed += delegate
            {
                if (!_isExiting && _settingsForm == null && !AlertForm.HasActiveAlerts) NativeMethods.TrimMemory();
            };
            alert.Show();
        }

        private void ExitApp()
        {
            _isExiting = true;
            SystemEvents.TimeChanged -= OnClockChanged;
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            SoundHelper.StopPreview();
            AlertForm.CloseAll();
            _checkTimer.Stop();
            _checkTimer.Dispose();

            if (_showWaitHandle != null) _showWaitHandle.Unregister(null);
            if (_showEvent != null) _showEvent.Dispose();

            if (_settingsForm != null && !_settingsForm.IsDisposed)
            {
                _settingsForm.Close();
            }

            if (_marshalControl != null && !_marshalControl.IsDisposed)
            {
                _marshalControl.Dispose();
            }

            _trayIcon.Visible = false;
            _trayIcon.ContextMenuStrip.Dispose();
            _trayIcon.Dispose();
            if (_appIcon != null)
            {
                _appIcon.Dispose();
            }

            ExitThread();
        }
    }

    internal sealed partial class SettingsForm
    {
        private void AddAppFromExe()
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "実行ファイル (*.exe)|*.exe";
                ofd.Title = "監視するアプリの実行ファイルを選択";
                ofd.Multiselect = true;
                if (ofd.ShowDialog(this) == DialogResult.OK)
                {
                    AddAppNames(ofd.FileNames.Select(Path.GetFileNameWithoutExtension));
                }
            }
        }

        private void AddAppFromRunning()
        {
            int selfPid = Process.GetCurrentProcess().Id;
            Process[] allProcs = Process.GetProcesses();
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < allProcs.Length; i++)
            {
                Process p = allProcs[i];
                try
                {
                    if (p.Id == selfPid) continue;
                    string title = p.MainWindowTitle;
                    if (!string.IsNullOrWhiteSpace(title))
                    {
                        string pname = p.ProcessName;
                        if (string.Equals(pname, ConfigStore.AppName, StringComparison.OrdinalIgnoreCase)) continue;
                        if (!map.ContainsKey(pname))
                        {
                            map[pname] = title;
                        }
                    }
                }
                catch
                {
                }
                finally
                {
                    p.Dispose();
                }
            }

            List<string> keys = map.Keys.Except(_config.RegisteredApps, StringComparer.OrdinalIgnoreCase)
                .OrderBy(k => k, StringComparer.OrdinalIgnoreCase).ToList();

            using (RunningAppPickerForm picker = new RunningAppPickerForm(keys, map))
            {
                if (picker.ShowDialog(this) == DialogResult.OK) AddAppNames(picker.SelectedProcesses);
            }
        }

        private void AddAppNames(IEnumerable<string> names)
        {
            var added = names.Where(n => !string.IsNullOrWhiteSpace(n))
                .Except(_config.RegisteredApps, StringComparer.OrdinalIgnoreCase).ToList();
            if (added.Count == 0) return;
            _config.RegisteredApps.AddRange(added);
            SaveAndRefresh();
        }

        private void RemoveApp(string app)
        {
            _config.RegisteredApps.Remove(app);
            foreach (AlarmItem alarm in _config.Alarms)
            {
                alarm.SetTargets(alarm.GetTargets().Where(name =>
                    !string.Equals(name, app, StringComparison.OrdinalIgnoreCase)).ToArray());
            }
            SaveAndRefresh();
        }

        private void RemoveSound(SoundItem sound)
        {
            _config.RegisteredSounds.Remove(sound);
            for (int i = 0; i < _config.Alarms.Count; i++)
            {
                AlarmItem a = _config.Alarms[i];
                if (!string.Equals(a.SoundType, "Preset", StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(a.SoundValue, sound.FilePath, StringComparison.OrdinalIgnoreCase))
                {
                    a.SoundType = "Preset";
                    a.SoundValue = Chimes.Default;
                }
            }
            SaveAndRefresh();
        }

        private void RelinkSound(SoundItem sound)
        {
            SoundHelper.StopPreview();
            using (OpenFileDialog dialog = new OpenFileDialog
            {
                Filter = SoundHelper.FileFilter,
                Title = sound.Name + " を使うすべてのアラームの音声ファイルを再設定"
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                _config.RelinkSound(sound, dialog.FileName);
                SaveAndRefresh();
            }
        }

        private void AddRegisteredWav()
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = SoundHelper.FileFilter;
                ofd.Title = "登録する音声ファイルを選択";
                ofd.Multiselect = true;
                if (ofd.ShowDialog(this) == DialogResult.OK)
                {
                    bool added = false;
                    for (int i = 0; i < ofd.FileNames.Length; i++)
                    {
                        string path = ofd.FileNames[i];
                        bool exists = false;
                        for (int j = 0; j < _config.RegisteredSounds.Count; j++)
                        {
                            if (string.Equals(_config.RegisteredSounds[j].FilePath, path, StringComparison.OrdinalIgnoreCase))
                            {
                                exists = true;
                                break;
                            }
                        }

                        if (!exists)
                        {
                            string name = Path.GetFileNameWithoutExtension(path);
                            _config.RegisteredSounds.Add(new SoundItem(name, path));
                            added = true;
                        }
                    }

                    if (added) SaveAndRefresh();
                }
            }
        }

        private void SaveAndRefresh()
        {
            if (_onSave != null) _onSave();
            RefreshUI();
        }
    }

    internal sealed class AlertForm : BellWindow
    {
        private static readonly List<AlertForm> ActiveAlerts = new List<AlertForm>();
        public static bool HasActiveAlerts { get { return ActiveAlerts.Count > 0; } }
        private static readonly Font AlertTimeFont = new Font("Segoe UI Semibold", 17f);

        private AudioPlayback _player;
        private readonly System.Windows.Forms.Timer _dismissTimer;
        private int _durationMs;
        private readonly Stopwatch _elapsed = new Stopwatch();
        private readonly Rectangle _progress;
        private ThemePalette _palette;
        private readonly string _timeText;
        private readonly string _titleText;
        private bool _missingSound;
        private readonly Screen _targetScreen;
        private readonly string _corner;
        private bool _audioOnly;
        private readonly bool _manual;
        private bool _hovered;

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE
                cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW
                return cp;
            }
        }

        public static void CloseAll()
        {
            for (int i = ActiveAlerts.Count - 1; i >= 0; i--)
            {
                try
                {
                    if (!ActiveAlerts[i].IsDisposed) ActiveAlerts[i].Close();
                }
                catch
                {
                }
            }
        }

        public AlertForm(AlarmItem alarm, Icon appIcon, AppConfig config, bool silent = false) : base("ProcBell", 336, 88)
        {
            Icon = appIcon;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.Opaque, true);

            _timeText = string.Format("{0:00}:{1:00}", alarm.Hour, alarm.Minute);
            _titleText = string.IsNullOrWhiteSpace(alarm.Label) ? "時間になりました" : alarm.Label;
            bool isPreset = string.Equals(alarm.SoundType, "Preset", StringComparison.OrdinalIgnoreCase);
            int volumePercent = alarm.GetEffectiveVolume(config);
            bool fixedDuration;
            int cardSeconds;
            bool continueSound;
            alarm.GetEffectiveCardSettings(config, out fixedDuration, out cardSeconds, out continueSound);
            _manual = !silent && alarm.PlaybackMode == "Manual";
            bool loop = _manual || (!silent && alarm.PlaybackMode == "Timed");
            if (loop)
            {
                fixedDuration = true;
                cardSeconds = alarm.CardSeconds;
                continueSound = false;
            }
            _durationMs = fixedDuration ? cardSeconds * 1000 : 10000;
            _targetScreen = ResolveScreen(config != null ? config.AlertScreen : null);
            _corner = config != null ? config.AlertCorner : AppConfig.AlertCorners[0];

            ResumeLayout(true);
            float scale = Height / 88f;
            RoundCorners(this, UiDrawing.Px(12, scale));
            int inset = UiDrawing.Px(16, scale);
            _progress = new Rectangle(inset, Height - UiDrawing.Px(12, scale), Width - 2 * inset, UiDrawing.Px(4, scale));
            _palette = Pal;

            ActiveAlerts.Add(this);
            RepositionAll();

            MouseEnter += delegate { _hovered = true; Invalidate(); };
            MouseLeave += delegate { _hovered = false; Invalidate(); };
            MouseDown += delegate { Close(); };

            _dismissTimer = new System.Windows.Forms.Timer();
            _dismissTimer.Interval = ProgressInterval();
            _dismissTimer.Tick += delegate
            {
                long left = _durationMs - _elapsed.ElapsedMilliseconds;
                if (left <= 0)
                {
                    if (continueSound && _player != null)
                    {
                        _dismissTimer.Stop();
                        _audioOnly = true;
                        Hide();
                        RepositionAll();
                    }
                    else Close();
                    return;
                }
                if (left < _dismissTimer.Interval) _dismissTimer.Interval = (int)left;
                Invalidate(_progress);
            };
            if (!_manual)
            {
                _elapsed.Start();
                _dismissTimer.Start();
            }

            if (silent) return;
            _missingSound = SoundHelper.IsMissing(alarm.SoundType, alarm.SoundValue);
            if (loop)
            {
                try
                {
                    _player = AudioPlayback.PlayLoop(isPreset || _missingSound,
                        _missingSound ? Chimes.Default : alarm.SoundValue, volumePercent, () => LoopFailed(volumePercent));
                }
                catch { LoopFailed(volumePercent); }
                return;
            }
            if (!isPreset && !_missingSound)
            {
                try
                {
                    _player = AudioPlayback.PlayFile(alarm.SoundValue, volumePercent, delegate { PlaybackEnded(); }, delegate(TimeSpan dur)
                    {
                        if (fixedDuration || IsDisposed) return;
                        int targetMs = (int)Math.Ceiling(dur.TotalMilliseconds) + 1500;
                        if (targetMs > _durationMs)
                        {
                            _durationMs = targetMs;
                            _dismissTimer.Interval = ProgressInterval();
                            Invalidate(_progress);
                        }
                    }, PlaybackEnded);
                    return;
                }
                catch
                {
                }
            }

            try
            {
                _player = AudioPlayback.PlayPreset(isPreset ? alarm.SoundValue : Chimes.Default, volumePercent, PlaybackEnded);
            }
            catch
            {
                SoundHelper.PlayPreset(alarm.SoundValue);
            }
        }

        private void LoopFailed(int volume)
        {
            PlaybackEnded();
            _missingSound = true;
            try
            {
                _player = AudioPlayback.PlayPreset(Chimes.Default, volume, loop: true);
            }
            catch { SoundHelper.PlayPreset(Chimes.Default); }
            Invalidate();
        }

        private int ProgressInterval()
        {
            // A slow-moving bar needs at most one update per pixel.
            return Math.Max(50, Math.Min(1000, _durationMs / _progress.Width));
        }

        private void PlaybackEnded()
        {
            if (_player == null) return;
            AudioPlayback finished = _player;
            _player = null;
            finished.Dispose();
            if (_audioOnly) Close();
        }

        public static Screen[] GetOrderedScreens()
        {
            Screen[] all = Screen.AllScreens;
            if (all == null || all.Length == 0) return new[] { Screen.PrimaryScreen };
            return all
                .OrderByDescending(s => s.Primary)
                .ThenBy(s => s.Bounds.X)
                .ThenBy(s => s.Bounds.Y)
                .ThenBy(s => s.DeviceName, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        public static string FormatScreenLabel(Screen screen, int index)
        {
            string res = string.Format("{0}×{1}", screen.Bounds.Width, screen.Bounds.Height);
            if (screen.Primary)
            {
                return string.Format("ディスプレイ {0}（メイン・{1}）", index + 1, res);
            }
            Screen primary = Screen.PrimaryScreen;
            string pos = string.Empty;
            if (primary != null)
            {
                int dx = (screen.Bounds.Left + screen.Bounds.Width / 2) - (primary.Bounds.Left + primary.Bounds.Width / 2);
                int dy = (screen.Bounds.Top + screen.Bounds.Height / 2) - (primary.Bounds.Top + primary.Bounds.Height / 2);
                if (Math.Abs(dx) >= Math.Abs(dy)) pos = dx < 0 ? "左・" : "右・";
                else pos = dy < 0 ? "上・" : "下・";
            }
            return string.Format("ディスプレイ {0}（{1}{2}）", index + 1, pos, res);
        }

        public static Screen ResolveScreen(string deviceName)
        {
            if (!string.IsNullOrEmpty(deviceName))
            {
                Screen[] all = Screen.AllScreens;
                if (all != null)
                {
                    for (int i = 0; i < all.Length; i++)
                    {
                        if (string.Equals(all[i].DeviceName, deviceName, StringComparison.OrdinalIgnoreCase))
                        {
                            return all[i];
                        }
                    }
                }
            }
            return Screen.PrimaryScreen;
        }

        private static void RepositionAll()
        {
            Dictionary<string, int> offsets = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < ActiveAlerts.Count; i++)
            {
                AlertForm f = ActiveAlerts[i];
                if (f.IsDisposed || f._audioOnly) continue;
                Screen screen = f._targetScreen ?? Screen.PrimaryScreen;
                Rectangle wa = screen.WorkingArea;
                float scale = f.Height / 88f;
                int margin = Math.Max(12, (int)Math.Round(16 * scale));
                int gap = Math.Max(8, (int)Math.Round(10 * scale));
                string key = screen.DeviceName + "|" + f._corner;
                int offset;
                offsets.TryGetValue(key, out offset);
                bool left = f._corner == "BottomLeft" || f._corner == "TopLeft";
                bool top = f._corner == "TopLeft" || f._corner == "TopRight";
                int x = left ? wa.Left + margin : Math.Max(wa.Left, wa.Right - margin - f.Width);
                int y = top ? wa.Top + margin + offset : wa.Bottom - margin - offset - f.Height;
                f.Location = new Point(x, y);
                offsets[key] = offset + f.Height + gap;
            }
        }

        protected override void OnSystemThemeChanged()
        {
            base.OnSystemThemeChanged();
            Invalidate();
        }

        private Rectangle Scaled(int x, int y, int width, int height)
        {
            float scale = Height / 88f;
            return new Rectangle(UiDrawing.Px(x, scale), UiDrawing.Px(y, scale),
                UiDrawing.Px(width, scale), UiDrawing.Px(height, scale));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool progressOnly = _progress.Contains(e.ClipRectangle);
            if (!progressOnly) _palette = Pal;
            ThemePalette p = _palette;
            using (Brush bg = new SolidBrush(_hovered ? p.SurfaceHover : p.CardBg))
                g.FillRectangle(bg, e.ClipRectangle);
            if (!progressOnly)
            {
                using (GraphicsPath path = RoundedBox(Width - 1, Height - 1, UiDrawing.Px(12, Height / 88f)))
                using (Pen border = new Pen(p.Border)) g.DrawPath(border, path);
                using (Brush badge = new SolidBrush(p.NavActiveBg)) g.FillEllipse(badge, Scaled(16, 18, 40, 40));
                UiDrawing.Draw(g, Symbol.Clock, Scaled(24, 26, 24, 24), p.AccentText);
                UiDrawing.Draw(g, Symbol.Close, Scaled(302, 16, 18, 18), _hovered ? p.Ink : p.Muted);
                TextRenderer.DrawText(g, _timeText, AlertTimeFont, Scaled(68, 9, 82, 32), p.Ink, UiDrawing.LabelFlags);
                TextRenderer.DrawText(g, _missingSound ? "音源を再生できません" : _manual ? "クリックで停止" : "クリックで閉じる",
                    Small, Scaled(150, 13, 144, 24), _missingSound ? p.Warning : p.Muted,
                    UiDrawing.LabelFlags | TextFormatFlags.Right);
                TextRenderer.DrawText(g, _titleText, Body, Scaled(68, 41, 252, 24), p.Ink, UiDrawing.LabelFlags);
            }

            if (_manual) return;
            double fraction = Math.Max(0, 1 - _elapsed.Elapsed.TotalMilliseconds / _durationMs);
            float radius = (_progress.Height - 1) / 2f;
            float left = _progress.Left + radius, right = _progress.Right - 1 - radius;
            float y = _progress.Top + radius;
            using (Pen bar = new Pen(p.Border, _progress.Height - 1))
            {
                bar.StartCap = bar.EndCap = LineCap.Round;
                g.DrawLine(bar, left, y, right, y);
                bar.Color = p.IsDark ? p.AccentText : p.Accent;
                g.DrawLine(bar, left, y, left + (right - left) * (float)fraction, y);
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            ActiveAlerts.Remove(this);
            RepositionAll();

            if (_dismissTimer != null)
            {
                _dismissTimer.Stop();
                _dismissTimer.Dispose();
            }

            if (_player != null)
            {
                try
                {
                    _player.Dispose();
                }
                catch
                {
                }
                _player = null;
            }

            base.OnFormClosed(e);
        }
    }
}

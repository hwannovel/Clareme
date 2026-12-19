// Clareme - 가벼운 안드로이드 창
// 구글 공식 Android 에뮬레이터를 창 없이 띄우고, scrcpy 로 화면만 테두리 없는 창에 보여 준다.
// 투명도, 이동, 자유 크기 조절, 항상 위, 램·CPU 설정을 제공한다.
//
// 빌드: scripts\build.ps1  (C# 5 / .NET Framework 4.x 의 csc 로 빌드되도록 최신 문법을 쓰지 않는다)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Clareme
{
    // 화면 문구 언어: 윈도우 표시 언어가 한국어면 한국어, 아니면 영어. settings.ini 의 language=ko|en 으로 고정할 수 있다.
    static class L
    {
        public static bool Ko = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ko";
        public static string T(string ko, string en) { return Ko ? ko : en; }
        public static void Set(string lang)
        {
            if (lang == "ko") Ko = true;
            else if (lang == "en") Ko = false;
        }
    }

    // ------------------------------------------------------------------
    // 설정 (%APPDATA%\Clareme\settings.ini)
    // ------------------------------------------------------------------
    class Config
    {
        public static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Clareme");
        public static readonly string FilePath = Path.Combine(Dir, "settings.ini");

        public string Sdk = "";            // 비우면 ANDROID_HOME → %LOCALAPPDATA%\Android\Sdk 순으로 찾는다
        public string Avd = "Clareme";     // 가상기기 이름
        public int Port = 5584;            // 에뮬레이터 콘솔 포트 (짝수, 5554~5682). 다른 에뮬레이터와 겹치지 않게 기본값을 비켜 둠
        public int Alpha = 255;            // 창 불투명도 26~255
        public bool TopMost = true;
        public int X = -1, Y = -1, W = -1, H = -1;
        public string Title = "Clareme";   // 작업표시줄에 보이는 창 이름
        public string Icon = "";           // 작업표시줄 아이콘으로 쓸 exe/ico 경로 (비우면 기본)
        public int RamMB = 2048;           // 가상기기 램
        public int Cores = 2;              // 가상기기 CPU 코어
        public bool FitResolution = true;  // 창 비율에 맞춰 안드로이드 해상도 조정
        public bool ThreeButtonNav = true; // 3버튼 내비게이션
        public int MaxFps = 30;
        public bool ShowWelcome = true;
        public string Language = "auto"; // auto | ko | en

        public string Serial { get { return "emulator-" + Port; } }

        public static Config Load()
        {
            var c = new Config();
            try
            {
                if (!File.Exists(FilePath)) return c;
                foreach (var raw in File.ReadAllLines(FilePath, Encoding.UTF8))
                {
                    var line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
                    var kv = line.Split(new[] { '=' }, 2); if (kv.Length != 2) continue;
                    string k = kv[0].Trim().ToLowerInvariant(), v = kv[1].Trim();
                    int n; bool isNum = int.TryParse(v, out n);
                    bool b = v == "1" || v.ToLowerInvariant() == "true";
                    switch (k)
                    {
                        case "sdk": c.Sdk = v; break;
                        case "avd": if (v.Length > 0) c.Avd = v; break;
                        case "port": if (isNum && n >= 5554 && n <= 5682 && n % 2 == 0) c.Port = n; break;
                        case "alpha": if (isNum) c.Alpha = Math.Max(26, Math.Min(255, n)); break;
                        case "topmost": c.TopMost = b; break;
                        case "x": if (isNum) c.X = n; break;
                        case "y": if (isNum) c.Y = n; break;
                        case "w": if (isNum) c.W = n; break;
                        case "h": if (isNum) c.H = n; break;
                        case "title": if (v.Length > 0) c.Title = v; break;
                        case "icon": c.Icon = v; break;
                        case "ram_mb": if (isNum) c.RamMB = Math.Max(1024, Math.Min(16384, n)); break;
                        case "cores": if (isNum) c.Cores = Math.Max(1, Math.Min(16, n)); break;
                        case "fit_resolution": c.FitResolution = b; break;
                        case "three_button_nav": c.ThreeButtonNav = b; break;
                        case "max_fps": if (isNum) c.MaxFps = Math.Max(10, Math.Min(120, n)); break;
                        case "show_welcome": c.ShowWelcome = b; break;
                        case "language": c.Language = v.ToLowerInvariant(); break;
                    }
                }
            }
            catch { }
            return c;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                var lines = new List<string>();
                lines.Add(L.T("# Clareme 설정 파일. 대부분은 트레이 메뉴의 [설정] 에서 바꿀 수 있습니다.", "# Clareme settings. Most of these can be changed from the tray menu > Settings."));
                lines.Add("sdk=" + Sdk);
                lines.Add("avd=" + Avd);
                lines.Add("port=" + Port);
                lines.Add("alpha=" + Alpha);
                lines.Add("topmost=" + (TopMost ? 1 : 0));
                lines.Add("x=" + X); lines.Add("y=" + Y); lines.Add("w=" + W); lines.Add("h=" + H);
                lines.Add("title=" + Title);
                lines.Add("icon=" + Icon);
                lines.Add("ram_mb=" + RamMB);
                lines.Add("cores=" + Cores);
                lines.Add("fit_resolution=" + (FitResolution ? 1 : 0));
                lines.Add("three_button_nav=" + (ThreeButtonNav ? 1 : 0));
                lines.Add("max_fps=" + MaxFps);
                lines.Add("show_welcome=" + (ShowWelcome ? 1 : 0));
                lines.Add("language=" + Language);
                File.WriteAllLines(FilePath, lines.ToArray(), new UTF8Encoding(false));
            }
            catch { }
        }
    }

    // ------------------------------------------------------------------
    // 경로와 외부 도구 호출
    // ------------------------------------------------------------------
    static class Env
    {
        public static string AppDir = Path.GetDirectoryName(Application.ExecutablePath);

        public static string SdkRoot(Config c)
        {
            if (c.Sdk.Length > 0) return c.Sdk;
            foreach (var v in new[] { "ANDROID_HOME", "ANDROID_SDK_ROOT" })
            {
                var p = Environment.GetEnvironmentVariable(v);
                if (!string.IsNullOrEmpty(p) && Directory.Exists(p)) return p;
            }
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Android\\Sdk");
        }
        public static string Adb(Config c) { return Path.Combine(SdkRoot(c), "platform-tools\\adb.exe"); }
        public static string Emulator(Config c) { return Path.Combine(SdkRoot(c), "emulator\\emulator.exe"); }
        public static string Scrcpy() { return Path.Combine(AppDir, "scrcpy\\scrcpy.exe"); }

        // 가상기기 설정 파일(config.ini) 위치: <avd>.ini 의 path= 를 우선 따른다
        public static string AvdConfig(Config c)
        {
            string home = Environment.GetEnvironmentVariable("ANDROID_AVD_HOME");
            if (string.IsNullOrEmpty(home))
            {
                string user = Environment.GetEnvironmentVariable("ANDROID_USER_HOME");
                if (string.IsNullOrEmpty(user)) user = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".android");
                home = Path.Combine(user, "avd");
            }
            string ini = Path.Combine(home, c.Avd + ".ini");
            string dir = Path.Combine(home, c.Avd + ".avd");
            try
            {
                if (File.Exists(ini))
                    foreach (var line in File.ReadAllLines(ini))
                        if (line.StartsWith("path=") && Directory.Exists(line.Substring(5))) { dir = line.Substring(5); break; }
            }
            catch { }
            return Path.Combine(dir, "config.ini");
        }

        public static string Run(string exe, string args, int timeoutMs)
        {
            try
            {
                var p = new ProcessStartInfo(exe, args);
                p.UseShellExecute = false; p.CreateNoWindow = true;
                p.RedirectStandardOutput = true; p.RedirectStandardError = true;
                p.StandardOutputEncoding = Encoding.UTF8;
                using (var pr = Process.Start(p))
                {
                    var err = pr.StandardError.ReadToEndAsync();
                    string s = pr.StandardOutput.ReadToEnd();
                    pr.WaitForExit(timeoutMs);
                    return s + err.Result;
                }
            }
            catch { return ""; }
        }

        public static string Adb(Config c, string args) { return Run(Adb(c), "-s " + c.Serial + " " + args, 20000); }

        // 가상기기 config.ini 의 키 값을 바꾼다 (없으면 추가)
        public static bool SetAvdValues(Config c, Dictionary<string, string> values)
        {
            string path = AvdConfig(c);
            if (!File.Exists(path)) return false;
            var lines = new List<string>(File.ReadAllLines(path));
            foreach (var kv in values)
            {
                lines.RemoveAll(delegate (string l) { return l.StartsWith(kv.Key + "="); });
                lines.Add(kv.Key + "=" + kv.Value);
            }
            File.WriteAllLines(path, lines.ToArray(), Encoding.ASCII);
            return true;
        }

        // 이 가상기기를 돌리는 qemu 프로세스만 찾는다 (다른 에뮬레이터는 건드리지 않음)
        public static List<int> OurQemuPids(Config c)
        {
            var r = new List<int>();
            try
            {
                using (var s = new ManagementObjectSearcher("SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name LIKE 'qemu-system%'"))
                    foreach (ManagementObject o in s.Get())
                    {
                        string cl = (o["CommandLine"] as string) ?? "";
                        if (cl.Contains("-avd " + c.Avd + " ") || cl.EndsWith("-avd " + c.Avd) || cl.Contains("-port " + c.Port))
                            r.Add(Convert.ToInt32(o["ProcessId"]));
                    }
            }
            catch { }
            return r;
        }
    }

    // ------------------------------------------------------------------
    // Win32
    // ------------------------------------------------------------------
    static class W
    {
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int idx);
        [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int idx, int v);
        [DllImport("user32.dll")] public static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte alpha, uint flags);
        [DllImport("user32.dll")] public static extern bool GetLayeredWindowAttributes(IntPtr h, out uint key, out byte alpha, out uint flags);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(POINT p);
        [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr h, uint flags);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vk);
        [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] public static extern IntPtr SetWindowsHookEx(int id, LowLevelMouseProc fn, IntPtr mod, uint tid);
        [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("kernel32.dll")] public static extern IntPtr GetModuleHandle(string name);

        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] public struct MSLLHOOKSTRUCT { public POINT pt; public uint data, flags, time; public IntPtr extra; }
        public delegate IntPtr LowLevelMouseProc(int code, IntPtr w, IntPtr l);

        public const int GWL_EXSTYLE = -20, WS_EX_LAYERED = 0x80000, WS_EX_TOPMOST = 0x8;
        public const uint MOD_ALT = 1, MOD_CONTROL = 2, MOD_SHIFT = 4, MOD_NOREPEAT = 0x4000;
        public const uint SWP_NOSIZE = 1, SWP_NOMOVE = 2, SWP_NOZORDER = 4, SWP_NOACTIVATE = 0x10;
        public static readonly IntPtr TOPMOST = new IntPtr(-1), NOTOPMOST = new IntPtr(-2);
    }

    // ------------------------------------------------------------------
    // 본체: 트레이에 상주하며 scrcpy 창을 관리
    // ------------------------------------------------------------------
    class App : Form
    {
        Config cfg;
        Process scrcpyProc;
        IntPtr win = IntPtr.Zero;
        NotifyIcon tray;
        Icon appIcon, customIcon;
        IntPtr hook = IntPtr.Zero;
        W.LowLevelMouseProc hookProc;
        System.Windows.Forms.Timer watch;
        bool dragging, dragResize, resizeL, resizeR, resizeB, quitting;
        W.POINT dragStart; W.RECT winStart;
        W.RECT lockRect; DateTime lockUntil = DateTime.MinValue; int fitSeq;
        const int Step = 38; // 투명도 한 단계 ≈ 15%

        [STAThread]
        static void Main(string[] args)
        {
            bool fresh;
            using (var m = new Mutex(true, "Clareme_single_instance", out fresh))
            {
                if (!fresh) { MessageBox.Show(L.T("Clareme 가 이미 실행 중입니다. 트레이 아이콘을 확인하세요.", "Clareme is already running. Check the tray icon."), "Clareme"); return; }
                W.SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.Run(new App());
            }
        }

        App()
        {
            ShowInTaskbar = false; WindowState = FormWindowState.Minimized;
            FormBorderStyle = FormBorderStyle.FixedToolWindow; Opacity = 0; Size = new Size(1, 1);
            cfg = Config.Load();
            L.Set(cfg.Language);
            try { appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { appIcon = SystemIcons.Application; }

            tray = new NotifyIcon();
            tray.Icon = appIcon; tray.Text = "Clareme";
            var menu = new ContextMenuStrip();
            var op = new ToolStripMenuItem(L.T("투명도", "Opacity"));
            foreach (int pct in new[] { 100, 85, 70, 55, 40, 25 })
            {
                int a = (int)Math.Round(pct * 255 / 100.0);
                op.DropDownItems.Add(pct + "%", null, delegate { SetAlpha(a); });
            }
            menu.Items.Add(op);
            menu.Items.Add(L.T("항상 위 켜기/끄기", "Toggle always on top"), null, delegate { ToggleTop(); });
            menu.Items.Add(L.T("설정...", "Settings..."), null, delegate { OpenSettings(); });
            menu.Items.Add(L.T("단축키 보기", "Shortcuts"), null, delegate { ShowHelp(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(L.T("창만 닫기 (안드로이드는 계속 실행)", "Close window only (keep Android running)"), null, delegate { Quit(false); });
            menu.Items.Add(L.T("종료", "Quit"), null, delegate { QuickQuit(); });
            tray.ContextMenuStrip = menu;
            tray.DoubleClick += delegate { if (win != IntPtr.Zero) { W.ShowWindow(win, 9); ApplyTop(); } };
            tray.Visible = true;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Hide();
            Reg(1, W.MOD_CONTROL | W.MOD_ALT, Keys.Up);
            Reg(2, W.MOD_CONTROL | W.MOD_ALT, Keys.Down);
            Reg(3, W.MOD_CONTROL | W.MOD_ALT | W.MOD_NOREPEAT, Keys.T);
            Reg(4, W.MOD_CONTROL | W.MOD_ALT | W.MOD_NOREPEAT, Keys.Q);
            Reg(5, W.MOD_CONTROL | W.MOD_ALT, Keys.Oemplus);
            Reg(6, W.MOD_CONTROL | W.MOD_ALT, Keys.OemMinus);
            Reg(7, W.MOD_CONTROL | W.MOD_ALT | W.MOD_NOREPEAT, Keys.H);
            Reg(8, W.MOD_CONTROL | W.MOD_SHIFT | W.MOD_NOREPEAT, Keys.Q);
            hookProc = MouseHook;
            hook = W.SetWindowsHookEx(14, hookProc, W.GetModuleHandle(null), 0);

            string problem = CheckSetup();
            if (problem != null)
            {
                MessageBox.Show(problem, L.T("Clareme 준비가 안 됐습니다", "Clareme is not set up yet"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                Quit(false); return;
            }
            var t = new Thread(StartAll); t.IsBackground = true; t.Start();
        }

        List<string> failedKeys = new List<string>();
        void Reg(int id, uint mod, Keys k)
        {
            if (!W.RegisterHotKey(Handle, id, mod, (uint)k))
            {
                string s = ((mod & W.MOD_CONTROL) != 0 ? "Ctrl+" : "") + ((mod & W.MOD_ALT) != 0 ? "Alt+" : "") + ((mod & W.MOD_SHIFT) != 0 ? "Shift+" : "") + k;
                failedKeys.Add(s);
            }
        }

        string CheckSetup()
        {
            if (!File.Exists(Env.Emulator(cfg)) || !File.Exists(Env.Adb(cfg)))
                return L.T("Android SDK(에뮬레이터)를 찾지 못했습니다.\n\n찾아본 위치: ", "Android SDK (emulator) was not found.\n\nLooked in: ") + Env.SdkRoot(cfg) +
                       L.T("\n\nClareme 폴더의 setup.ps1 을 먼저 실행해 주세요.", "\n\nPlease run setup.ps1 in the Clareme folder first.");
            if (!File.Exists(Env.Scrcpy()))
                return L.T("scrcpy 를 찾지 못했습니다.\n\n찾아본 위치: ", "scrcpy was not found.\n\nLooked in: ") + Env.Scrcpy() + L.T("\n\nsetup.ps1 을 실행하면 자동으로 받습니다.", "\n\nRunning setup.ps1 downloads it automatically.");
            if (!File.Exists(Env.AvdConfig(cfg)))
                return L.T("가상기기 '", "Virtual device '") + cfg.Avd + L.T("' 가 없습니다.\n\nsetup.ps1 을 실행하거나, 설정 파일(", "' does not exist.\n\nRun setup.ps1, or check avd= in the settings file (") + Config.FilePath + L.T(")의 avd= 를 확인해 주세요.", ").");
            return null;
        }

        void Tip(string msg) { try { tray.ShowBalloonTip(2500, "Clareme", msg, ToolTipIcon.Info); } catch { } }
        void Ui(Action a) { try { if (!IsDisposed) BeginInvoke(a); } catch { } }

        // ---------------- 시작 ----------------
        void StartAll()
        {
            try
            {
                bool running = Env.Run(Env.Adb(cfg), "devices", 15000).Contains(cfg.Serial + "\tdevice");
                if (!running)
                {
                    Ui(delegate { Tip(L.T("안드로이드를 켜는 중입니다… (보통 20~40초)", "Starting Android... (usually 20-40 seconds)")); });
                    var psi = new ProcessStartInfo(Env.Emulator(cfg),
                        "-avd " + cfg.Avd + " -port " + cfg.Port + " -no-window -no-boot-anim -no-audio -no-snapshot");
                    psi.UseShellExecute = false; psi.CreateNoWindow = true;
                    psi.WorkingDirectory = Path.GetDirectoryName(Env.Emulator(cfg));
                    Process.Start(psi);
                }
                bool booted = false;
                for (int i = 0; i < 90 && !booted; i++)
                {
                    booted = Env.Adb(cfg, "shell getprop sys.boot_completed").Trim() == "1";
                    if (!booted) Thread.Sleep(2000);
                }
                if (!booted)
                {
                    Ui(delegate { MessageBox.Show(L.T("안드로이드가 3분 안에 켜지지 않았습니다.\n\n윈도우 기능의 '하이퍼바이저 플랫폼'이 켜져 있는지 확인해 주세요.", "Android did not start within 3 minutes.\n\nMake sure the Windows feature 'Windows Hypervisor Platform' is enabled."), "Clareme"); Quit(true); });
                    return;
                }
                if (cfg.ThreeButtonNav)
                    Env.Adb(cfg, "shell cmd overlay enable-exclusive --category com.android.internal.systemui.navbar.threebutton");

                string args = "-s " + cfg.Serial + " --window-borderless --window-title=\"" + cfg.Title.Replace("\"", "") + "\"" +
                              " --no-audio --max-fps=" + cfg.MaxFps + " --video-bit-rate=6M --stay-awake";
                if (cfg.W > 0 && cfg.H > 0)
                    args += string.Format(" --window-x={0} --window-y={1} --window-width={2} --window-height={3}", cfg.X, cfg.Y, cfg.W, cfg.H);
                else
                    args += " --window-height=" + (int)(Screen.PrimaryScreen.WorkingArea.Height * 0.8);
                var sp = new ProcessStartInfo(Env.Scrcpy(), args);
                sp.UseShellExecute = false; sp.CreateNoWindow = true;
                sp.WorkingDirectory = Path.GetDirectoryName(Env.Scrcpy());
                sp.EnvironmentVariables["ADB"] = Env.Adb(cfg);
                scrcpyProc = Process.Start(sp);
                for (int i = 0; i < 100 && win == IntPtr.Zero; i++)
                {
                    Thread.Sleep(200);
                    scrcpyProc.Refresh();
                    if (scrcpyProc.HasExited) break;
                    win = scrcpyProc.MainWindowHandle;
                }
                Ui(OnWindowReady);
            }
            catch (Exception ex)
            {
                Ui(delegate { MessageBox.Show(L.T("시작하지 못했습니다: ", "Failed to start: ") + ex.Message, "Clareme"); Quit(false); });
            }
        }

        void OnWindowReady()
        {
            if (win == IntPtr.Zero) { MessageBox.Show(L.T("화면 창을 띄우지 못했습니다.", "Could not open the screen window."), "Clareme"); Quit(false); return; }
            ApplyAlpha(); ApplyTop(); ApplyIcon(); FitAndroid();
            watch = new System.Windows.Forms.Timer(); watch.Interval = 250;
            watch.Tick += delegate
            {
                if (scrcpyProc.HasExited || !W.IsWindow(win)) { Quit(false); return; }
                Enforce();
            };
            watch.Start();
            if (failedKeys.Count > 0)
                Tip(L.T("다른 프로그램이 쓰고 있어 등록하지 못한 단축키: ", "Shortcuts already used by another program (not registered): ") + string.Join(", ", failedKeys.ToArray()));
            else if (cfg.ShowWelcome)
            {
                Tip(L.T("Ctrl+Alt+H 로 단축키를, 트레이 아이콘 오른쪽 클릭으로 설정을 볼 수 있습니다.", "Press Ctrl+Alt+H for shortcuts. Right-click the tray icon for settings."));
                cfg.ShowWelcome = false; cfg.Save();
            }
        }

        // ---------------- 창 조절 ----------------
        void SetAlpha(int a)
        {
            cfg.Alpha = Math.Max(26, Math.Min(255, a)); ApplyAlpha();
            ShowOsd(L.T("투명도 ", "Opacity ") + (int)Math.Round(cfg.Alpha * 100.0 / 255) + "%");
        }
        void ApplyAlpha()
        {
            if (win == IntPtr.Zero) return;
            W.SetWindowLong(win, W.GWL_EXSTYLE, W.GetWindowLong(win, W.GWL_EXSTYLE) | W.WS_EX_LAYERED);
            W.SetLayeredWindowAttributes(win, 0, (byte)cfg.Alpha, 2);
        }
        void ToggleTop() { cfg.TopMost = !cfg.TopMost; ApplyTop(); ShowOsd(cfg.TopMost ? L.T("항상 위: 켬", "Always on top: on") : L.T("항상 위: 끔", "Always on top: off")); }
        void ApplyTop()
        {
            if (win != IntPtr.Zero)
                W.SetWindowPos(win, cfg.TopMost ? W.TOPMOST : W.NOTOPMOST, 0, 0, 0, 0, W.SWP_NOMOVE | W.SWP_NOSIZE | W.SWP_NOACTIVATE);
        }
        void ApplyIcon()
        {
            try
            {
                if (customIcon != null) { customIcon.Dispose(); customIcon = null; }
                if (cfg.Icon.Length > 0 && File.Exists(cfg.Icon)) customIcon = Icon.ExtractAssociatedIcon(cfg.Icon);
                Icon ic = customIcon ?? appIcon;
                if (win != IntPtr.Zero)
                {
                    W.SendMessage(win, 0x80, new IntPtr(0), ic.Handle);
                    W.SendMessage(win, 0x80, new IntPtr(1), ic.Handle);
                }
                tray.Icon = ic;
            }
            catch { }
            tray.Text = cfg.Title.Length > 60 ? cfg.Title.Substring(0, 60) : cfg.Title;
        }

        // scrcpy 가 창 속성을 되돌리므로 주기적으로 다시 적용한다
        void Enforce()
        {
            if (win == IntPtr.Zero) return;
            int ex = W.GetWindowLong(win, W.GWL_EXSTYLE);
            uint k, f; byte a;
            if ((ex & W.WS_EX_LAYERED) == 0 || !W.GetLayeredWindowAttributes(win, out k, out a, out f) || a != cfg.Alpha || (f & 2) == 0) ApplyAlpha();
            if (((ex & W.WS_EX_TOPMOST) != 0) != cfg.TopMost) ApplyTop();
            if (!dragging && DateTime.Now < lockUntil)
            {
                W.RECT r; W.GetWindowRect(win, out r);
                if (r.L != lockRect.L || r.T != lockRect.T || r.R != lockRect.R || r.B != lockRect.B)
                    W.SetWindowPos(win, IntPtr.Zero, lockRect.L, lockRect.T, lockRect.R - lockRect.L, lockRect.B - lockRect.T, W.SWP_NOZORDER | W.SWP_NOACTIVATE);
            }
        }

        void Scale(double f)
        {
            if (win == IntPtr.Zero) return;
            W.RECT r; W.GetWindowRect(win, out r);
            int nw = (int)((r.R - r.L) * f), nh = (int)((r.B - r.T) * f);
            if (nh < 200 || nh > 4000) return;
            W.SetWindowPos(win, IntPtr.Zero, r.L, r.T, nw, nh, W.SWP_NOZORDER | W.SWP_NOACTIVATE);
        }

        void ResizeFree(int dx, int dy)
        {
            int w0 = winStart.R - winStart.L, h0 = winStart.B - winStart.T;
            int nw = Math.Max(200, Math.Min(5000, w0 + (resizeR ? dx : (resizeL ? -dx : 0))));
            int nh = Math.Max(200, Math.Min(4000, h0 + (resizeB ? dy : 0)));
            int nx = resizeL ? winStart.R - nw : winStart.L;
            W.SetWindowPos(win, IntPtr.Zero, nx, winStart.T, nw, nh, W.SWP_NOZORDER | W.SWP_NOACTIVATE);
        }

        // 창 비율에 맞춰 안드로이드 해상도를 바꾼다 (짧은 변 1080 기준)
        void FitAndroid()
        {
            if (win == IntPtr.Zero || !cfg.FitResolution) return;
            W.RECT r; W.GetWindowRect(win, out r);
            int w = r.R - r.L, h = r.B - r.T;
            if (w < 50 || h < 50) return;
            int aw, ah;
            if (w <= h) { aw = 1080; ah = (int)Math.Round(1080.0 * h / w); }
            else { ah = 1080; aw = (int)Math.Round(1080.0 * w / h); }
            aw &= ~1; ah &= ~1;
            lockRect = r; lockUntil = DateTime.Now.AddSeconds(4);
            int seq = ++fitSeq;
            var t = new Thread(delegate ()
            {
                Thread.Sleep(150);
                if (seq != fitSeq) return;
                Env.Adb(cfg, "shell wm size " + aw + "x" + ah);
            });
            t.IsBackground = true; t.Start();
        }

        Form osd; Label osdLabel; System.Windows.Forms.Timer osdTimer;
        void ShowOsd(string text)
        {
            if (win == IntPtr.Zero) return;
            if (osd == null)
            {
                osd = new Form();
                osd.FormBorderStyle = FormBorderStyle.None; osd.ShowInTaskbar = false; osd.TopMost = true;
                osd.StartPosition = FormStartPosition.Manual; osd.BackColor = Color.FromArgb(30, 30, 30); osd.Opacity = 0.85;
                osdLabel = new Label(); osdLabel.Dock = DockStyle.Fill; osdLabel.ForeColor = Color.White;
                osdLabel.Font = new Font("Malgun Gothic", 14, FontStyle.Bold); osdLabel.TextAlign = ContentAlignment.MiddleCenter;
                osd.Controls.Add(osdLabel);
                osdTimer = new System.Windows.Forms.Timer(); osdTimer.Interval = 1000;
                osdTimer.Tick += delegate { osdTimer.Stop(); osd.Hide(); };
            }
            osdLabel.Text = text;
            W.RECT r; W.GetWindowRect(win, out r);
            int w = 240, h = 56;
            osd.Bounds = new Rectangle((r.L + r.R - w) / 2, r.T + (r.B - r.T) / 2 - h / 2, w, h);
            if (!osd.Visible) osd.Show();
            W.SetWindowPos(osd.Handle, W.TOPMOST, 0, 0, 0, 0, W.SWP_NOMOVE | W.SWP_NOSIZE | W.SWP_NOACTIVATE);
            osdTimer.Stop(); osdTimer.Start();
        }

        void ShowHelp()
        {
            MessageBox.Show(L.T(
                "Ctrl+Alt+↑ / ↓ 또는 Ctrl+Alt+휠 : 투명도\n" +
                "상단바 드래그 (또는 Ctrl+Alt+드래그) : 창 이동\n" +
                "왼쪽·오른쪽·아래 가장자리 드래그 : 크기 조절\n" +
                "Ctrl+Alt+ = / - : 창 크게 / 작게\n" +
                "Ctrl+Alt+T : 항상 위 켜기/끄기\n" +
                "Ctrl+Alt+Q : 종료\n" +
                "Ctrl+Shift+Q : 빠른 종료 (창이 즉시 사라짐)\n" +
                "Ctrl+Alt+H : 이 도움말\n\n" +
                "안드로이드 뒤로 가기: 마우스 오른쪽 클릭 / Alt+B\n" +
                "홈: 마우스 가운데 클릭 / Alt+H\n" +
                "최근 앱: Alt+S   알림창: Alt+N\n\n" +
                "설정 파일: ",
                "Ctrl+Alt+Up / Down or Ctrl+Alt+Wheel : opacity\n" +
                "Drag the status bar (or Ctrl+Alt+drag) : move window\n" +
                "Drag the left / right / bottom edge : resize\n" +
                "Ctrl+Alt+ = / - : bigger / smaller\n" +
                "Ctrl+Alt+T : toggle always on top\n" +
                "Ctrl+Alt+Q : quit\n" +
                "Ctrl+Shift+Q : quick quit (window disappears at once)\n" +
                "Ctrl+Alt+H : this help\n\n" +
                "Android Back: right click / Alt+B\n" +
                "Home: middle click / Alt+H\n" +
                "Recent apps: Alt+S   Notifications: Alt+N\n\n" +
                "Settings file: ") + Config.FilePath,
                L.T("Clareme 단축키", "Clareme Shortcuts"));
        }

        void OpenSettings()
        {
            using (var f = new SettingsForm(cfg))
            {
                if (f.ShowDialog() != DialogResult.OK) return;
                cfg.Save();
                ApplyIcon(); ApplyAlpha(); ApplyTop();
                if (cfg.ThreeButtonNav)
                    ThreadPool.QueueUserWorkItem(delegate { Env.Adb(cfg, "shell cmd overlay enable-exclusive --category com.android.internal.systemui.navbar.threebutton"); });
                else
                    ThreadPool.QueueUserWorkItem(delegate { Env.Adb(cfg, "shell cmd overlay enable-exclusive --category com.android.internal.systemui.navbar.gestural"); });
                if (!cfg.FitResolution)
                    ThreadPool.QueueUserWorkItem(delegate { Env.Adb(cfg, "shell wm size reset"); });
                else FitAndroid();

                if (f.HardwareChanged)
                {
                    var d = new Dictionary<string, string>();
                    d["hw.ramSize"] = cfg.RamMB + "M";
                    d["hw.cpu.ncore"] = cfg.Cores.ToString();
                    if (!Env.SetAvdValues(cfg, d)) { MessageBox.Show(L.T("가상기기 설정 파일을 찾지 못했습니다:\n", "Virtual device config file not found:\n") + Env.AvdConfig(cfg), "Clareme"); return; }
                    MessageBox.Show(L.T("램·CPU 설정을 저장했습니다.\n안드로이드를 다시 시작하면 적용됩니다.\n\nClareme 를 종료한 뒤 다시 실행해 주세요.", "RAM/CPU settings saved.\nThey take effect when Android restarts.\n\nPlease quit and start Clareme again."), "Clareme");
                }
                if (f.TitleChanged)
                    MessageBox.Show(L.T("창 이름은 다음 실행부터 바뀝니다.", "The window title changes from the next launch."), "Clareme");
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312)
            {
                switch (m.WParam.ToInt32())
                {
                    case 1: SetAlpha(cfg.Alpha + Step); break;
                    case 2: SetAlpha(cfg.Alpha - Step); break;
                    case 3: ToggleTop(); break;
                    case 4: QuickQuit(); break;
                    case 5: Scale(1.1); break;
                    case 6: Scale(1 / 1.1); break;
                    case 7: ShowHelp(); break;
                    case 8: QuickQuit(); break;
                }
            }
            base.WndProc(ref m);
        }

        // ---------------- 마우스: 상단바 이동, 가장자리 크기 조절, Ctrl+Alt+휠 투명도 ----------------
        IntPtr MouseHook(int code, IntPtr w, IntPtr l)
        {
            if (code >= 0 && win != IntPtr.Zero)
            {
                var d = (W.MSLLHOOKSTRUCT)Marshal.PtrToStructure(l, typeof(W.MSLLHOOKSTRUCT));
                int msg = w.ToInt32();
                bool mods = (W.GetAsyncKeyState(0x11) & 0x8000) != 0 && (W.GetAsyncKeyState(0x12) & 0x8000) != 0;
                bool overWin = (msg == 0x0201 || msg == 0x020A) && W.GetAncestor(W.WindowFromPoint(d.pt), 2) == win;

                if (msg == 0x020A && mods && overWin)
                {
                    short delta = (short)(d.data >> 16);
                    int na = cfg.Alpha + (delta > 0 ? Step : -Step);
                    Ui(delegate { SetAlpha(na); });
                    return new IntPtr(1);
                }
                if (msg == 0x0201 && overWin)
                {
                    W.RECT r; W.GetWindowRect(win, out r);
                    int bar = Math.Max(20, (int)((r.B - r.T) * 0.03));
                    const int edge = 12;
                    resizeL = d.pt.X - r.L < edge;
                    resizeR = r.R - d.pt.X < edge;
                    resizeB = r.B - d.pt.Y < edge;
                    bool resizing = resizeL || resizeR || resizeB;
                    if (resizing || mods || d.pt.Y - r.T < bar)
                    {
                        dragging = true; dragResize = resizing && !mods;
                        dragStart = d.pt; winStart = r;
                        return new IntPtr(1);
                    }
                }
                if (dragging && msg == 0x0200)
                {
                    // 이동 이벤트는 삼키지 않는다 (삼키면 커서가 움직이지 않음)
                    int dx = d.pt.X - dragStart.X, dy = d.pt.Y - dragStart.Y;
                    if (dragResize) ResizeFree(dx, dy);
                    else W.SetWindowPos(win, IntPtr.Zero, winStart.L + dx, winStart.T + dy, 0, 0, W.SWP_NOSIZE | W.SWP_NOZORDER | W.SWP_NOACTIVATE);
                }
                if (dragging && msg == 0x0202)
                {
                    dragging = false;
                    if (dragResize) Ui(FitAndroid);
                    return new IntPtr(1);
                }
            }
            return W.CallNextHookEx(hook, code, w, l);
        }

        // ---------------- 종료 ----------------
        void RememberWindow()
        {
            if (win != IntPtr.Zero && W.IsWindow(win))
            {
                W.RECT r; W.GetWindowRect(win, out r);
                cfg.X = r.L; cfg.Y = r.T; cfg.W = r.R - r.L; cfg.H = r.B - r.T;
            }
            cfg.Save();
        }

        void Cleanup()
        {
            if (watch != null) watch.Stop();
            if (hook != IntPtr.Zero) { W.UnhookWindowsHookEx(hook); hook = IntPtr.Zero; }
            for (int i = 1; i <= 8; i++) W.UnregisterHotKey(Handle, i);
            tray.Visible = false;
        }

        // 창만 닫거나(안드로이드 유지) 안드로이드까지 끈다
        void Quit(bool stopAndroid)
        {
            if (quitting) return; quitting = true;
            RememberWindow();
            try { if (scrcpyProc != null && !scrcpyProc.HasExited) scrcpyProc.Kill(); } catch { }
            if (stopAndroid) Env.Adb(cfg, "emu kill");
            Cleanup();
            tray.Dispose();
            Application.Exit();
        }

        // 빠른 종료: 창·트레이를 즉시 없애고, 안드로이드는 보이지 않게 정상 종료한다.
        // (바로 죽이면 디스크 기록이 덜 끝나 최근 변경이 날아갈 수 있어서 정상 종료를 먼저 시도)
        void QuickQuit()
        {
            if (quitting) return; quitting = true;
            if (win != IntPtr.Zero) W.ShowWindow(win, 0);
            if (osd != null) osd.Hide();
            RememberWindow();
            Cleanup();
            try { if (scrcpyProc != null && !scrcpyProc.HasExited) scrcpyProc.Kill(); } catch { }
            var t = new Thread(delegate ()
            {
                Env.Adb(cfg, "emu kill");
                for (int i = 0; i < 40; i++)
                {
                    if (Env.OurQemuPids(cfg).Count == 0) break;
                    Thread.Sleep(500);
                    if (i == 39)
                        foreach (int pid in Env.OurQemuPids(cfg)) { try { Process.GetProcessById(pid).Kill(); } catch { } }
                }
                Environment.Exit(0);
            });
            t.IsBackground = false; t.Start();
        }
    }

    // ------------------------------------------------------------------
    // 설정 창
    // ------------------------------------------------------------------
    class SettingsForm : Form
    {
        Config c;
        NumericUpDown ram, cores, fps;
        TrackBar alpha;
        TextBox title, icon;
        CheckBox top, fit, nav;
        public bool HardwareChanged, TitleChanged;

        public SettingsForm(Config cfg)
        {
            c = cfg;
            Text = L.T("Clareme 설정", "Clareme Settings");
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Malgun Gothic", 9);
            // 화면 배율(125%, 150% …)이 달라도 겹치지 않도록 칸 배치(TableLayoutPanel)로 자동 정렬한다.
            AutoScaleMode = AutoScaleMode.None;
            using (var g = CreateGraphics()) dpi = g.DpiX / 96f;
            AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;

            grid = new TableLayoutPanel();
            grid.ColumnCount = 2; grid.AutoSize = true; grid.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            grid.Padding = new Padding(S(12), S(10), S(16), S(12));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            Controls.Add(grid);

            Section(L.T("안드로이드 (다시 시작하면 적용)", "Android (applies after restart)"));
            ram = Num(L.T("램 (MB)", "RAM (MB)"), 1024, Math.Min(16384, (int)(TotalRamMB() * 0.75) / 512 * 512), 512, c.RamMB,
                      L.T("PC 램 ", "PC RAM ") + (TotalRamMB() / 1024) + L.T("GB · 일반 앱 2048, 가벼운 게임 4096 권장", "GB · 2048 for most apps, 4096 for light games"));
            cores = Num(L.T("CPU 코어", "CPU cores"), 1, Math.Max(1, Environment.ProcessorCount), 1, c.Cores,
                        L.T("PC 논리 코어 ", "PC logical cores: ") + Environment.ProcessorCount + L.T("개 · 보통 2~4 권장", " · 2-4 recommended"));
            nav = Check(L.T("3버튼 내비게이션 (◁ ○ □)", "3-button navigation (◁ ○ □)"), c.ThreeButtonNav);
            fit = Check(L.T("창 모양에 맞춰 안드로이드 해상도 조정", "Fit Android resolution to window shape"), c.FitResolution);

            Section(L.T("창", "Window"));
            alpha = new TrackBar(); alpha.Minimum = 10; alpha.Maximum = 100; alpha.TickFrequency = 10;
            alpha.Value = Math.Max(10, (int)Math.Round(c.Alpha * 100.0 / 255));
            alpha.Width = S(290); alpha.AutoSize = true;
            Row(L.T("투명도", "Opacity"), alpha);
            fps = Num(L.T("최대 프레임", "Max FPS"), 10, 120, 10, c.MaxFps, L.T("낮을수록 가벼움 · 일반 앱은 30이면 충분", "Lower is lighter · 30 is enough for most apps"));
            top = Check(L.T("항상 위에 표시", "Always on top"), c.TopMost);
            title = new TextBox(); title.Text = c.Title; title.Width = S(290);
            Row(L.T("창 이름", "Window title"), title);

            var iconRow = Flow(FlowDirection.LeftToRight);
            icon = new TextBox(); icon.Text = c.Icon; icon.Width = S(208); icon.Margin = new Padding(0, S(2), S(6), 0);
            var browse = new Button(); browse.Text = L.T("찾기", "Browse"); browse.AutoSize = true; browse.MinimumSize = new Size(S(76), 0); browse.Margin = Padding.Empty;
            iconRow.Controls.Add(icon); iconRow.Controls.Add(browse);
            Row(L.T("아이콘 (선택)", "Icon (optional)"), iconRow);
            browse.Click += delegate
            {
                using (var d = new OpenFileDialog())
                {
                    d.Filter = L.T("아이콘·프로그램 (*.ico;*.exe)|*.ico;*.exe", "Icons and programs (*.ico;*.exe)|*.ico;*.exe");
                    if (d.ShowDialog(this) == DialogResult.OK) icon.Text = d.FileName;
                }
            };

            var buttons = Flow(FlowDirection.RightToLeft);
            buttons.Anchor = AnchorStyles.Right; buttons.Margin = new Padding(0, S(14), 0, 0);
            var cancel = new Button(); cancel.Text = L.T("취소", "Cancel"); cancel.AutoSize = true; cancel.MinimumSize = new Size(S(84), S(30)); cancel.DialogResult = DialogResult.Cancel;
            var ok = new Button(); ok.Text = L.T("저장", "Save"); ok.AutoSize = true; ok.MinimumSize = new Size(S(84), S(30)); ok.Click += OnSave;
            cancel.Margin = Padding.Empty; ok.Margin = new Padding(0, 0, S(8), 0);
            buttons.Controls.Add(cancel); buttons.Controls.Add(ok);
            Span(buttons);
            AcceptButton = ok; CancelButton = cancel;
        }

        float dpi = 1f;
        TableLayoutPanel grid;
        int S(int v) { return (int)Math.Round(v * dpi); }

        static int TotalRamMB()
        {
            try
            {
                using (var s = new ManagementObjectSearcher("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem"))
                    foreach (ManagementObject o in s.Get())
                        return (int)(Convert.ToUInt64(o["TotalPhysicalMemory"]) / (1024 * 1024));
            }
            catch { }
            return 8192;
        }

        FlowLayoutPanel Flow(FlowDirection dir)
        {
            var f = new FlowLayoutPanel(); f.FlowDirection = dir; f.WrapContents = false;
            f.AutoSize = true; f.AutoSizeMode = AutoSizeMode.GrowAndShrink; f.Margin = Padding.Empty;
            return f;
        }
        void Span(Control ctl)
        {
            int r = grid.RowCount; grid.RowCount = r + 1;
            grid.Controls.Add(ctl, 0, r); grid.SetColumnSpan(ctl, 2);
        }
        void Section(string text)
        {
            var l = new Label(); l.Text = text; l.Font = new Font(Font, FontStyle.Bold); l.AutoSize = true;
            l.Margin = new Padding(0, grid.RowCount == 0 ? 0 : S(12), 0, S(6));
            Span(l);
        }
        void Row(string label, Control field)
        {
            var l = new Label(); l.Text = label; l.AutoSize = true; l.Anchor = AnchorStyles.Left;
            l.Margin = new Padding(S(6), S(4), S(16), S(4));
            field.Margin = new Padding(0, S(4), 0, S(4)); field.Anchor = AnchorStyles.Left;
            int r = grid.RowCount; grid.RowCount = r + 1;
            grid.Controls.Add(l, 0, r); grid.Controls.Add(field, 1, r);
        }
        NumericUpDown Num(string label, int min, int max, int step, int val, string hint)
        {
            var n = new NumericUpDown(); n.Minimum = min; n.Maximum = Math.Max(min, max); n.Increment = step;
            n.Value = Math.Max(n.Minimum, Math.Min(n.Maximum, val)); n.Width = S(90);
            Row(label, n);
            var h = new Label(); h.Text = hint; h.ForeColor = Color.Gray; h.AutoSize = true;
            h.MaximumSize = new Size(S(300), 0);     // 길면 줄을 바꿔 창 밖으로 잘리지 않게
            h.Margin = new Padding(0, 0, 0, S(6));
            int r = grid.RowCount; grid.RowCount = r + 1;
            grid.Controls.Add(h, 1, r);
            return n;
        }
        CheckBox Check(string text, bool val)
        {
            var b = new CheckBox(); b.Text = text; b.Checked = val; b.AutoSize = true;
            b.Margin = new Padding(S(6), S(4), 0, S(2));
            Span(b);
            return b;
        }

        void OnSave(object s, EventArgs e)
        {
            HardwareChanged = (int)ram.Value != c.RamMB || (int)cores.Value != c.Cores;
            string newTitle = title.Text.Trim().Length > 0 ? title.Text.Trim() : "Clareme";
            TitleChanged = newTitle != c.Title;
            c.RamMB = (int)ram.Value; c.Cores = (int)cores.Value;
            c.ThreeButtonNav = nav.Checked; c.FitResolution = fit.Checked;
            c.Alpha = (int)Math.Round(alpha.Value * 255 / 100.0);
            c.MaxFps = (int)fps.Value; c.TopMost = top.Checked;
            c.Title = newTitle; c.Icon = icon.Text.Trim();
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}

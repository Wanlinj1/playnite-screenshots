using Playnite.SDK;
using Playnite.SDK.Events;
using Playnite.SDK.Models;
using Playnite.SDK.Plugins;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Text;
using Microsoft.Win32.SafeHandles;
using System.Windows.Controls;
using System.Windows.Input;

namespace PlayniteScreenshots
{
    public sealed class PluginEntry : GenericPlugin
    {
        private static readonly ILogger Log = LogManager.GetLogger();
        private readonly Settings settings;
        private readonly Dictionary<Guid, Session> sessions = new Dictionary<Guid, Session>();
        private Timer timer;
        private bool held;
        private int busy;
        internal volatile Options Current;
        public override Guid Id { get; } = new Guid("7881b74c-a393-4b9f-8084-361eb18f7d8a");

        public PluginEntry(IPlayniteAPI api) : base(api)
        {
            Properties = new GenericPluginProperties { HasSettings = true };
            Current = LoadPluginSettings<Options>() ?? new Options();
            var pictures = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            if (Current.Template == null)
                Current.Template = Path.Combine(Current.Folder ?? Path.Combine(pictures, "Playnite"), "{GameName}");
            else
                Current.Template = Current.Template.Replace("{Pictures}", pictures).Replace("{Name}", "{GameName}");
            settings = new Settings(this);
        }

        public override ISettings GetSettings(bool firstRunSettings) => settings;
        public override UserControl GetSettingsView(bool firstRunSettings) => settings.View();

        private sealed class Session
        {
            public Game Game;
            public int Pid;
            public string Root;
        }

        public override void OnGameStarted(OnGameStartedEventArgs args)
        {
            var game = args.Game;
            var session = new Session { Game = game, Pid = args.StartedProcessId };
            try
            {
                if (!string.IsNullOrWhiteSpace(game.InstallDirectory))
                {
                    var path = PlayniteApi.ExpandGameVariables(game, game.InstallDirectory);
                    if (Path.IsPathRooted(path) && Directory.GetParent(path.TrimEnd('\\') + "\\") != null)
                        session.Root = Path.GetFullPath(path).TrimEnd('\\') + "\\";
                }
            }
            catch (Exception ex) { Log.Warn(ex, "Cannot resolve game directory"); }
            lock (sessions)
            {
                sessions[game.Id] = session;
                if (timer == null)
                {
                    held = true;
                    timer = new Timer(CheckKey, null, 0, 12);
                }
            }
        }

        public override void OnGameStopped(OnGameStoppedEventArgs args)
        {
            lock (sessions)
            {
                sessions.Remove(args.Game.Id);
                if (sessions.Count == 0) Stop();
            }
        }

        public override void OnApplicationStopped(OnApplicationStoppedEventArgs args)
        {
            lock (sessions) Stop();
        }

        private void Stop()
        {
            timer?.Dispose();
            timer = null;
            sessions.Clear();
        }

        [DllImport("user32")] private static extern short GetAsyncKeyState(int key);
        private static bool Down(int key) => GetAsyncKeyState(key) < 0;
        private static ModifierKeys Modifiers()
        {
            var result = ModifierKeys.None;
            if (Down(16)) result |= ModifierKeys.Shift;
            if (Down(17)) result |= ModifierKeys.Control;
            if (Down(18)) result |= ModifierKeys.Alt;
            if (Down(91) || Down(92)) result |= ModifierKeys.Windows;
            return result;
        }

        [DllImport("kernel32", CharSet = CharSet.Unicode)]
        private static extern bool QueryFullProcessImageName(SafeProcessHandle process, int flags, StringBuilder path, ref int length);

        [DllImport("kernel32")]
        private static extern SafeProcessHandle OpenProcess(int access, bool inherit, int pid);

        private Session FindGame(int pid)
        {
            var exact = sessions.Values.FirstOrDefault(x => x.Pid == pid);
            if (exact != null) return exact;
            // A launcher can start the actual game in a separate process.
            // PROCESS_QUERY_LIMITED_INFORMATION also works across 32/64-bit boundaries.
            using (var process = OpenProcess(0x1000, false, pid))
            {
                var length = 32768;
                var path = new StringBuilder(length);
                if (process.IsInvalid || !QueryFullProcessImageName(process, 0, path, ref length)) return null;
                var exe = path.ToString();
                var matches = sessions.Values.Where(x => x.Root != null &&
                    exe.StartsWith(x.Root, StringComparison.OrdinalIgnoreCase)).ToList();
                return matches.Count == 1 ? matches[0] : null;
            }
        }

        private void CheckKey(object state)
        {
            try
            {
                var options = Current;
                IntPtr window;
                Session session;
                lock (sessions)
                {
                    if (timer == null || !options.Enabled) return;
                    if (!Down(KeyInterop.VirtualKeyFromKey(options.Key))) { held = false; return; }
                    if (held) return;
                    held = true;
                    if (Modifiers() != options.Modifiers) return;
                    window = Capture.GetForegroundWindow();
                    if (Capture.GetWindowThreadProcessId(window, out var pid) == 0) return;
                    session = FindGame(pid);
                    if (session == null || options.Disabled.Contains(session.Game.PluginId))
                    {
                        Log.Debug($"Screenshot skipped for foreground PID {pid}");
                        return;
                    }
                    if (Interlocked.Increment(ref busy) > 3) { Interlocked.Decrement(ref busy); return; }
                }
                try
                {
                    var time = DateTime.Now;
                    using (var frame = Capture.Read(window))
                    {
                        if (frame == null) return;
                        var path = ScreenshotPath.Resolve(options.Template, session.Game, PlayniteApi.Paths.ApplicationPath, time);
                        Capture.Save(frame, path);
                        Log.Info($"Screenshot {frame.Width}x{frame.Height} saved to {path}");
                    }
                }
                finally { Interlocked.Decrement(ref busy); }
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Screenshot failed");
            }
        }
    }
}

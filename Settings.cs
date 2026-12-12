using Playnite.SDK;
using Playnite.SDK.Plugins;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace PlayniteScreenshots
{
    public class Options
    {
        public string Folder { get; set; } // Legacy 1.0.x base directory
        public string Template { get; set; }
        public Key Key { get; set; } = Key.F12;
        public ModifierKeys Modifiers { get; set; }
        public List<Guid> Disabled { get; set; } = new List<Guid>();
        public bool Enabled { get; set; } = true;
    }

    internal sealed class Settings : ISettings
    {
        private readonly PluginEntry plugin;
        private Options draft;
        private StackPanel panel;
        public Settings(PluginEntry plugin) => this.plugin = plugin;

        public void BeginEdit()
        {
            var current = plugin.Current;
            draft = new Options { Template = current.Template, Key = current.Key, Modifiers = current.Modifiers,
                Enabled = current.Enabled, Disabled = current.Disabled.ToList() };
            Render();
        }
        public void CancelEdit() => draft = null;
        public void EndEdit()
        {
            plugin.SavePluginSettings(draft);
            plugin.Current = draft;
            draft = null;
        }
        public bool VerifySettings(out List<string> errors)
        {
            errors = new List<string>();
            try
            {
                ScreenshotPath.Resolve(draft.Template, null, plugin.PlayniteApi.Paths.ApplicationPath, DateTime.Now);
            }
            catch (Exception ex) { errors.Add(ex.Message); }
            return errors.Count == 0;
        }

        public UserControl View()
        {
            panel = new StackPanel { Margin = new Thickness(8) };
            if (draft == null) BeginEdit(); else Render();
            return new UserControl { Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } };
        }
        private void Toggle(string title, bool value, Action<bool> update)
        {
            var box = new CheckBox { Content = title, IsChecked = value, Margin = new Thickness(0,4,0,4) };
            box.Click += (s,e) => update(box.IsChecked == true);
            panel.Children.Add(box);
        }
        private void Render()
        {
            if (panel == null) return;
            panel.Children.Clear();
            Toggle("Enable the screenshot hotkey", draft.Enabled, v => draft.Enabled = v);
            string Caption() => (draft.Modifiers == ModifierKeys.None ? "" :
                new ModifierKeysConverter().ConvertToString(draft.Modifiers) + " + ") + draft.Key;
            var key = new Button { Content = Caption(), MinWidth = 160, HorizontalAlignment = HorizontalAlignment.Left };
            bool recording = false;
            key.Click += (s,e) => { key.Focus(); recording = true; key.Content = "Press a key combination…"; };
            key.LostKeyboardFocus += (s,e) => { recording = false; key.Content = Caption(); };
            key.PreviewKeyDown += (s,e) =>
            {
                if (!recording) return;
                e.Handled = true;
                var k = e.Key == Key.System ? e.SystemKey : e.Key;
                if (k == Key.LeftCtrl || k == Key.RightCtrl || k == Key.LeftAlt || k == Key.RightAlt ||
                    k == Key.LeftShift || k == Key.RightShift || k == Key.LWin || k == Key.RWin ||
                    KeyInterop.VirtualKeyFromKey(k) == 0) return;
                if (k != Key.Escape) { draft.Key = k; draft.Modifiers = Keyboard.Modifiers; }
                recording = false;
                key.Content = Caption();
            };
            panel.Children.Add(new TextBlock { Text = "Click the hotkey to change it. Press Esc to cancel.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,12,0,6) });
            panel.Children.Add(key);
            panel.Children.Add(new TextBlock { Text = "Screenshot folder template", Margin = new Thickness(0,16,0,6) });
            var row = new DockPanel();
            var folder = new TextBox { Text = draft.Template, TextWrapping = TextWrapping.Wrap };
            var browse = new Button { Content = "Browse…", Margin = new Thickness(6,0,0,0) };
            browse.Click += (s,e) =>
            {
                var path = plugin.PlayniteApi.Dialogs.SelectFolder();
                if (!string.IsNullOrEmpty(path)) folder.Text = Path.Combine(path, "{GameName}");
            };
            DockPanel.SetDock(browse,Dock.Right);
            row.Children.Add(browse);
            row.Children.Add(folder);
            panel.Children.Add(row);
            panel.Children.Add(new TextBlock { Text = @"Example: {PlayniteDir}\Screenshots\{GameName}", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,4,0,6) });
            panel.Children.Add(new TextBlock { Text = "Test configuration", FontWeight = FontWeights.Bold, Margin = new Thickness(0,12,0,6) });
            var library = plugin.PlayniteApi.Database.Games.OrderBy(g => g.Name).ToList();
            var selected = plugin.PlayniteApi.MainView.SelectedGames?.FirstOrDefault();
            var games = new ComboBox {
                ItemsSource = library, DisplayMemberPath = "Name", IsEditable = true, IsTextSearchEnabled = true,
                SelectedItem = library.FirstOrDefault(g => g.Id == selected?.Id) ?? library.FirstOrDefault()
            };
            var test = new Button { Content = "Test", Margin = new Thickness(6,0,0,0) };
            var check = new DockPanel { Margin = new Thickness(0,0,0,6) };
            DockPanel.SetDock(test, Dock.Right);
            check.Children.Add(test);
            check.Children.Add(games);
            panel.Children.Add(check);

            var values = new Dictionary<string, TextBlock>();
            foreach (var name in ScreenshotPath.Names)
            {
                var token = "{" + name + "}";
                var insert = new Button { Content = token, Width = 125, ToolTip = "Insert into template" };
                insert.Click += (s,e) =>
                {
                    var pos = folder.SelectionStart;
                    folder.SelectedText = token;
                    folder.Focus();
                    folder.Select(pos + token.Length, 0);
                };
                var line = new DockPanel { Margin = new Thickness(0,2,0,2) };
                line.Children.Add(insert);
                values[name] = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(8,0,0,0),
                    VerticalAlignment = VerticalAlignment.Center };
                line.Children.Add(values[name]);
                panel.Children.Add(line);
            }

            panel.Children.Add(new TextBlock { Text = "Full screenshot path", Margin = new Thickness(0,10,0,4) });
            var preview = new TextBox { IsReadOnly = true, TextWrapping = TextWrapping.Wrap,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Height = double.NaN, MaxLines = int.MaxValue };
            var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,4,0,0) };
            panel.Children.Add(preview);
            panel.Children.Add(status);
            var playniteDir = plugin.PlayniteApi.Paths.ApplicationPath;
            void Refresh(bool checkFolder)
            {
                if (draft == null) return;
                var game = games.SelectedItem as Playnite.SDK.Models.Game;
                foreach (var pair in values)
                    pair.Value.Text = ScreenshotPath.Value(pair.Key, game, playniteDir) ?? "—";
                preview.Text = "";
                status.Text = "";
                if (game == null)
                {
                    status.Text = library.Count == 0 ? "Your library is empty." : "Select a game from the list.";
                    return;
                }
                try
                {
                    preview.Text = ScreenshotPath.Resolve(draft.Template, game, playniteDir, DateTime.Now);
                    if (!checkFolder) return;
                    var dir = Path.GetDirectoryName(preview.Text);
                    if (File.Exists(dir)) throw new IOException("A file already exists at this folder path.");
                    status.Text = Directory.Exists(dir) ? "The folder exists." : "The plugin will try to create the folder when you take a screenshot.";
                    if (!draft.Enabled || draft.Disabled.Contains(game.PluginId))
                        status.Text += " Screenshots are disabled for this game.";
                }
                catch (Exception ex) { status.Text = ex.Message; }
            }
            folder.TextChanged += (s,e) =>
            {
                if (draft == null) return;
                draft.Template = folder.Text.Trim();
                Refresh(false);
            };
            games.SelectionChanged += (s,e) => Refresh(false);
            test.Click += (s,e) => Refresh(true);
            Refresh(false);
            panel.Children.Add(new TextBlock { Text = "Libraries", FontWeight = FontWeights.Bold, Margin = new Thickness(0,16,0,6) });
            void Library(string name, Guid id) => Toggle(name, !draft.Disabled.Contains(id), on =>
            {
                draft.Disabled.Remove(id);
                if (!on) draft.Disabled.Add(id);
            });
            Library("Manually added games", Guid.Empty);
            foreach (var lib in plugin.PlayniteApi.Addons.Plugins.OfType<LibraryPlugin>().OrderBy(x => x.Name))
                Library(lib.Name, lib.Id);
        }
    }
}

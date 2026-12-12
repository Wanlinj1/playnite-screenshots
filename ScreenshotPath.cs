using Playnite.SDK.Models;
using System;
using System.IO;
using System.Text.RegularExpressions;

namespace PlayniteScreenshots
{
    internal static class ScreenshotPath
    {
        internal static readonly string[] Names = { "PlayniteDir", "DatabaseId", "GameId", "GameName" };
        private static readonly Regex Token = new Regex(@"\{([^{}]+)\}|%[\w(). -]+%");
        private static readonly Regex Absolute = new Regex(@"^(?:[a-zA-Z]:\\|\\\\[^\\]+\\[^\\]+(?:\\|$))");

        internal static string Value(string key, Game game, string playniteDir)
        {
            switch (key)
            {
                case "PlayniteDir": return playniteDir;
                case "DatabaseId": return game?.Id.ToString();
                case "GameId": return string.IsNullOrWhiteSpace(game?.GameId) ? null : Capture.SafeName(game.GameId);
                case "GameName": return string.IsNullOrWhiteSpace(game?.Name) ? null : Capture.SafeName(game.Name);
                default: throw new ArgumentException("Unknown variable {" + key + "}.");
            }
        }

        public static string Resolve(string template, Game game, string playniteDir, DateTime time)
        {
            if (string.IsNullOrWhiteSpace(template)) throw new ArgumentException("Enter a folder template.");
            if (Token.Replace(template, "").IndexOfAny(new[] {'{','}'}) >= 0)
                throw new ArgumentException("Check the braces in the folder template.");
            var folder = Token.Replace(template, m =>
            {
                if (!m.Groups[1].Success) throw new ArgumentException("Unknown variable " + m.Value);
                var value = Value(m.Groups[1].Value, game, playniteDir);
                if (game == null) return value ?? "Example"; // Syntax check without a game.
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException($"{game.Name} has no value for {m.Value}.");
                return value;
            }).Replace('/', '\\');
            if (!Absolute.IsMatch(folder)) throw new ArgumentException("Enter an absolute folder path.");
            foreach (var part in folder.Substring(2).Split('\\'))
            {
                if (part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || part.EndsWith(".") || part.EndsWith(" ") ||
                    Regex.IsMatch(part, @"^(CON|PRN|AUX|NUL|COM\d|LPT\d)(\.|$)", RegexOptions.IgnoreCase))
                    throw new ArgumentException("Invalid folder name: " + part);
            }
            var path = Path.GetFullPath(Path.Combine(folder, $"{time:yyyy-MM-dd_HH-mm-ss_fff}.png"));
            if (path.Length >= 260) throw new PathTooLongException("Shorten the path to 259 characters or fewer, including the file name.");
            return path;
        }
    }
}

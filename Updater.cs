using System;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace MyModMenu
{
    // ---------- Updates the mod from your GitHub releases ----------
    internal static class Updater
    {
        // Where the updater looks for new releases
        private const string Owner = "Altaicc";        // your GitHub username
        private const string Repo = "SpeedysMenu";     // the repository holding your releases

        internal static string Status = "Not set up yet";
        internal static bool Available;                // true = show the UPDATE button

        private static string downloadUrl;
        private static readonly HttpClient web = CreateClient();

        private static HttpClient CreateClient()
        {
            var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("SpeedysMenu");   // GitHub requires a name
            return client;
        }

        private static string DllPath => typeof(Updater).Assembly.Location;

        // Runs once when the game starts. It only LOOKS; nothing is downloaded until you press UPDATE
        internal static void Check()
        {
            try { File.Delete(DllPath + ".old"); } catch { }   // left over from the last update
            if (Owner.Length == 0) return;

            Status = "Checking...";
            Task.Run(async () =>   // in the background, so the game doesn't freeze
            {
                try
                {
                    string json = await web.GetStringAsync($"https://api.github.com/repos/{Owner}/{Repo}/releases/latest");
                    using var release = JsonDocument.Parse(json);
                    string tag = release.RootElement.GetProperty("tag_name").GetString();

                    if (!Version.TryParse(tag.TrimStart('v', 'V'), out var latest)) { Status = "Bad version tag: " + tag; return; }
                    if (latest <= new Version(Plugin.Version)) { Status = "Up to date"; return; }

                    foreach (var asset in release.RootElement.GetProperty("assets").EnumerateArray())
                    {
                        if (asset.GetProperty("name").GetString() != "MyModMenu.dll") continue;
                        downloadUrl = asset.GetProperty("browser_download_url").GetString();
                        Status = tag + " is available";
                        Available = true;
                        return;
                    }
                    Status = tag + " has no MyModMenu.dll";
                }
                catch (Exception e)
                {
                    Status = "Couldn't check for updates";
                    Plugin.Logger.LogWarning("Update check failed: " + e.Message);
                }
            });
        }

        // Downloads the new version and swaps it in. It takes effect on the next game start
        internal static void Install()
        {
            if (!Available) return;
            Available = false;
            Status = "Downloading...";

            Task.Run(async () =>
            {
                string path = DllPath, fresh = path + ".new", old = path + ".old";
                try
                {
                    byte[] data = await web.GetByteArrayAsync(downloadUrl);
                    if (data.Length < 2 || data[0] != 'M' || data[1] != 'Z') throw new Exception("That file isn't a DLL");
                    File.WriteAllBytes(fresh, data);

                    // Windows won't overwrite a DLL that's in use, but it will let us rename it
                    File.Delete(old);
                    File.Move(path, old);
                    try { File.Move(fresh, path); }
                    catch { File.Move(old, path); throw; }   // put the old one back

                    Status = "Updated. Restart the game";
                }
                catch (Exception e)
                {
                    Status = "Update failed, try again";
                    Available = true;
                    Plugin.Logger.LogWarning("Update failed: " + e.Message);
                }
            });
        }
    }
}

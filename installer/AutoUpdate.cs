using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using Microsoft.Win32;

internal static class AutoUpdate
{
    private const string Releases = "https://api.github.com/repos/naikiwild-maker/LarpNaiki/releases?per_page=30";
    private const string Download = "https://github.com/naikiwild-maker/LarpNaiki/releases/download/";
    private const long MaximumBytes = 512L * 1024 * 1024;
    private const string Preferences = @"Software\LarpNaiki\Updates";

    // Available only while the starter owns the launcher's process. Requests
    // must come from the packaged WebView origin and cannot specify URLs or paths.
    // Read-only discovery. Only the native import API can write saves.
    internal static string LegacyData(string roaming)
    {
        if (String.IsNullOrWhiteSpace(roaming) || !Path.IsPathRooted(roaming)) return null;
        string data = Path.Combine(roaming, "larp.naiki.serendipity", "data");
        string saves = Path.Combine(data, "7952987A", "saves");
        if (!Directory.Exists(saves)) return null;
        foreach (var user in Directory.GetDirectories(saves))
        foreach (var title in Directory.GetDirectories(user))
        {
            if (!Path.GetFileName(title).EndsWith("7952987a", StringComparison.OrdinalIgnoreCase)) continue;
            foreach (var slot in Directory.GetDirectories(title, "SARC*"))
            {
                if (!Regex.IsMatch(Path.GetFileName(slot), @"^SARC[0-9]{4}~[0-9a-fA-F]+$")) continue;
                foreach (var version in Directory.GetDirectories(slot, "v*"))
                {
                    bool ok = true;
                    foreach (var part in new[] {"0", "1", "blobs", "manifest"})
                    {
                        var f = new FileInfo(Path.Combine(version, part));
                        if (!f.Exists || f.Length == 0) { ok = false; break; }
                    }
                    if (ok) return data;
                }
            }
        }
        return null;
    }

    internal sealed class Menu : IDisposable
    {
        private readonly HttpListener listener = new HttpListener();
        private readonly Version installed = new Version(0, 1, 3, 5);
        private readonly string root;
        private readonly object gate = new object();
        private Release release;
        private string preparedSetup;
        private bool disposed;

        private Menu(string root) { this.root = root; }

        internal static Menu Start(string root)
        {
            if (!File.Exists(Path.Combine(root, ".larp-setup-fix1"))) return null;
            var menu = new Menu(root);
            menu.listener.Prefixes.Add("http://127.0.0.1:49371/");
            try { menu.listener.Start(); }
            catch (HttpListenerException) { menu.Dispose(); return null; }
            Task.Run((Action)menu.Serve);
            return menu;
        }

        private void Serve()
        {
            while (listener.IsListening)
            {
                HttpListenerContext context;
                try { context = listener.GetContext(); }
                catch (HttpListenerException) { return; }
                catch (ObjectDisposedException) { return; }
                try { Respond(context); }
                catch (IOException) { }
                catch (HttpListenerException) { }
                catch (ObjectDisposedException) { }
                finally { context.Response.Close(); }
            }
        }

        private void Respond(HttpListenerContext context)
        {
            var request = context.Request;
            var response = context.Response;
            string origin = request.Headers["Origin"];
            if ((origin != "http://tauri.localhost" && origin != "https://tauri.localhost") ||
                request.UserHostName != "127.0.0.1:49371")
            {
                response.StatusCode = 403;
                return;
            }
            response.AddHeader("Access-Control-Allow-Origin", origin);
            response.AddHeader("Vary", "Origin");
            if (request.HttpMethod == "OPTIONS")
            {
                response.AddHeader("Access-Control-Allow-Methods", "GET, POST");
                response.AddHeader("Access-Control-Allow-Headers", "X-LarpNaiki-Menu");
                response.AddHeader("Access-Control-Allow-Private-Network", "true");
                response.StatusCode = 204;
                return;
            }
            if (request.Headers["X-LarpNaiki-Menu"] != "1" || request.HasEntityBody)
            {
                response.StatusCode = 403;
                return;
            }
            object result;
            try
            {
                string path = request.Url.AbsolutePath;
                string legacy = null;
                if (request.HttpMethod == "GET" && path == "/status") { }
                else if (request.HttpMethod == "GET" && path == "/legacy-saves") legacy = LegacyData(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData));
                else if (request.HttpMethod != "POST") { response.StatusCode = 405; return; }
                else if (path == "/check") release = Find(installed);
                else if (path == "/auto/on" || path == "/auto/off")
                {
                    using (var key = Registry.CurrentUser.CreateSubKey(Preferences))
                        key.SetValue("CheckAtStartup", path == "/auto/on" ? 1 : 0, RegistryValueKind.DWord);
                }
                else if (path == "/install") Prepare();
                else if (path == "/cancel")
                {
                    lock (gate) { CleanSetup(preparedSetup); preparedSetup = null; }
                }
                else { response.StatusCode = 404; return; }
                result = new { version = "0.1.3.5", legacyData = legacy, auto = Automatic(), latest = release == null ? null : release.Version.ToString() };
            }
            catch (Exception ex)
            {
                response.StatusCode = 500;
                result = new { error = ex.Message };
            }
            var json = Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(result));
            response.AddHeader("Cache-Control", "no-store");
            response.ContentType = "application/json; charset=utf-8";
            response.ContentLength64 = json.Length;
            response.OutputStream.Write(json, 0, json.Length);
        }

        private void Prepare()
        {
            if (release == null) throw new IOException("Сначала проверь наличие обновлений.");
            if (IsRunning("LarpNaiki")) throw new IOException("Закрой игру перед обновлением.");
            string setup = DownloadSetup(release);
            lock (gate)
            {
                if (disposed) { CleanSetup(setup); return; }
                CleanSetup(preparedSetup);
                preparedSetup = setup;
            }
        }

        internal void Complete()
        {
            string setup;
            lock (gate) { setup = preparedSetup; preparedSetup = null; }
            if (setup == null) return;
            try
            {
                if (Busy()) throw new IOException("Закрой игру и лаунчер перед обновлением.");
                RunSetup(setup, root);
            }
            catch (Exception ex)
            {
                CleanSetup(setup);
                MessageBox.Show(ex.Message, "Обновление LarpNaiki", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        public void Dispose()
        {
            lock (gate) { disposed = true; CleanSetup(preparedSetup); preparedSetup = null; }
            listener.Close();
        }
    }

    private static bool Automatic()
    {
        using (var key = Registry.CurrentUser.OpenSubKey(Preferences))
            return key == null || !object.Equals(key.GetValue("CheckAtStartup"), 0);
    }

    internal sealed class Release
    {
        internal Version Version;
        internal string Url;
        internal string Digest;
        internal long Size;
    }

    internal static Release Select(string json, Version installed)
    {
        var records = new JavaScriptSerializer { MaxJsonLength = 4000000 }.DeserializeObject(json) as object[];
        if (records == null) return null;
        Release latest = null;
        foreach (var record in records)
        {
            var entry = record as Dictionary<string, object>;
            object tagValue, assets;
            if (entry == null || !entry.TryGetValue("tag_name", out tagValue) ||
                !entry.TryGetValue("assets", out assets) || assets as object[] == null ||
                !entry.ContainsKey("draft") || !object.Equals(entry["draft"], false)) continue;
            var tag = tagValue as string;
            if (tag == null || !entry.ContainsKey("prerelease") || !object.Equals(entry["prerelease"], false)) continue;
            var match = Regex.Match(tag, @"\Av(\d+)\.(\d+)\.(\d+)(?:\.(\d+))?\z");
            Version version;
            if (!match.Success || !Version.TryParse(string.Join(".", match.Groups[1].Value, match.Groups[2].Value,
                match.Groups[3].Value, match.Groups[4].Success ? match.Groups[4].Value : "0"), out version) ||
                version <= installed || (latest != null && version <= latest.Version)) continue;

            string name = "LarpNaiki-Setup-" + tag.Substring(1) + ".exe";
            string url = Download + tag + "/" + name;
            foreach (var item in (object[])assets)
            {
                var asset = item as Dictionary<string, object>;
                object digestValue, sizeValue, state;
                long size;
                if (asset == null || !asset.ContainsKey("name") || !object.Equals(asset["name"], name) ||
                    !asset.ContainsKey("browser_download_url") || !object.Equals(asset["browser_download_url"], url) ||
                    !asset.TryGetValue("state", out state) || !object.Equals(state, "uploaded") ||
                    !asset.TryGetValue("digest", out digestValue) || !(digestValue is string) ||
                    !Regex.IsMatch((string)digestValue, @"\Asha256:[0-9a-f]{64}\z") ||
                    !asset.TryGetValue("size", out sizeValue) ||
                    !long.TryParse(Convert.ToString(sizeValue, CultureInfo.InvariantCulture), out size) ||
                    size <= 0 || size > MaximumBytes) continue;
                latest = new Release { Version = version, Url = url, Digest = ((string)digestValue).Substring(7), Size = size };
            }
        }
        return latest;
    }

    private static HttpWebRequest Request(string url, int timeout)
    {
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
        var request = (HttpWebRequest)WebRequest.Create(url);
        request.UserAgent = "LarpNaiki-Updater";
        request.Timeout = timeout;
        request.ReadWriteTimeout = timeout;
        return request;
    }

    private static Release Find(Version installed)
    {
        var request = Request(Releases, 3000);
        request.Accept = "application/vnd.github+json";
        using (var response = request.GetResponse())
        using (var stream = response.GetResponseStream())
        using (var buffer = new MemoryStream())
        {
            byte[] chunk = new byte[16384];
            int read;
            while ((read = stream.Read(chunk, 0, chunk.Length)) > 0)
            {
                if (buffer.Length + read > 4000000) throw new IOException("GitHub response exceeds the limit.");
                buffer.Write(chunk, 0, read);
            }
            return Select(System.Text.Encoding.UTF8.GetString(buffer.ToArray()), installed);
        }
    }

    private static bool IsRunning(string name)
    {
        var processes = Process.GetProcessesByName(name);
        foreach (var process in processes) process.Dispose();
        return processes.Length > 0;
    }

    private static bool Busy()
    {
        return IsRunning("LarpNaiki-launcher") || IsRunning("LarpNaiki");
    }

    internal static bool Begin(string root)
    {
        if (!File.Exists(Path.Combine(root, ".larp-setup-fix1")) || !Automatic() || Busy()) return false;
        Release release;
        try { release = Find(new Version(0, 1, 3, 5)); }
        catch (WebException) { return false; }
        catch (ArgumentException) { return false; }
        catch (IOException) { return false; }
        catch (InvalidOperationException) { return false; }
        if (release == null) return false;
        if (MessageBox.Show("Доступна новая сборка LarpNaiki (" + release.Version.ToString() + "). Скачать и установить?",
            "Обновление LarpNaiki", MessageBoxButtons.YesNo, MessageBoxIcon.Information) != DialogResult.Yes)
            return false;

        string setup = null;
        try
        {
            setup = DownloadSetup(release);
            if (Busy()) throw new IOException("Закрой игру и лаунчер перед обновлением.");
            RunSetup(setup, root);
            return true;
        }
        catch (Exception ex)
        {
            CleanSetup(setup);
            MessageBox.Show("Обновление не установлено. Лаунчер откроется в текущей версии.\n\n" + ex.Message,
                "Обновление LarpNaiki", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
    }

    private static string DownloadSetup(Release release)
    {
        string folder = Path.Combine(Path.GetTempPath(), "LarpNaiki-update-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        string setup = Path.Combine(folder, "Setup.exe");
        try
        {
            var request = Request(release.Url, 15000);
            using (var response = (HttpWebResponse)request.GetResponse())
            using (var input = response.GetResponseStream())
            using (var output = File.Create(setup))
            {
                string host = response.ResponseUri.Host;
                if (response.ResponseUri.Scheme != "https" ||
                    (host != "github.com" && host != "release-assets.githubusercontent.com"))
                    throw new IOException("Unexpected GitHub download endpoint.");
                byte[] buffer = new byte[65536];
                long total = 0;
                int count;
                while ((count = input.Read(buffer, 0, buffer.Length)) > 0)
                {
                    total += count;
                    if (total > release.Size) throw new IOException("Обновление превышает ожидаемый размер.");
                    output.Write(buffer, 0, count);
                }
                if (total != release.Size) throw new IOException("Обновление скачалось не полностью.");
            }
            Verify(setup, release.Digest);
            return setup;
        }
        catch
        {
            CleanSetup(setup);
            throw;
        }
    }

    private static void RunSetup(string setup, string root)
    {
        string arguments = "/S /LARP_UPDATE /D=" + root.TrimEnd(Path.DirectorySeparatorChar);
        using (Process.Start(new ProcessStartInfo(setup, arguments)
        {
            UseShellExecute = true,
            WorkingDirectory = Path.GetDirectoryName(setup)
        })) { }
    }

    private static void CleanSetup(string setup)
    {
        if (setup == null) return;
        TryDelete(setup);
        try { Directory.Delete(Path.GetDirectoryName(setup)); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private static void Verify(string file, string expected)
    {
        using (var stream = File.OpenRead(file))
        using (var sha = SHA256.Create())
        {
            string actual = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
            if (actual != expected) throw new IOException("Контрольная сумма обновления не совпала.");
        }
    }

    private static void TryDelete(string path)
    {
        try { File.Delete(path); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

}

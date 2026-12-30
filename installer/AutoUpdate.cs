using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Web.Script.Serialization;

internal static class AutoUpdate
{
    private const string Releases = "https://api.github.com/repos/naikiwild-maker/LarpNaiki/releases?per_page=30";
    private const string Download = "https://github.com/naikiwild-maker/LarpNaiki/releases/download/";
    private const long MaximumBytes = 512L * 1024 * 1024;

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
            var match = Regex.Match(tag, @"\Av(\d+)\.(\d+)\.(\d+)\z");
            Version version;
            if (!match.Success || !Version.TryParse(string.Join(".", match.Groups[1].Value, match.Groups[2].Value,
                match.Groups[3].Value, "0"), out version) ||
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

    private static bool Busy()
    {
        foreach (var name in new[] { "LarpNaiki-launcher", "LarpNaiki" })
        {
            var processes = Process.GetProcessesByName(name);
            foreach (var process in processes) process.Dispose();
            if (processes.Length > 0) return true;
        }
        return false;
    }

    internal static bool Begin(string root)
    {
        if (!File.Exists(Path.Combine(root, ".larp-setup-fix1")) || Busy()) return false;
        Release release;
        try { release = Find(new Version(0, 1, 3)) /* pre sorts below stable 0.1.3.0 */; }
        catch (WebException) { return false; }
        catch (ArgumentException) { return false; }
        catch (IOException) { return false; }
        catch (InvalidOperationException) { return false; }
        if (release == null) return false;
        if (MessageBox.Show("Доступна новая сборка LarpNaiki (" + release.Version.ToString(3) + "). Скачать и установить?",
            "Обновление LarpNaiki", MessageBoxButtons.YesNo, MessageBoxIcon.Information) != DialogResult.Yes)
            return false;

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
            string arguments = "/S /LARP_UPDATE /D=" + root.TrimEnd(Path.DirectorySeparatorChar);
            using (Process.Start(new ProcessStartInfo(setup, arguments) { UseShellExecute = true, WorkingDirectory = folder })) { }
            return true;
        }
        catch (Exception ex)
        {
            TryDelete(setup);
            try { Directory.Delete(folder); } catch (IOException) { }
            MessageBox.Show("Обновление не установлено. Лаунчер откроется в текущей версии.\n\n" + ex.Message,
                "Обновление LarpNaiki", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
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

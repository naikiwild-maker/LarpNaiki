using System;
using System.Diagnostics;
using System.IO.Compression;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("LarpNaiki")]
[assembly: System.Reflection.AssemblyInformationalVersion("0.1.3-pre.4")]
[assembly: System.Reflection.AssemblyVersion("0.1.3.4")]
[assembly: System.Reflection.AssemblyFileVersion("0.1.3.4")]

internal static class StartLarpNaiki
{
    private const string Title = "LarpNaiki";

    private static void RestoreShaders(string root)
    {
        using (var stream = typeof(StartLarpNaiki).Assembly.GetManifestResourceStream("shaders.zip"))
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Read))
        foreach (var item in zip.Entries)
        {
            string path = Path.Combine(root, item.FullName.Replace('/', Path.DirectorySeparatorChar));
            var file = new FileInfo(path);
            if (file.Exists && file.Length == item.Length) continue;
            Directory.CreateDirectory(file.DirectoryName);
            string tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var input = item.Open())
                using (var output = File.Create(tmp)) input.CopyTo(output);
                if (new FileInfo(tmp).Length != item.Length) throw new InvalidDataException(path);
                if (file.Exists) File.Replace(tmp, path, tmp + ".bak");
                else File.Move(tmp, path);
            }
            finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }
    }

    private static void Prepare(string root)
    {
        RestoreShaders(root);
        string configPath = Path.Combine(root, "launcher-config.json");
        var json = new JavaScriptSerializer();
        bool existing = File.Exists(configPath);
        string original = existing ? File.ReadAllText(configPath) : "{}";
        var config = json.Deserialize<Dictionary<string, object>>(original);
        if (!existing)
        {
            config["language"] = "ru";
            config["launch"] = new { autoRuntimes = true };
        }
        if (!config.ContainsKey("paths")) config["paths"] = new Dictionary<string, object>();
        var paths = (Dictionary<string, object>)config["paths"];
        string before = json.Serialize(config);
        paths["larpExe"] = Path.Combine(root, "LarpNaiki.exe");
        if (paths.ContainsKey("shaderReplace") && !Directory.Exists(paths["shaderReplace"] as string))
            paths["shaderReplace"] = "";
        foreach (string name in new[] {"data", "cache"})
            if (!paths.ContainsKey(name+"Dir") || String.IsNullOrEmpty(paths[name+"Dir"] as string))
                paths[name+"Dir"] = Directory.CreateDirectory(Path.Combine(root, name)).FullName;
        if (!paths.ContainsKey("gameDir") || String.IsNullOrEmpty(paths["gameDir"] as string))
        {
            paths["gameDir"] = "";
            foreach (string game in new[] {Path.Combine(root,"Game"), Path.GetFullPath(Path.Combine(root,"..","Game"))})
                if (File.Exists(Path.Combine(game,"game_scarlett_master.exe"))) { paths["gameDir"] = game; break; }
        }
        string updated = json.Serialize(config);
        if (existing && updated == before) return;
        string temporary = configPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, updated, new UTF8Encoding(false));
            if (existing)
            {
                if (File.ReadAllText(configPath) != original) throw new IOException("Закрой лаунчер и повтори запуск.");
                File.Replace(temporary, configPath, temporary + ".bak");
            }
            else File.Move(temporary, configPath);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    [STAThread]
    private static int Main(string[] args)
    {
        bool prepareOnly = args.Length == 1 && args[0] == "--prepare-only";
        try
        {
            string root = AppDomain.CurrentDomain.BaseDirectory;
            string launcher = Path.Combine(root, "LarpNaiki-launcher.exe");
            if (!File.Exists(Path.Combine(root, "vodka-portable.txt")) || !File.Exists(Path.Combine(root, "SDL3.dll")) || !File.Exists(launcher) || !File.Exists(Path.Combine(root, "LarpNaiki.exe")))
                throw new FileNotFoundException("Распакуй архив целиком и запусти StartLarpNaiki.exe из распакованной папки.");

            Prepare(root);
            if (prepareOnly)
                return 0;

            var start = new ProcessStartInfo(launcher)
            {
                WorkingDirectory = root,
                UseShellExecute = false
            };
            start.EnvironmentVariables["LARP_DSTORAGE_TOPOLOGY_V2"] = "1";
            start.EnvironmentVariables["LARP_ADAPTIVE_MIP_LIMITS"] = "1";
            start.EnvironmentVariables["LARP_DSTORAGE_ZLIB_RECLAIM"] = "1";
            start.EnvironmentVariables["LARP_INFLATE_CACHE_MB"] = "192";

            start.EnvironmentVariables["LARP_THIN_THREADS"] = "6";
            start.EnvironmentVariables["LARP_IN_WORLD_PIPELINE_WORKERS"] = "2";
            using (var menu = AutoUpdate.Menu.Start(root))
            {
                if (menu == null && args.Length == 0 && AutoUpdate.Begin(root)) return 0;
                using (var child = Process.Start(start))
                {
                    if (menu != null)
                    {
                        child.WaitForExit();
                        menu.Complete();
                    }
                }
            }
            return 0;
        }
        catch (Exception exception)
        {
            if (prepareOnly)
                Console.Error.WriteLine(exception.Message);
            else
                MessageBox.Show(exception.Message, Title, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }
}

// Copyright (c) 2026 SynesthesiaDev <synesthesiadev@proton.me>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using Canopy.Configuration;
using Synesthesia.Utils.Extensions;
using SynesthesiaDev.Synx;
using SynesthesiaDev.Synx.Codon;

namespace Canopy;

public static class Utils
{
    public static void CopyEmbeddedFolder(Assembly assembly, string folderPrefix, string destinationDirectory)
    {
        Directory.CreateDirectory(destinationDirectory);

        string searchPrefix = folderPrefix.EndsWith('/') ? folderPrefix : folderPrefix + "/";

        foreach (string resourceName in assembly.GetManifestResourceNames())
        {
            if (!resourceName.StartsWith(searchPrefix, StringComparison.OrdinalIgnoreCase)) continue;

            string relativePath = resourceName[searchPrefix.Length..];

            relativePath = relativePath.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);

            string destinationFilePath = Path.Combine(destinationDirectory, relativePath);

            string? parentDir = Path.GetDirectoryName(destinationFilePath);
            if (!string.IsNullOrEmpty(parentDir))
            {
                Directory.CreateDirectory(parentDir);
            }

            using Stream? resourceStream = assembly.GetManifestResourceStream(resourceName);
            if (resourceStream == null) continue;

            using FileStream fileStream = new FileStream(destinationFilePath, FileMode.Create, FileAccess.Write);
            resourceStream.CopyTo(fileStream);
        }
    }

    public static void ExportBundle(ICanopyPlatform platform)
    {
        var name = DateTimeOffset.Now.ToString("dd-MM-yyyy-hh-mm-ss", CultureInfo.InvariantCulture);
        var path = Path.GetFullPath(Path.Combine(Canopy.CONFIG.Location.FolderPath, $"{name}.cnpy"));

        platform.ShowNotification("Exporting wallpapers as bundle", "This may take a bit!");

        using (ZipArchive zip = ZipFile.Open(path, ZipArchiveMode.Create))
        {
            List<Wallpaper> wallpapers = [];

            foreach (var wallpaper in Canopy.CurrentConfig.Wallpapers)
            {
                var resolvedPath = Canopy.ResolveWallpaperPath(wallpaper.Path);
                var extension = resolvedPath.Split(".").Last();
                var entryName = $"{Guid.NewGuid()}.{extension}";
                zip.CreateEntryFromFile(resolvedPath, entryName);
                wallpapers.Add(wallpaper with { Path = entryName });
            }

            var bundle = new WallpaperBundle(wallpapers);
            var encoded = WallpaperBundle.CODEC.Encode(SynxTranscoder.INSTANCE, bundle).Object().EncodeToString();

            var entryStream = zip.CreateEntry("bundle.synx").Open();
            entryStream.Write(Encoding.UTF8.GetBytes(encoded));
            entryStream.Close();
        }

        OpenInFileManager(path);
        platform.ShowNotification("Exported as a bundle!", "You may import .cnpy file `Import` block of the config!");
    }

    public static List<Wallpaper> ReadBundleFile(string bundlePath)
    {
        using ZipArchive zip = ZipFile.Open(bundlePath, ZipArchiveMode.Read);
        var bundleFile = zip.GetEntry("bundle.synx");
        if (bundleFile == null) throw new InvalidOperationException("Bundle doesn't have `bundle.synx` file");

        List<Wallpaper> wallpapers = [];
        var text = bundleFile.Open().ReadString();
        var decoded = WallpaperBundle.CODEC.Decode(SynxTranscoder.INSTANCE, text.ToSynxObject());
        wallpapers.AddRange(decoded.Wallpapers.Select(wallpaper => wallpaper with { _bundleFile = bundlePath }));

        return wallpapers;
    }

    public static void OpenInFileManager(string path)
    {
        bool isFile = File.Exists(path);
        if (!isFile && !Directory.Exists(path))
            return;

        path = Path.GetFullPath(path);

        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            if (isFile)
            {
                Process.Start("explorer.exe", $"/select,\"{path}\"");
            }
            else
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = path,
                    UseShellExecute = true,
                });
            }
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            if (isFile)
                run("open", "-R", path);
            else
                run("open", path);
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            if (!isFile)
                run("xdg-open", path);
            else if (!TrySelectOnLinux(path))
                run("xdg-open", Path.GetDirectoryName(path)!);
        }
    }

    private static bool TrySelectOnLinux(string path)
    {
        string uri = new Uri(path).AbsoluteUri.Replace(",", "%2C");

        try
        {
            // HOPEFULLY dbus exists everywhere. UNTESTED code
            var startInfo = new ProcessStartInfo("dbus-send")
            {
                RedirectStandardOutput = true,
            };
            foreach (var arg in new[]
                     {
                         "--session",
                         "--print-reply",
                         "--dest=org.freedesktop.FileManager1",
                         "--type=method_call",
                         "/org/freedesktop/FileManager1",
                         "org.freedesktop.FileManager1.ShowItems",
                         $"array:string:{uri}",
                         "string:",
                     })
            {
                startInfo.ArgumentList.Add(arg);
            }

            using var process = Process.Start(startInfo)!;
            process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            return process.ExitCode == 0;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }

    private static void run(string fileName, params string[] args)
    {
        var startInfo = new ProcessStartInfo(fileName);
        foreach (var arg in args)
            startInfo.ArgumentList.Add(arg);
        Process.Start(startInfo);
    }
}

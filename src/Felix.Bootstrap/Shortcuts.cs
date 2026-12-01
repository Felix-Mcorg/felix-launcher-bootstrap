using System.Text;

namespace Felix.Bootstrap;

/// <summary>
/// Raccourcis vers le démarreur installé : Windows (.lnk bureau + menu Démarrer),
/// Linux (.desktop dans le menu des applications et sur le bureau), macOS (petite application dans ~/Applications).
/// </summary>
public static class Shortcuts
{
    private static string FlagFile(InstallLayout layout) => Path.Combine(layout.Root, "shortcuts.created");

    private static string Home => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    /// <summary>Crée les raccourcis une seule fois : si le joueur en supprime un, on ne le recrée pas.</summary>
    public static void EnsureOnce(InstallLayout layout, string bootstrapPath)
    {
        if (!File.Exists(FlagFile(layout)))
            Create(layout, bootstrapPath);
    }

    public static bool Create(InstallLayout layout, string bootstrapPath)
    {
        if (string.IsNullOrEmpty(bootstrapPath) || !File.Exists(bootstrapPath))
            return false;

        if (Platform.IsInsideAppBundle)
        {
            // Déjà lancé depuis « Felix Launcher.app » : le joueur a déjà son application, pas de doublon.
            Directory.CreateDirectory(layout.Root);
            File.WriteAllText(FlagFile(layout), DateTime.UtcNow.ToString("O"));
            return true;
        }

        bool ok;
        try
        {
            ok = OperatingSystem.IsWindows() ? CreateWindows(bootstrapPath)
                : OperatingSystem.IsMacOS() ? CreateMac(bootstrapPath)
                : CreateLinux(bootstrapPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException
                                       or System.ComponentModel.Win32Exception)
        {
            BootLog.Write($"Création des raccourcis impossible : {ex.Message}");
            return false;
        }

        if (ok)
        {
            Directory.CreateDirectory(layout.Root);
            File.WriteAllText(FlagFile(layout), DateTime.UtcNow.ToString("O"));
        }
        return ok;
    }

    public static void Remove(InstallLayout layout)
    {
        foreach (var path in AllShortcutPaths())
        {
            try
            {
                if (Directory.Exists(path))
                    Directory.Delete(path, recursive: true);
                else if (File.Exists(path))
                    File.Delete(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                BootLog.Write($"Raccourci non supprimé ({path}) : {ex.Message}");
            }
        }

        try
        {
            if (File.Exists(FlagFile(layout)))
                File.Delete(FlagFile(layout));
        }
        catch (IOException)
        {
            // sans importance
        }
    }

    private static IEnumerable<string> AllShortcutPaths()
    {
        if (OperatingSystem.IsWindows())
        {
            var programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
            yield return Path.Combine(Platform.DesktopDir, "Felix Launcher.url");
            yield return Path.Combine(programs, "Felix Launcher.url");
            // anciens raccourcis .lnk des versions précédentes
            yield return Path.Combine(Platform.DesktopDir, "Felix Launcher.lnk");
            yield return Path.Combine(programs, "Felix Launcher.lnk");
        }
        else if (OperatingSystem.IsMacOS())
        {
            yield return Path.Combine(Home, "Applications", "Felix Launcher.app");
        }
        else
        {
            yield return Path.Combine(LinuxApplicationsDir(), "felix-launcher.desktop");
            yield return Path.Combine(Platform.DesktopDir, "Felix Launcher.desktop");
        }
    }

    // ---------------------------------------------------------------- Windows

    /// <summary>
    /// Raccourcis Windows au format .url (un simple fichier texte). Avant, on les créait en lançant PowerShell avec
    /// « -ExecutionPolicy Bypass -EncodedCommand » : c'est exactement la manière dont s'y prennent les logiciels
    /// malveillants, et les antivirus le signalent.
    /// </summary>
    private static bool CreateWindows(string target)
    {
        var content = "[InternetShortcut]\r\n"
                      + "URL=" + new Uri(target).AbsoluteUri + "\r\n"
                      + "IconFile=" + target + "\r\n"
                      + "IconIndex=0\r\n";

        var programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
        foreach (var folder in new[] { Platform.DesktopDir, programs })
        {
            if (string.IsNullOrEmpty(folder))
                continue;
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "Felix Launcher.url"), content, new UTF8Encoding(false));
        }
        return true;
    }

    // ---------------------------------------------------------------- Linux

    private static string LinuxApplicationsDir()
    {
        var xdg = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
        return Path.Combine(string.IsNullOrWhiteSpace(xdg) ? Path.Combine(Home, ".local", "share") : xdg, "applications");
    }

    private static bool CreateLinux(string target)
    {
        var content = $"""
            [Desktop Entry]
            Type=Application
            Name=Felix Launcher
            Comment=Launcher Minecraft
            Exec="{target.Replace("%", "%%")}"
            Path={Path.GetDirectoryName(target)}
            Terminal=false
            Categories=Game;
            """ + "\n";

        var applications = LinuxApplicationsDir();
        Directory.CreateDirectory(applications);
        var menuEntry = Path.Combine(applications, "felix-launcher.desktop");
        File.WriteAllText(menuEntry, content);
        Platform.MakeExecutable(menuEntry);

        if (!string.IsNullOrEmpty(Platform.DesktopDir) && Directory.Exists(Platform.DesktopDir))
        {
            var desktopEntry = Path.Combine(Platform.DesktopDir, "Felix Launcher.desktop");
            File.WriteAllText(desktopEntry, content);
            Platform.MakeExecutable(desktopEntry);
        }
        return true;
    }

    // ---------------------------------------------------------------- macOS

    private static bool CreateMac(string target)
    {
        var applications = Path.Combine(Home, "Applications");
        var bundle = Path.Combine(applications, "Felix Launcher.app");
        var macOs = Path.Combine(bundle, "Contents", "MacOS");
        Directory.CreateDirectory(macOs);

        File.WriteAllText(Path.Combine(bundle, "Contents", "Info.plist"), """
            <?xml version="1.0" encoding="UTF-8"?>
            <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
            <plist version="1.0">
            <dict>
              <key>CFBundleName</key><string>Felix Launcher</string>
              <key>CFBundleDisplayName</key><string>Felix Launcher</string>
              <key>CFBundleIdentifier</key><string>fr.felix.launcher</string>
              <key>CFBundleExecutable</key><string>FelixLauncher</string>
              <key>CFBundlePackageType</key><string>APPL</string>
              <key>CFBundleVersion</key><string>1</string>
            </dict>
            </plist>
            """);

        // Un petit script qui relance le démarreur : l'application s'ouvre sans fenêtre de terminal.
        var script = Path.Combine(macOs, "FelixLauncher");
        var escaped = target.Replace("\"", "\\\"");
        File.WriteAllText(script, "#!/bin/bash\nexec \"" + escaped + "\" \"$@\"\n");
        Platform.MakeExecutable(script);
        return true;
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading.Tasks;
using NuGet.Versioning;
using System.Text.Json.Serialization;

using CKAN.Configuration;

[assembly: System.Reflection.AssemblyMetadata("CKANLinuxVersion", CKAN.LinuxGUI.Services.LinuxGuiUpdateService.CurrentVersion)]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("CKAN-LinuxGUI.VisualTests")]

namespace CKAN.LinuxGUI.Services
{
    internal static class LinuxGuiUpdateService
    {
        public const string ReleasesUrl = "https://github.com/appaKappaK/CKAN-LinuxUI/releases";

        private static readonly HttpClient DownloadClient = new HttpClient();

        private static readonly Uri ReleasesApiUrl =
            new Uri("https://api.github.com/repos/appaKappaK/CKAN-LinuxUI/releases");

        public const string CurrentVersion = "0.1.0-beta.2";
        private const string ArchiveName = "CKAN-Linux-Installer-linux-x64.zip";
        public static bool CanInstall => OperatingSystem.IsLinux()
            && System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture == System.Runtime.InteropServices.Architecture.X64
            && Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory) == Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local/lib/ckan-linux");

        public static LinuxGuiUpdateInfo? GetLatest(bool includePrereleases,
                                                   IConfiguration? configuration,
                                                   string? userAgent = null)
        {
            var token = configuration?.TryGetAuthToken(ReleasesApiUrl.Host, out string? storedToken) == true
                ? storedToken
                : Environment.GetEnvironmentVariable("GITHUB_TOKEN");
            var content = Net.DownloadText(ReleasesApiUrl,
                                           userAgent,
                                           token);
            return SelectRelease(content ?? throw new Kraken("Couldn’t check for updates. Try again later."), includePrereleases);
        }

        internal static LinuxGuiUpdateInfo? SelectRelease(string content, bool includePrereleases)
        {
            var releases = System.Text.Json.JsonSerializer.Deserialize<List<GitHubRelease>>(content);
            var candidates = from release in releases ?? new List<GitHubRelease>()
                             where !release.Draft && release.TagName?.StartsWith("v", StringComparison.Ordinal) == true
                             let tag = release.TagName!
                             let version = SemanticVersion.TryParse(tag.Substring(1), out var parsed) ? parsed : null
                             where version != null && (includePrereleases || (!release.Prerelease && !version.IsPrerelease))
                             from asset in release.Assets
                             where asset.Name == ArchiveName && asset.Digest?.StartsWith("sha256:", StringComparison.Ordinal) == true
                                 && System.Text.RegularExpressions.Regex.IsMatch(asset.Digest, "^sha256:[0-9a-fA-F]{64}$")
                             orderby version descending
                             select new LinuxGuiUpdateInfo(tag, release.Name ?? tag, version.IsPrerelease,
                                 ReleasesUrl + "/tag/" + tag, asset.Digest!.Substring(7));
            return candidates.FirstOrDefault();
        }

        public static bool IsNewerThanCurrent(string version)
            => SemanticVersion.Parse(version.TrimStart('v')) > SemanticVersion.Parse(CurrentVersion);

        public static async Task OpenInstallerAsync(LinuxGuiUpdateInfo update)
        {
            if (!CanInstall || !IsNewerThanCurrent(update.Version))
                throw new InvalidOperationException("This installation is managed outside the local installer.");
            await DownloadAndOpenInstallerAsync(update, DownloadClient);
        }

        internal static async Task DownloadAndOpenInstallerAsync(LinuxGuiUpdateInfo update, HttpClient client)
        {
            var temp = Directory.CreateTempSubdirectory("ckan-linux-update-");
            try
            {
                var archive = Path.Combine(temp.FullName, ArchiveName);
                using (var source = await client.GetStreamAsync(ReleasesUrl + "/download/" + update.Version + "/" + ArchiveName))
                using (var file = File.Create(archive))
                    await source.CopyToAsync(file);
                await Task.Run(() => PrepareInstaller(archive, temp.FullName, update.Digest));
                var executable = Path.Combine(temp.FullName, "CKAN-Linux-Installer", "CKAN-Linux-Installer");
                using var installer = Process.Start(new ProcessStartInfo(executable) { UseShellExecute = false })
                    ?? throw new IOException("Could not start the downloaded installer.");
            }
            catch
            {
                temp.Delete(true);
                throw;
            }
        }

        internal static void PrepareInstaller(string archive, string directory, string digest)
        {
            using var file = File.OpenRead(archive);
            if (!Convert.ToHexString(SHA256.HashData(file)).Equals(digest, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("The downloaded installer did not match the release checksum.");
            ZipFile.ExtractToDirectory(archive, directory);
            foreach (var name in new[] { "CKAN-Linux-Installer", "install-files/bin/ckan-linux", "install-files/lib/ckan-linux/CKAN-LinuxGUI" })
            {
                var path = Path.Combine(directory, "CKAN-Linux-Installer", name);
                if (OperatingSystem.IsLinux())
                    File.SetUnixFileMode(path, File.GetUnixFileMode(path) | UnixFileMode.UserExecute);
            }
        }

        private sealed class Asset
        {
            [JsonPropertyName("name")] public string? Name { get; set; }
            [JsonPropertyName("digest")] public string? Digest { get; set; }
        }

        private sealed class GitHubRelease
        {
            [JsonPropertyName("assets")] public List<Asset> Assets { get; set; } = new();

            [JsonPropertyName("tag_name")]
            public string? TagName { get; set; }

            [JsonPropertyName("name")]
            public string? Name { get; set; }

            [JsonPropertyName("draft")]
            public bool Draft { get; set; }

            [JsonPropertyName("prerelease")]
            public bool Prerelease { get; set; }
        }
    }

    internal sealed class LinuxGuiUpdateInfo
    {
        public LinuxGuiUpdateInfo(string version,
                                  string name,
                                  bool   prerelease,
                                  string releaseUrl, string digest)
        {
            Version = version;
            Name = name;
            Prerelease = prerelease;
            ReleaseUrl = releaseUrl;
            Digest = digest;
        }

        public string Version { get; }

        public string Name { get; }

        public bool Prerelease { get; }

        public string ReleaseUrl { get; }
        public string Digest { get; }

        public string DisplayVersion
            => string.Equals(Version, Name, StringComparison.OrdinalIgnoreCase)
                ? Version
                : $"{Version} ({Name})";
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Text.Json;
using NUnit.Framework;
using CKAN.LinuxGUI.Services;

namespace CKAN.LinuxGUI.VisualTests
{
    [TestFixture]
    public class LinuxGuiUpdateTests
    {
        [TestCase(true, "v0.2.0-beta.10")]
        [TestCase(false, "v0.1.0")]
        public void PicksHighestEligibleVersion(bool beta, string expected)
        {
            var assets = new[] { new { name = "CKAN-Linux-Installer-linux-x64.zip", digest = "sha256:" + new string('a', 64) } };
            var releases = new[] {
                new { tag_name = "ckan-linux-installer-beta.1", assets, draft = false },
                new { tag_name = "v0.2.0-beta.2", assets, draft = false },
                new { tag_name = "v0.1.0", assets, draft = false },
                new { tag_name = "v9.0.0", assets, draft = true },
                new { tag_name = "v0.2.0-beta.10", assets, draft = false }
            };
            var update = LinuxGuiUpdateService.SelectRelease(JsonSerializer.Serialize(releases), beta);
            Assert.That(update?.Version, Is.EqualTo(expected));
        }

        [Test]
        public async Task LaunchUpdateNoticeOpensSettingsOnlyWhenSelected()
        {
            var opened = 0;
            Task OpenSettings() { opened++; return Task.CompletedTask; }

            await MainWindow.HandleLaunchUpdateChoiceAsync(1, OpenSettings);
            Assert.That(opened, Is.Zero);
            await MainWindow.HandleLaunchUpdateChoiceAsync(0, OpenSettings);
            Assert.That(opened, Is.EqualTo(1));
        }

        [Test]
        public void EmptyReleaseListMeansNoUpdate()
        {
            Assert.That(LinuxGuiUpdateService.SelectRelease("[]", false), Is.Null);
        }

        private sealed class PackageResponse : HttpMessageHandler
        {
            private readonly byte[] bytes;
            public PackageResponse(byte[] bytes) => this.bytes = bytes;

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
            {
                Assert.That(request.RequestUri?.AbsoluteUri, Is.EqualTo(LinuxGuiUpdateService.ReleasesUrl
                    + "/download/v1.0.0/CKAN-Linux-Installer-linux-x64.zip"));
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(bytes) });
            }
        }

        [Test]
        public async Task VerifiedUpdateInstallsWithoutOpeningInstaller()
        {
            var home = Directory.CreateTempSubdirectory("ckan-update-test-");
            try
            {
                using var buffer = new MemoryStream();
                using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, true))
                {
                    zip.CreateEntry("CKAN-Linux-Installer/CKAN-Linux-Installer");
                    zip.CreateEntry("CKAN-Linux-Installer/install-files/bin/ckan-linux");
                    zip.CreateEntry("CKAN-Linux-Installer/install-files/lib/ckan-linux/CKAN-LinuxGUI");
                    using var script = new StreamWriter(zip.CreateEntry("CKAN-Linux-Installer/build/install-files.sh").Open());
                    script.WriteLine("#!/bin/bash");
                    script.WriteLine("printf installed > \"$2/installed\"");
                }
                var bytes = buffer.ToArray();
                using var client = new HttpClient(new PackageResponse(bytes));
                var update = new LinuxGuiUpdateInfo("v1.0.0", "stable", false, "", Convert.ToHexString(SHA256.HashData(bytes)));
                var states = new List<string>();

                await LinuxGuiUpdateService.InstallDownloadedUpdateAsync(update, client, home.FullName, states.Add);

                Assert.That(File.ReadAllText(Path.Combine(home.FullName, "installed")), Is.EqualTo("installed"));
                Assert.That(states, Is.EqualTo(new[] { "Downloading…", "Installing…" }));
            }
            finally { home.Delete(true); }
        }

        [Test]
        public void UnverifiedUpdateDoesNotInstall()
        {
            var home = Directory.CreateTempSubdirectory("ckan-update-test-");
            try
            {
                using var client = new HttpClient(new PackageResponse(new byte[] { 1, 2, 3 }));
                var update = new LinuxGuiUpdateInfo("v1.0.0", "stable", false, "", new string('0', 64));
                var states = new List<string>();
                Assert.ThrowsAsync<InvalidDataException>(async () =>
                    await LinuxGuiUpdateService.InstallDownloadedUpdateAsync(update, client, home.FullName, states.Add));
                Assert.That(home.GetFileSystemInfos(), Is.Empty);
                Assert.That(states, Is.EqualTo(new[] { "Downloading…" }));
            }
            finally { home.Delete(true); }
        }

        [Test]
        public void FailedInstallationReportsError()
        {
            var home = Directory.CreateTempSubdirectory("ckan-update-test-");
            try
            {
                using var buffer = new MemoryStream();
                using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, true))
                {
                    zip.CreateEntry("CKAN-Linux-Installer/CKAN-Linux-Installer");
                    zip.CreateEntry("CKAN-Linux-Installer/install-files/bin/ckan-linux");
                    zip.CreateEntry("CKAN-Linux-Installer/install-files/lib/ckan-linux/CKAN-LinuxGUI");
                    using var script = new StreamWriter(zip.CreateEntry("CKAN-Linux-Installer/build/install-files.sh").Open());
                    script.WriteLine("#!/bin/bash");
                    script.WriteLine("echo 'test install failure' >&2; exit 1");
                }
                var bytes = buffer.ToArray();
                using var client = new HttpClient(new PackageResponse(bytes));
                var update = new LinuxGuiUpdateInfo("v1.0.0", "stable", false, "", Convert.ToHexString(SHA256.HashData(bytes)));
                var error = Assert.ThrowsAsync<IOException>(async () =>
                    await LinuxGuiUpdateService.InstallDownloadedUpdateAsync(update, client, home.FullName, _ => { }));
                Assert.That(error!.Message, Does.Contain("test install failure"));
            }
            finally { home.Delete(true); }
        }

        [Test]
        public void OnlyExtractsVerifiedPackage()
        {
            var temp = Directory.CreateTempSubdirectory();
            try
            {
                var path = Path.Combine(temp.FullName, "fixture.zip");
                using (var zip = ZipFile.Open(path, ZipArchiveMode.Create))
                    foreach (var name in new[] { "CKAN-Linux-Installer", "install-files/bin/ckan-linux", "install-files/lib/ckan-linux/CKAN-LinuxGUI" })
                        zip.CreateEntry("CKAN-Linux-Installer/" + name);
                Assert.Throws<InvalidDataException>(() => LinuxGuiUpdateService.PrepareInstaller(path, temp.FullName, new string('0', 64)));
                Assert.That(temp.GetDirectories(), Is.Empty);
                var digest = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
                LinuxGuiUpdateService.PrepareInstaller(path, temp.FullName, digest);
                Assert.That(File.Exists(Path.Combine(temp.FullName, "CKAN-Linux-Installer/CKAN-Linux-Installer")));
            }
            finally { temp.Delete(true); }
        }
    }
}

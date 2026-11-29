# Building CKAN Linux

CKAN Linux targets .NET 8 and uses a Cake Frosting build project. Mono,
WinForms, ILRepack, and the old combined `ckan.exe` are not part of this fork's
build.

For the dev launcher, source layout, and logs, see the
[developer guide](../LinuxGUI/README.md).

## Requirements

- A Linux x86-64 environment
- .NET 8 SDK or newer (the build tool can run on a newer installed runtime)
- A POSIX-compatible shell
- Git

Most generated files are written under `_build/`. The graphical installer
project also creates `LinuxInstaller/bin/` and `LinuxInstaller/obj/`.

## Main desktop build

The default target publishes the self-contained Avalonia app and assembles its
install-shaped package layout:

```bash
./build.sh --configuration=Release
```

Outputs:

- `_build/publish/CKAN-LinuxGUI/linux-x64/`
- `_build/package/ckan-linux/linux-x64/`

Use `./build.sh LinuxGUI` to publish without staging the package, or
`./build.sh LinuxGUIPackage` to name the package target explicitly.

## Local source install

Run `./scripts/install-linuxgui.sh` to build and install under `~/.local`.
Use `--prefix PATH` to choose another installation prefix. The install replaces
existing CKAN Linux app files at that prefix.

## Graphical installer ZIP

Build the self-contained Linux x64 app and its graphical installer (requires
the `zip` command):

```bash
bash scripts/build-release-installer.sh
```

The ZIP is written to
`_build/release-installer/CKAN-Linux-Installer-linux-x64.zip`. Extract it and
open `CKAN-Linux-Installer` to install the app under `~/.local`. Git and the
.NET SDK are required to build the ZIP, but not to install from it. The
installer replaces existing CKAN Linux app files under `~/.local`. Its optional
cleanup removes the extracted installer and a matching ZIP alongside it; CKAN
settings and game data are preserved.

### Publishing an app update

Set `CurrentVersion` in `LinuxGUI/Services/LinuxGuiUpdateService.cs` before
building the release. Tag that commit with the same semantic version prefixed
with `v` (for example, `v0.1.0-beta.2`) and attach
`CKAN-Linux-Installer-linux-x64.zip` to its GitHub release. Each new app
update needs a higher version. The app checks the asset against the SHA-256
digest supplied by GitHub before opening the installer.

Beta builds consider newer stable and prerelease versions. Stable builds
consider stable releases. The installer update is available for the standard
x86-64 installation under `~/.local`. Nix installations update through Nix.

## Optional CLI

```bash
./build.sh CLI --configuration=Release
_build/publish/CKAN-CmdLine/linux-x64/CKAN-CmdLine version
```

The CLI is a separate self-contained Linux executable. It is retained for
scripting and recovery and does not launch a graphical or terminal UI.

## Tests

```bash
./build.sh Test --configuration=Release
```

This builds the net8 product/test dependency graph and runs the NUnit suite.
To rerun an already built test graph, use `./build.sh Test+Only`.

Visual regression tests are separate:

```bash
./build.sh LinuxGUIVisualTests --configuration=Release
```

## Optional maintainer tooling

NetKAN metadata tooling remains available but is not a default product output:

```bash
./build.sh Netkan --configuration=Release
```

Its self-contained output is written to
`_build/publish/CKAN-NetKAN/linux-x64/`.

## Distribution packages

After producing the LinuxGUI package layout:

```bash
./build.sh deb --configuration=Release
./build.sh rpm --configuration=Release
```

These packages contain `ckan-linux` only. They do not install a `ckan` command,
Mono runtime, WinForms client, or ConsoleUI. See [packaging.md](packaging.md)
for the required packaging tools and output locations.

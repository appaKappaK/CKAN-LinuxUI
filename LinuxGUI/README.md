# CKAN Linux GUI

This directory contains the Linux-first Avalonia shell for CKAN.

## Entry Points

The installed desktop command is `ckan-linux`. The package launcher lives at
`usr/bin/ckan-linux` and execs the self-contained Avalonia binary at
`usr/lib/ckan-linux/CKAN-LinuxGUI`.

The app binary starts in `LinuxGUI/Program.cs`, which initializes LinuxGUI
logging and starts Avalonia with the classic desktop lifetime. `App.axaml.cs`
then registers the app services and opens `Shell/MainWindow.axaml`.

Debian and RPM packages built from this repository install this app directly as
`ckan-linux`. They do not install the retired Mono dispatcher, WinForms client,
or terminal ConsoleUI.

## Source Layout

The Linux GUI app keeps startup files at the `LinuxGUI/` root and groups the
desktop surface by role:

- `Shell/` contains `MainWindow`, its view model partials, and startup shell
  state.
- `Windows/` contains secondary dialogs and utility windows.
- `Models/` contains Linux GUI view-model support items used by bindings.
- `Services/` contains Linux GUI service adapters and controller glue.

## Using CKAN Linux

For browser, Review, and mod-management behavior, see the
[usage guide](../doc/linuxgui-usage.md).

## Build and packaging

See the [build guide](../doc/building.md) for requirements, build targets,
installer and distribution packages, and test commands. For local installation
and NixOS instructions, see the [main README](../README.md#installation).

After changing .NET package references, regenerate the Nix dependency lock with
`nix build .#default.passthru.fetch-deps -o fetch-deps` followed by
`./fetch-deps nix/nuget-deps.json`. Flakes must be enabled for these commands.

## Development

Launch the Linux shell with a separate XDG home:

```bash
./scripts/run-linuxgui-dev.sh
```

To test the first-run instance picker with fake entries, run:

```bash
CKAN_LINUX_DEV_FAKE_INSTANCES=1 ./scripts/run-linuxgui-dev.sh
```

Fake entries are for UI testing and are not saved as real CKAN instances.

The launcher uses separate configuration and app-data paths, but it links the
host CKAN repository and download-cache directories into the dev home when
they exist and the corresponding dev directories are absent or empty. Those
linked directories are shared, so repository refreshes and cache changes can
affect the normal CKAN data. Game instances selected in the dev environment
also point to their actual game directories.

If the checked-in `LinuxGUI`, `App`, `Core`, or `PluginCompat` sources are newer
than the local framework-dependent dev build, the launcher automatically refreshes
`_build/out/CKAN-LinuxGUI/Debug/bin/net8.0/` before starting the app. Override
that with `CKAN_LINUX_DEV_BUILD_CONFIGURATION=Release` if you intentionally want
the dev launcher to track the Release output path.

By default this uses:

- `~/.ckan-linux-dev/data`
- `~/.ckan-linux-dev/config`
- `~/.ckan-linux-dev/cache`
- `~/.ckan-linux-dev/run`

You can override the base directory with:

```bash
CKAN_LINUX_DEV_HOME=/path/to/dev-home ./scripts/run-linuxgui-dev.sh
```

Skip the automatic rebuild check if you deliberately want to launch the current
artifacts as-is:

```bash
CKAN_LINUX_DEV_SKIP_BUILD=1 ./scripts/run-linuxgui-dev.sh
```

## Settings and Logs

The Linux shell stores its app-wide UI settings in a separate file. By default
it writes:

- settings: `~/.local/share/CKAN/linuxgui.settings.json`
- shared CKAN data: `~/.local/share/CKAN/`

Some settings are stored per game instance in that instance's
`CKAN/GUIConfig.json`.

The Linux shell initializes logging from `log4net.linuxgui.xml`. When you use
`./scripts/run-linuxgui-dev.sh`, the launcher writes a dev
session log and installs a debug-level log4net config in the isolated `run/`
directory.

The main dev log files are:

- session log: `~/.ckan-linux-dev/run/ckan-linux-session.log`
- per-run session log: `~/.ckan-linux-dev/run/ckan-linux-session-YYYYMMDD-HHMMSS.log`
- debug app log: `~/.ckan-linux-dev/run/ckan-linux-debug.log`

The session log captures launcher decisions, selected binary, XDG paths, and
all stdout/stderr from the app process. The debug app log captures log4net
output at `DEBUG` level.

By default, `run-linuxgui-dev.sh` keeps the app's stdout/stderr out of the
terminal and writes it only to the session log. If you want the old mirrored
behavior for a debugging session, launch with:

```bash
CKAN_LINUX_DEV_STREAM_STDIO=1 ./scripts/run-linuxgui-dev.sh
```

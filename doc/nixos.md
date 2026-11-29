# CKAN Linux on NixOS

See the [main README](../README.md#nixos) for installation instructions.
The Nix package uses a profile rather than the `~/.local` installer.

After installation, launch **CKAN Linux** from your app menu, or run `ckan-linux`. If it doesn't
appear in the app menu immediately, log out and back in. If both
`nix-command` and `flakes` are already enabled, the
`--extra-experimental-features` option can be left out. The package uses a
Nix profile rather than the `~/.local` installer.
After installation, you can delete the cloned `CKAN-LinuxUI` folder. Keep it
if you want to update from the same checkout later.

To remove the package, run:

```bash
nix --extra-experimental-features nix-command profile remove CKAN-LinuxUI
```

To update, remove it first, then run these commands from the clone:

```bash
git pull --ff-only
nix --extra-experimental-features 'nix-command flakes' profile add .#default
```

If you deleted the clone, clone it again first. Removal preserves game files and CKAN instance
data. You can try the package without installing it using
`nix --extra-experimental-features 'nix-command flakes' run .#default` from
the repository root.


# Using CKAN Linux

The app starts on the mod browser for the current instance. When no saved
browser filter is active, the default mod list is `Installed`, so cleanup and
updates are the first view instead of the full catalog. If no installed mods are
detected, the browser falls back to `All`. Installed startup snapshots are
sorted by mod name from A-Z before the full catalog data is available.

If no active instance is selected, or if the saved/default instance cannot be
activated, LinuxGUI opens a first-run instance picker over the normal browser
shell. Pick a registered instance from the table, then use `Open Install` to
load the mod browser. Invalid or unavailable instance paths are reported inline
in the picker instead of taking over the app with a separate error page.

The first-run picker can be stress-tested in development with fake entries:

```bash
CKAN_LINUX_DEV_FAKE_INSTANCES=1 ./scripts/run-linuxgui-dev.sh
```

Fake entries are only for dev UI testing; they are not written as real CKAN
instances.

Refreshing the catalog temporarily replaces the browser rows with the matching
skeleton table until the reload finishes. During that work the header action
changes from `Reload` to `Reloading...`. On cold start, catalog loading uses
`Loading...` instead so the first load does not read like a user-triggered
reload. An explicit reload now reopens the current CKAN registry from disk
before rebuilding the browser and rescans unmanaged `GameData` DLLs, so changes
made outside the current session, including manually installed DLL mods such as
`scatterer`, are reflected without closing and reopening CKAN Linux.

Actions are queued before they are applied. Use the `Review` tab to inspect
what CKAN Linux is about to do:

- direct installs, updates, removals, and downloads
- required dependency installs, which CKAN resolves automatically
- dependent removals when a queued removal would break another installed mod
- removable auto-installed dependencies that are no longer needed
- conflicts or provider choices that need user input
- optional recommendations, suggestions, and supported integration mods

The mod browser supports normal desktop multi-selection. Shift-click selects a
continuous range, while Ctrl-click adds or removes individual rows. When more
than one mod is selected, the details pane offers separate bulk install, update,
and remove buttons for whichever selected mods are eligible for each action.
Modifier-clicking does not open the details pane. Plain-click an already selected
row to open, switch, or close its details without clearing the larger selection.

After an uninstall, CKAN may preserve directories containing unregistered
configuration files. The completion dialog lists those directories and offers
`Remove Leftover` or `Remove Leftovers`. Cleanup rechecks that the directories
are inside a mod folder and contain no files owned by an installed mod, then
removes the leftovers and any empty parent mod folders.

Optional recommendations, suggestions, and supported mods are informational.
Use the `View` button on each optional section to open Browse filtered to those
mods, queue any extras you want, then use the `Close` button in the notice above
the mod list to return to Review. The `Apply Changes` button does not require
reviewing optional extras first.

Required virtual dependencies are different. If several mods provide the same
required dependency, apply opens a provider-choice dialog. The dialog is capped
to a scrollable list and shows the provider identifier, display name, and any
available CKAN hints such as version, cache state, download count, and summary
so large provider sets do not take over the screen.

Long overwrite and conflict-style prompts also use a scrollable detail block so
the confirmation buttons remain reachable even when the prompt includes a large
file list.

The `Mods` menu includes maintenance actions for large cleanup passes:

- `Clean up missing installed mods` immediately removes stale CKAN registry
  entries for CKAN-managed mods whose registered files were manually deleted,
  prunes stale autodetected DLL records, then reloads the browser.
- `Queue remove all installed mods` replaces the current apply queue with
  removals for CKAN-managed installed mods.

Review lists dependent removals and unused auto-installed dependencies under
`Auto-Removals`. Use `Keep` to preserve an item, or `View` to inspect the list in
Browse. Keeping a dependent while removing a required dependency can leave that
mod unable to work until the dependency is restored.

Settings offers a `Show Review counts` switch with individual controls for the
five Review section badges. Turning the main switch off preserves the individual
choices for when counts are enabled again.

In Settings, `Automatically remove unused dependencies` controls automatic
removal of both dependent mods and unused auto-installed dependencies. Turning
it off leaves them installed for manual review.

`Mods > Installation History` opens as a non-modal utility window. Keep it open
while browsing the mod list to cross-reference saved snapshots against current
mods without repeatedly closing and reopening the history window.

Installation-history snapshots are kept unless you opt in to cleanup. In
Settings, enable `Prune installation history older than 30 days` if you want
CKAN Linux to remove old snapshot files when opening history or when the option
is enabled.

The active filter popout includes `External` for catalogued mods that are
present locally but were not installed through CKAN. `Replaceable` appears only
when replacements exist. Cache filters look at the download cache itself, so a
mod can remain marked cached after uninstalling if a matching archive is still
available in the cache.


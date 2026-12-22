# TIMS Extensions

Unofficial fixes and extras for
[Total Inventory Management System (TIMS)](https://thunderstore.io/c/valheim/p/Dwarf_Haven_Games/Total_Inventory_Management_System/).
This is not made by or affiliated with Dwarf Haven Games, and it contains none of TIMS's code. Install it
alongside TIMS.

## What it does

**Hotbar position fix.** Opening a chest or your inventory with TIMS installed can push extra hotkey bars,
such as the [ExtraSlots](https://thunderstore.io/c/valheim/p/shudnal/ExtraSlots/) quick slots, off the
bottom of the screen until you turn them off and on again. This keeps them in place.

## Multiplayer

Only players who want the fixes need it; the server does not. If both the server and a player have it, their
major and minor versions must match.

## Settings

Found in `BepInEx/config/jbmods.timsextensions.cfg`.

| Section | Setting | What it does | Default |
| --- | --- | --- | --- |
| Fixes | Hotbar position fix | Keeps hotkey bars on screen when a chest is opened. | On |
| Debug | Log hotbar moves | Logs when something other than TIMS moves a hotkey bar. | Off |

## Compatibility

Built and tested against TIMS 1.3.7. If a TIMS update changes something a feature relies on, that feature
turns itself off and says so in the BepInEx log; the rest keeps working.

## Development

The plugin targets .NET Standard 2.1, the newest API level of the Mono runtime Valheim uses; tests run on .NET 10.
Requires [mise](https://mise.jdx.dev/) (it installs the pinned .NET SDK).

```bash
mise run deps      # Valheim server assemblies (anonymous Steam) + pinned TIMS into .deps/
mise run build     # src/TimsExtensions/bin/Release/TimsExtensions.dll
mise run test      # unit tests + checks that every TIMS/Valheim member we use still exists
mise run package   # Thunderstore zip in dist/
mise run smoke     # boot a local dedicated server with the plugin; checks it loads and every feature starts
```

The smoke test cannot see client UI, so UI fixes still need a quick in-game check before release.

Valheim and TIMS files are only used as build and test references. They are never committed or packaged.

Releases are tag-driven: bump `<Version>` in `Directory.Build.props`, add a `CHANGELOG.md` entry, and push a
`vX.Y.Z` tag. The release workflow builds, tests, attaches the zip to a GitHub release and publishes to
Thunderstore after approval of the `thunderstore` environment.

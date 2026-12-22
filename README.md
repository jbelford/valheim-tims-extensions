# TIMS Extensions

Unofficial fixes and extras for
[Total Inventory Management System (TIMS)](https://thunderstore.io/c/valheim/p/Dwarf_Haven_Games/Total_Inventory_Management_System/).
This is not made by or affiliated with Dwarf Haven Games, and it contains none of TIMS's code. Install it
alongside TIMS.

## What it does

**Hotbar position fix.** Opening a chest or your inventory with TIMS installed can push extra hotkey bars,
such as the [ExtraSlots](https://thunderstore.io/c/valheim/p/shudnal/ExtraSlots/) quick slots, off the
bottom of the screen until you turn them off and on again. This keeps them in place.

**Fewer false "chest is in use" messages.** Building, crafting or loading from chests sometimes said "A chest
with the materials is in use" when nobody was using it. Two causes are fixed: a request to use a chest that
went unanswered blocked that chest for 30 seconds (now it is retried after 2), and a chest whose user left the
game with it open stayed marked "in use" until its contents changed.

**Optional category restriction.** Once you tick categories for a chest, TIMS refuses anything else you try to
put in it by hand or with Place stacks. A server setting decides whether chests do that by default, and each
chest gets a **Refuse other items** box in Chest Settings to override it. Quick Sort and Auto Pickup still send
items only to chests whose categories accept them.

**Default chest sort.** Player-built chests nobody has chosen a "Keep sorted by" for use a server-wide default, for example
Type. Whatever a player picks in Chest Settings, including Nothing, sticks for that chest. Tombstones, carts and
ships are left alone.

**Fuel from chests.** Pressing E on anything's fuel input when you carry none of its fuel fills it from your
base's chests, just like TIMS's Shift+E. That covers fires, torches, braziers, ovens, smelters, blast furnaces
and shield generators. Fuel you carry is still used first, and fires that can be switched off still switch off.
What a station processes (ore, food, wood for a kiln) is not affected.

## Multiplayer

Only players who want the changes need it; the server does not. Install it on the server too if you want the
**Chests** settings to apply to everyone: the server's values are then sent to every player, and only admins
can change them. If both the server and a player have it, their major and minor versions must match.

## Settings

Found in `BepInEx/config/jbmods.timsextensions.cfg`.

| Section | Setting | What it does | Default |
| --- | --- | --- | --- |
| Fixes | Hotbar position fix | Keeps hotkey bars on screen when a chest is opened. | On |
| Fixes | Chest access fixes | Retries unanswered chest requests sooner and clears stale "in use" flags. | On |
| Chests | Refuse other items by default | Chests refuse items outside their categories when filled by hand or with Place stacks. Server-wide. | On |
| Chests | Default keep sorted by | Nothing, Name, Type, Weight, Quantity or Value, for chests without their own choice. Server-wide. | Nothing |
| Chests | Fuel fires from chests | E on a fuel input (fires, ovens, smelters, ...) uses fuel from your chests when you carry none. Needs TIMS's Load From Chests. Server-wide. | On |
| Debug | Log hotbar moves | Logs when something other than TIMS moves a hotkey bar. | Off |
| Debug | Log chest access | Logs chest request retries and cleared "in use" flags. | Off |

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

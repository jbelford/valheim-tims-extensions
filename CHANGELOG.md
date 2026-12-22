# Changelog

## 0.2.1

- Changed: E now loads every station from your chests when you carry nothing it takes, not just fires: ore,
  oven and smelter fuel, kiln wood, food, mead bases and turret ammo. It adds one item, like E from your
  inventory; Shift+E still fills it completely. The setting is now **Load from chests with E** (it replaces
  **Fuel fires from chests**).

## 0.2.0

- Fixed: false "A chest with the materials is in use" messages. Unanswered chest requests are retried after
  2 seconds instead of 30, and chests left open by players who quit no longer stay "in use".
- New: optional category restriction. A server setting and a per-chest **Refuse other items** box decide
  whether chests refuse items outside their ticked categories when filled by hand or with Place stacks.
- New: default chest sort. Chests without their own "Keep sorted by" use a server-wide default.
- New: pressing E on a fire when you carry no fuel fills it from your base's chests.

## 0.1.0

- New: hotbar position fix. Opening a chest no longer pushes the ExtraSlots quick slots (or other extra
  hotkey bars) off the screen.

# Neon Coast — Unity 6 Android game

**Neon Coast** is an original open-world city game for Android, inspired by
the *loop* of modern open-world crime games (drive / shoot / evade the
police / do short jobs) — not a copy of any existing game.

**Legal line:** everything here is original. No assets, characters,
names, music or trademarks from the big console game that inspired this
loop are used anywhere in the game, the code or this repo. Characters,
places, story and music are invented for Neon Coast.

## The game

You are **Rio**, just out of prison, in debt to the fixer **Sal**. Your
partner **Mara** texts you jobs. One neon beach district, about 600×600 m:
ocean on the west, sand beach, a road grid, pastel buildings with neon
signs, palms, a marina and a safehouse.

- **Drive** — 5 parked cars around the district, 8 traffic cars you can
  take, plus a boat at the marina. Arcade handling, no wheel physics.
- **Shoot** — pistol + SMG, auto-aim assist, muzzle flash, reload.
- **Heat** — simplified 1–5 star wanted system. Police spawn in waves.
  Break line of sight for 12 seconds to drop a star; the safehouse clears
  Heat.
- **Jobs** — 8 hand-authored missions, then free roam with repeatable side
  jobs:
  1. First Pickup — grab a package at the north lot
  2. Hold the Line — clear a rival crew at the plaza
  3. Corner Store — hold the store 6 seconds (the alarm brings heat)
  4. Hot Wheels — getaway to the east docks in 90 seconds
  5. Cab Call — pick up a fare, drop them west
  6. Bank Run — collect the bag, bring it to Sal's garage
  7. Marina Run — reach the boat and get gone
  8. The Last Score — finale shootout, then get home
- **Phone** — PHONE button opens messages from Mara/Sal, a big map, the
  radio and your stats. The game pauses while the phone is open.
- **Radio** — 3 original stations made in code (Neon Wave, Solana Latin,
  Bay Lo-Fi). No licensed music.
- **City life** — 24 pedestrians who walk, idle and flee from gunfire, and
  traffic looping the roads.
- **Save** — cash, jobs done and best getaway time in PlayerPrefs.

## Controls (touch, landscape)

| Control | What it does |
|---|---|
| Left joystick | Move on foot / drive (steer + throttle) |
| Drag right half | Look around |
| FIRE | Shoot (on foot) / HORN (driving) |
| JUMP | Jump |
| ENTER / EXIT | Get in / out of the nearest car |
| RLD | Reload |
| GUN | Switch pistol / SMG |
| RADIO | Next radio station |
| PHONE | Open the phone (pauses the game) |

Keyboard (editor testing only): WASD/arrows move, mouse looks, Space jump,
F fire, E enter, R reload, Q switch weapon, P phone.

## Tech

- Unity **6000.0.58f2**, built-in render pipeline, **no URP**, no Input
  System package, no TextMeshPro, no external assets.
- The scene (`Assets/Scenes/Main.unity`) is **empty**. Everything — city,
  camera, sun, HUD, player, cars — is built at runtime by `GameManager`
  (`[RuntimeInitializeOnLoadMethod]`), the same pattern as the flight-sim
  build that already succeeded in Unity Build Automation.
- Cars use a simple arcade controller (transform movement + a forward
  sphere-cast). **No WheelCollider** — that needed a Vehicles module and
  failed a cloud build before.
- Target **30 fps**, landscape only. Everything is Unity primitives
  (Cube / Cylinder / Sphere / Plane) and code-built UI (`UnityEngine.UI`).

## Build via Unity Build Automation (phone-only, no PC)

1. Push this folder to GitHub (`main` branch): `Assets/`, `Packages/`,
   `ProjectSettings/`.
2. In Unity Build Automation (https://cloud.unity.com), create a project,
   connect the repo (GitHub, branch `main`).
3. Target: **Android**. Builder OS: Windows. Unity version: auto-detect
   (6000.0.58f2 from `ProjectSettings/ProjectVersion.txt`).
4. Credentials: **auto-generated debug keystore** for the first test build.
   Bundle ID: `com.tanjim.neoncoast`.
5. Save the configuration, then **Build** from Build History. The APK
   appears on the Artifacts tab when it finishes.
6. Install the APK on the phone and sideload (Play Protect may ask —
   allow the install).

Do **not** use GitHub Actions / GameCI for this project — that route failed
on the license file before, and the activation-file workflow is
discontinued. Unity Build Automation is the route that works.

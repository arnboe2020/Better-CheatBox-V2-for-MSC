# Better Cheatbox V2

> **Disclaimer:** About 80+% of this mod was made with Google AI Studio.

My own version and spiritual successor to the original **Better Cheatbox** mod by **els122** for *My Summer Car*.

Rebuilt around a black-and-red UI with a few quality-of-life additions: a selective per-vehicle/per-fluid refiller, freezeable daylight/time scaling, crash-safe fast-forward waiting, and a read-only **F9 Live Tuning Monitor** you can leave open while working on the Satsuma.

## Installation

1. Make sure **MSCLoader** is installed for *My Summer Car*.
2. Download `BetterCheatboxV2.dll` from the Releases page.
3. Put `BetterCheatboxV2.dll` into whichever `Mods` folder you selected when installing MSCLoader:
   - `%USERPROFILE%\AppData\LocalLow\Amistech\My Summer Car\Mods`
   - `Documents\MySummerCar\Mods`
   - Your Steam game folder (`...\Steam\steamapps\common\My Summer Car\Mods`)
4. Start the game and load a save. The mod stays hidden on the main menu and activates once you are in-game.

## Hotkeys

- **K** — Opens/closes the main cheat menu (`Esc` also closes it). Disabled on the main menu and during active fast-forward waits.
- **F9** — Toggles the Live Tuning Monitor HUD. Strictly read-only, so it won't freeze your character or take over your mouse while wrenching.
- **Esc** — Cancels a running Fast-Forward Wait or closes the `K` menu.

All hotkeys can be rebound under **MSCLoader -> Mod Settings -> Better Cheatbox V2**.

---

## Main Menu (`K`)

### Top Bar
Shows the current in-game day and 24-hour clock (with `(STOPPED)` if time is frozen), your current money (`mk`), an `F9 Monitor: ON/OFF` toggle, and an `X` button to close the menu.

### Left Column — Teleports & Satsuma

If you are holding an item (like a mail envelope or a car part), it gets stabilized across teleports so it stays in your hand instead of dropping behind.

- **Ground Snap**: Casts a ray straight down at the destination so you land cleanly on the ground instead of falling under the map. Turn it off if you want exact preset coordinates.
- **Teleport me to:** Clicking any spot teleports you there right away and marks it as your active destination for **TP Satsuma -> \<Location\>**:
  - **Home** — Spawns you safely in the yard away from the driveway so you don't land on top of the Satsuma.
  - **Teimo's Shop** — Outside the store in Peräjärvi.
  - **Lindell Inspection** — Right outside the inspection bay.
  - **Fleetari Repair Shop** — Outside Fleetari's shop in Loppe.
  - **Haunted Mansion** — Outside the old mansion in Loppe.
  - **Loppe House (Mod)** — Preset spawn for the modded Loppe house.
  - **Airfield Drag Strip** — At the airstrip.
  - **Dirt Rally Course** — Along the rally course.
  - **Landfill (Couch)** — At the landfill.
- **Satsuma Teleport:**
  - **TP Me To Satsuma** — Moves you right next to the driver side of the Satsuma.
  - **Bring Satsuma Here** — Spawns the Satsuma upright 4.5 meters in front of where you're looking.
  - **TP Satsuma -> \<Location\>** — Moves the Satsuma to your selected map location and places you beside it.

### Middle Column — Player, Police, Movement, Money & Save

- **Needs:**
  - **Needs: frozen (God Mode)** — Locks thirst, hunger, stress, fatigue, dirtiness, and urine at `0` and prevents death. Adds a `GOD MODE` label above the day counter while on.
  - **Reset Needs** — One-time reset of all needs back to `0`.
  - **Set Full Fatigue** — Turns off God Mode and sets fatigue to `100` so you can sleep immediately.
- **Police:**
  - **Police: on road / no** — Turns the highway police checkpoints on or off.
  - **Cops: at home / no** — Turns police waiting outside your house on or off.
  - **Clear Police Fines** — Clears unpaid fines, wanted status, and jail days.
- **Movement:**
  - **Noclip** — Lets you fly through terrain and walls (`W/A/S/D` to move, `Space` to go up, `Left Ctrl` to go down, `Left Shift` for `2.5x` speed, scroll wheel to change fly speed on the go, or `Left Alt` + scroll for small adjustments).
  - **NoClip Speed Slider** — Base fly speed from `1` to `120 m/s`.
- **Money:**
  - **+5,000 / +20,000 / +100,000** — Adds that amount of `mk` to your wallet.
  - **Custom Box + Apply** — Sets your money to whatever exact number you type in.
- **Save game** — Triggers MSC's normal save and exits back to the main menu.

### Right Column — Satsuma, F9 Target, Skips & Panels

- **Refill... (Choose Vehicle & Fluids)** — Opens the Selective Refill window (explained below).
- **Tighten Bolts** — Sets bolt stages on Satsuma parts to fully tightened (`8`).
- **Unflip Satsuma** — Lifts the Satsuma slightly, kills its momentum, and levels it upright.
- **F9 Tuning Monitor Target:** Switches the F9 readout between **Inspection Pass** (default) and **Power + Reliability**, plus a button to show/hide the F9 window directly.
- **Skips:**
  - **Skip Post Order** — Finishes the mail order timer so ordered parts/envelopes arrive right away.
  - **Skip Fleetari Work** — Finishes active repair shop jobs immediately (`_OrderTime = 0`) without needing to drive away first.
- **Menus:** Opens the **Timescaler & Skips** and **Keys** side panels.

---

## Selective Refill Overlay (`Refill...`)

Instead of blindly refilling everything, you pick which vehicles and which fluids you want:

- **Vehicles** (with tank sizes): `Satsuma (36L)`, `Hayosiko (40L)`, `Gifu (300L)`, `Kekmet (65L)`, `Ferndale (79L)`, `Ruscko (30L)`, `Jonnez ES (3.4L)`, `Boat (4L)`, plus **Satsuma Only** and **All** quick buttons.
- **Fluids:**
  - **Fuel** — Fills each selected vehicle's fuel tank to full capacity.
  - **Motor Oil** — Tops up engine oil.
  - **Coolant** — Fills radiator coolant/water (`5.5L` on Stock Radiator, `7.5L` on Racing Radiator for Satsuma).
  - **Brake & Clutch** — Tops up brake and clutch master cylinder reservoirs.
  - **Battery** — Restores battery charge (`CurrentCharge = 125`) and clears dead flags.

Once you hit Refill, the bottom log tells you exactly how many liters of fuel went into each vehicle and which extra fluids were topped up.

---

## Side Panels

### Timescaler & Skips
- **Show Clock HUD on Screen** — Draws a small `DAY HH:MM` clock next to MSC's Day counter (`[STOP]` shows next to it when time is frozen).
- **Stop Time: ON / OFF** — Freezes the sun position and in-game clock at the current minute so it stays bright indefinitely, while driving, physics, and everything else keep running at normal speed.
- **Day Speed / Timescale** — Changes how fast the in-game day moves (turning this on automatically unfreezes Stop Time):
  - `1 hour = 1 sec` (`2`)
  - `Default` (`600`, vanilla ~5 real minutes per in-game hour)
  - `1 hour = 1 hour` (`7200`, 1:1 real-time day)
  - **Custom + Apply** — Any value from `0.25` to `86400`.
- **Fast-Forward Wait** — Advances MSC's sun/clock without touching Unity's `Time.timeScale` (kept at `1.0` so vehicle physics don't glitch or crash). Your movement is temporarily locked while waiting:
  - Quick jumps: `+1h`, `+2h`, `+4h`, `+8h` or jump straight to `08:00`, `12:00`, `20:00`, `22:00`.
  - Custom wait: set **Wait Hours** (`0.5 - 24h`), **Speed** (`0.5 - 10 h/s`), and optionally **Freeze Needs While Waiting**. Press `Esc` or click **Cancel Wait** to stop early.
- **Skips:** Shortcuts for **Skip post order**, **Skip repair work**, and **Skip kilju wait** (sets kilju bucket fermentation `Time = 1000`).
- **Day:** Jump straight to any day from **Monday** to **Sunday**.

### Keys
Shows `yes` / `no` toggles (or `not found`) for `Ferndale Key`, `Gifu Key`, `Hayosiko Key`, `Home Key`, `Ruscko Key`, and `Satsuma Key`.

---

## Live Tuning Monitor (`F9`)

Read-only telemetry and tuning guide for the Satsuma. Resets its cached game objects automatically when you return to the main menu or start a new save so it re-binds cleanly on the next load.

### Satsuma — Live Telemetry
- **Speed / Gear & Engine RPM** — Live speed (`km/h`), current gear, and RPM.
- **Final Drive Ratio & Est. Top Speed (4th)** — Reads your installed final drive ratio and estimates your 4th-gear top speed range (`~min - max km/h`).
- **Engine Temp** — Coolant temperature (`°C`). Turns green between `75 - 105 C`.
- **Oil Pressure** — Oil pressure (`bar`). Turns green between `2.0 - 6.0 bar`.
- **Battery** — Shows live charge and turns green (`OK (Healthy)`) when charged, or amber (`Weak` / `DEAD`) if dead or drained.

### Engine Timing & Fueling
- **Camshaft Gear** — Turns green (`ALIGNED (OK)`) within `±0.6°`; warns `MISALIGNED` otherwise.
- **Distributor Timing** — Turns green between `13.0 - 15.0°` in Inspection mode. In Power/Race mode it also highlights NOS targets (`11.0 - 12.6°`).
- **Carburetor AFR** — Turns green at `14.1 - 15.8:1` (Target `14.7 - 15.0`) in Inspection mode, or `12.9 - 13.4:1` (Target `13.1`) in Power/Race mode.
- **Alternator Belt** — Turns green at `6.5 - 7.5` (`OK (2 ticks loose)`), and warns if too loose or too tight.

### Rocker Shaft Valves (Intake / Exhaust)
- **Intake 1 - 4** — Each valve turns green individually between `7.00 - 8.50`, with `Perfect (Intake): 8.00` aligned right underneath.
- **Exhaust 1 - 4** — Each valve turns green individually between `6.50 - 7.50`, with `Perfect (Exhaust): 7.00` aligned right underneath.

### Inspection Mode vs. Power + Reliability Mode
- **Inspection Pass** (default): Hides suspension readouts and shows what Lindell checks:
  - **Tires:** Standard or Gommer Gobra only (no Rally, Slicks, or Mansion tires).
  - **Safety:** Warning triangle placed inside the car.
  - **Parts:** Stock or Twin Carb and Stock or Dual-Tip Exhaust (no Racing Carb, Steel Headers, Racing Muffler, or N2O).
  - **Body & Lights:** All body panels, bumpers, windshield, mirrors, and headlights installed and intact.
  - **Checks:** Bolts tight, handbrake working, choke pushed in.
- **Power + Reliability:** Adds live `Front/Rear Spring / ARB` (`N/m`) and `Front/Rear Bump / Rebound` readouts plus Race & NOS tuning targets:
  - **Racing (Without NOS):** `14.8 - 15.0°` (`15.0` is the hard ceiling before pinging on a fully upgraded NA engine; drop to `14.5 - 14.8` if you hear high-RPM chirping).
  - **Racing (With NOS ~750 PSI / 3/4 Valve):** `12.5°` (best highway balance without ruining off-NOS driving).
  - **Racing (With NOS ~1000+ PSI / Full Valve):** `11.0 - 11.8°` (needed for full bottle pressure; loses ~15–20 HP when NOS is switched off).
  - **Struts Guide:** Short summary of how soft vs. stiff Bump and higher vs. lower Rebound behave so you can tune to preference.

---

## MSCLoader Settings (`Mod Settings -> Better Cheatbox V2`)

Lets you rebind hotkeys (`Toggle Menu`, `Toggle F9 Monitor`, `Toggle NoClip`), save default preferences (`God Mode`, `NoClip Fly Speed`, `Ground Snap`, `Freeze Needs While Waiting`, `Wait Speed`), and run quick actions directly from settings (`Open Menu`, `Toggle F9 HUD`, `Refill Satsuma`, `Reset Needs + Clear Fines`).

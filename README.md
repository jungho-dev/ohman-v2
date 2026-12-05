# Ohman

## Overview

1. **What it is**
    - ![The Ohman window: modes, live temperatures and fan speeds, a fan curve, the keyboard lighting editor and a benchmark result](docs/hero.png)
    - Don't you love paying $2,500 for a laptop and still having ads pushed down your throat by mandatory software with no alternative? Ohman is the alternative.
    - Modes, fan curves, power, graphics switching, keyboard lighting and a game benchmark in one 1.8 MB executable.
    - Replaces OMEN Gaming Hub and OMEN Light Studio and speaks the same firmware interface, without any ads, services, or accounts.
    - For Windows and [Linux](#linux).
2. **This fork**
    - Fork of [P4R1H/Ohman](https://github.com/P4R1H/Ohman); all upstream credit stays with its original author.
    - Adds OMEN Gaming Hub parity for the OMEN 16 (board 8D3F): Unleash, PL1/PL2/PL4, IccMax, surface and battery limits, load line, core ratios, voltage offset, GPU offsets, game profiles; see [OMEN 16 (8D3F) and the Command Line](#omen-16-8d3f-and-the-command-line).
    - Adds the `ohmanctl` command line (get and set every key) and an English or Korean window.
3. **Links**
    - Download: [Ohman.exe](https://github.com/jungho-dev/ohman-v2/releases/latest/download/Ohman.exe)
    - Website: [ohmanapp.github.io](https://ohmanapp.github.io/)
    - Supported laptops: [docs/laptops.md](docs/laptops.md)
    - How the firmware works: [docs/research.md](docs/research.md)
4. **Documents**
    - Korean version: [README-ko.md](README-ko.md)
    - Source tree: [ARCHITECTURE.md](ARCHITECTURE.md)
    - Contributing: [CONTRIBUTING.md](CONTRIBUTING.md)
    - License: [LICENSE.md](LICENSE.md)

---

## Features

1. **Modes**
    - Eco · Balanced · Performance, one click, the OMEN key, or a hotkey.
    - Each mode remembers its own fans, power gain and GPU choice, and the whole window takes that mode's colour.
2. **Fans**
    - Auto (this model's own curve), Max, Manual per fan, or your own curve: seven points you drag, a floor, a ramp delay, and a separate GPU curve if you unlink it.
    - The live reading rides the curve.
3. **Max fan**
    - Full speed with a way back: it returns to Auto once the chips are below 60° for two minutes, or after 15, 30 or 60 minutes.
4. **Power gain**
    - OGH's "Smart Performance Gain": +0 to +15 W on the CPU+GPU budget NVIDIA Dynamic Boost draws from.
    - OMEN 16 (8D3F): +0 to +30 W in every mode over the 45 W base (`TdpOffset`).
5. **GPU power**
    - Base · Boost · Max, or follow the mode.
6. **Graphics**
    - Hybrid, Optimus, Discrete (the MUX) or iGPU only, whichever the firmware offers, with the restart it needs.
7. **Lighting**
    - The keyboard drawn as it actually lights.
    - Select a key, a row, a zone or the whole board, then pick a hue and a shade; or Breathe, Cycle, Wave, or hand it to Windows Dynamic Lighting.
    - One zone, four zones or per key, whichever your keyboard has.
8. **Display**
    - Refresh rate, and the lowest rate on battery if you want it.
9. **Benchmark**
    - Ctrl+Alt+R in a game: it warms up, then measures average FPS, 1% and 0.1% lows and stutter, with temperatures, power and fans beside them.
    - Every run is kept and makes a card to share; [how it's measured](docs/benchmark.md).
10. **Live**
    - CPU and GPU temperature, CPU package watts, fan speeds, load, clocks, chassis sensor, battery.
    - CPU temperature on the tray icon.
11. **Tray**
    - Modes, fan mode, the backlight, refresh rate and graphics, without opening the window.
12. **OMEN key**
    - Opens the panel, cycles modes, toggles max fan, or runs a command of your choice.
    - OGH's key handler is stopped, reversibly.
    - Shift+F11 cycles modes; Ctrl+Alt+E/B/P/M/O for the rest.
13. **Safety**
    - A thermal guard forces max fan on a hot CPU, a hot chassis or stalled fans; it can be switched off, with a warning.
    - Levels between 1 and 1800 rpm are refused, because no fan holds them; 0 is allowed, and stops them.
14. **Updates**
    - A newer build is fetched in the background and waits; restart into it when it suits you, from Settings or the rail.
    - Nothing is installed behind your back.
15. **Driver**
    - Optional; one click in Settings installs [PawnIO](https://pawnio.eu), the signed driver FanControl and LibreHardwareMonitor use.
    - With it Ohman reads the CPU's own die temperature, power limits and throttle reasons, and on boards whose firmware refuses fan levels it sets them through the embedded controller instead.
    - Without it, Ohman is exactly what it was.
16. **Extras**
    - Starts with Windows without a UAC prompt, Eco on battery, Windows power-mode sync, an on-screen flash when a key changes something.
    - English or Korean window (`Language=auto|en|ko`).
17. **Linux**
    - The same app on Linux; [how to install](#linux).
18. **Files**
    - Settings live in `ohman.state`, everything the app does goes to `ohman.log`, benchmark runs go to `bench\runs`; all of it sits beside the executable.
19. **Removal**
    - **Uninstall** in Settings undoes everything Ohman changed on the laptop, hands the fans and the keyboard back, re-enables OMEN Gaming Hub's tasks, deletes its own settings and log, and quits.
    - Delete the folder afterwards and nothing of it is left.

---

## Install

1. **Release**
    - Download `Ohman.exe` from [Releases](../../releases/latest) and run it.
    - It asks for administrator rights, because the firmware interface needs them.
    - It starts with Windows from then on, which you can turn off in Settings.
    - On Linux, see [Linux](#linux) below.
2. **Build**
    - Uses the compiler that already ships inside Windows: no SDK, no NuGet, no toolchain.
    - `.preview\Ohman.exe` is the same UI on simulated hardware and needs no administrator rights.
3. **Install a local build**
    - Quit the running Ohman, then copy the built `Ohman.exe` (and `tools\ohmanctl.exe` for the command line) over the installed copy; settings in `ohman.state` beside it stay.

```bat
.cmd\build.cmd
```

---

## Linux

1. **Status**
    - HP does not make OMEN Gaming Hub for Linux; Ohman runs there too.
    - Linux support is stable and no longer a beta, as of version 1.4.2.
2. **Install**
    - Everything else is in [docs/linux.md](docs/linux.md).

```bash
curl -fsSL https://github.com/jungho-dev/ohman-v2/releases/latest/download/ohman-install.sh | sudo bash
```

---

## Your Laptop

1. **Support**
    - **Every OMEN and Victus laptop is supported.** Ohman asks the firmware what generation it is and drives it accordingly.
    - Controls your firmware does not offer are hidden rather than broken.
2. **Models**
    - OMEN 15, 16 and 17 · OMEN MAX 16 · OMEN Transcend 14 and 16 · Victus 15 and 16, including the S and R.
3. **Verification**
    - Ohman was built and checked byte for byte against OMEN Gaming Hub on one machine, an HP OMEN Transcend 14 (2024, board 8C58).
    - Owners have since run the checklist on their own boards and confirmed them; every model and its board ids are in [docs/laptops.md](docs/laptops.md).
4. **Get yours verified**
    - Five minutes: run [the checklist](docs/laptops.md#verifying-your-laptop) and `tools\support\support-info.cmd`, then open a **Verify my laptop** issue with the file it writes.
    - Everybody with that board then gets a profile that has been tested on a real machine instead of worked out from the firmware.
5. **Wrong control**
    - Open a **New laptop support** issue with the same file and, if you can get it, OGH's own log from a session where you clicked every mode.
    - Log folder: `%LOCALAPPDATA%\Packages\AD2F1837.OMENCommandCenter_v10z8vjag6ke6\LocalCache\Local\HPOMEN\`
    - That log is what made the Transcend 14 profile exact.

---

## OMEN 16 (8D3F) and the Command Line

1. **Unleash and tuning**
    - This fork adds OMEN Gaming Hub's Unleash mode and tuning page for the OMEN 16 (board 8D3F); bounds are OGH's own slider bounds.
    - Settings: PL1, PL2, PL4, IccMax, surface and battery PL1 limits, load line, P/E core ratios, voltage offset (undervolt only), GPU core and memory clock offsets, refresh rate per power source and processor boost mode per mode.
    - Power gain: +0 to +30 W in every mode.
    - IccMax, core ratios and voltage offset need the PawnIO driver.
    - Max fan (BIOS `0x27`) is refused on this board, because its firmware locks up; the curve ceiling replaces it.
    - On exit Ohman writes back the values it read at startup.
2. **Game profile**
    - While a game from the embedded games list or `GameExtra` runs: its own mode, curve source, PL1 and PL2; the previous ones return when the last game ends.
3. **ohmanctl**
    - Every setting is also reachable from a script through `ohmanctl`: `status`, `get`, `set`, `mode`, `fan`, `apply`, `readback`, `keys`, with `--json` output.
    - Exit codes: 0 ok, 1 rejected, 2 Ohman not running, 3 timeout.
    - The verbs, every key with its bounds, the 8D3F facts and the recommended gaming settings are in [docs/omen16-ogh-parity.md](docs/omen16-ogh-parity.md).

```bat
ohmanctl status
ohmanctl set CurveSource=max CurveHysteresisC=4
ohmanctl keys --json
```

---

## How It Works

1. **BIOS mailbox**
    - HP exposes a BIOS mailbox as the WMI class `hpqBIntM`.
    - Ohman uses the commands OGH uses: performance mode (`0x1A`), max fan (`0x27`), fan levels (`0x2E`), CPU+GPU power budget (`0x29`), GPU power (`0x22`), graphics mode (`0x52`), keyboard lighting (`0x20009`), plus read-only queries.
    - The OMEN key arrives as a WMI event (`hpqBEvnt`).
    - Every byte and every measured firmware behaviour is written down in [docs/research.md](docs/research.md), including the things that are *not* safe to do and why.
2. **Fan hold**
    - The firmware forgets a user-defined fan state after about 120 seconds, so Ohman keeps renewing it; that is why it has to stay running to hold a curve.
    - It never writes a level between 1 and 1800 rpm, because no fan holds one; 0 it will write, because that is off and HP's own tables ask for it.
3. **Thermal guard**
    - Runs on its own ten-second timer and forces maximum fan whatever mode you picked.
4. **Embedded controller**
    - With the optional driver, the EC's own registers are reachable: the same map OmenMon and omen-fan use.
    - Nothing is written to a controller until it has recognised its own registers on your machine: its control register holding a fan-control state, its temperature agreeing with the CPU's own sensor, its tachometers agreeing with the firmware.
    - The 2025 OMEN MAX is never touched at all, because there the registers are somewhere else and writing these corrupts EC state.
    - [docs/research.md](docs/research.md) §12 has the registers and the reasons.

---

## Adding a Laptop in Code

1. **Profile entry**
    - A verified laptop is one entry in [`src/hardware/Platform.cs`](src/hardware/Platform.cs).
    - Everything else either has a default or is read from the firmware at run time.
    - Override only what the evidence says is different, and put the evidence in `Notes`.
    - A support issue becomes exactly that entry and a pull request; see [CONTRIBUTING.md](CONTRIBUTING.md).

```csharp
new PlatformProfile {
    Name = "HP OMEN 16 (2023, 16-wf0xxx)",
    Boards = new[] { "8BAA" },
    Notes  = "Verified 2026-09-10 against OGH 1101.x logs."
}
```

---

## Tools

1. **Read-only checks**
    - `tools\support\support-info.cmd`: data for a support request.
    - `tools\support\verify.cmd`: read-only check of the documented firmware queries, plus a key-event capture.
    - `tools\test\lighttest.cmd`: every lighting device on the machine and which ones are switched on.
    - `tools\test\drivertest.cmd`: why the driver is or is not working, and what it reads next to what Ohman had without it.
2. **Active tests**
    - `tools\test\powertest.ps1`: A/B the power-gain slider on GPU watts and clocks.
    - `tools\test\fantest.cmd`: holds the fans at zero for 60 s, then aborts on its own; run it on a cool, idle machine.
    - `tools\test\fanwatch.cmd`: writes a fan level every 5 s for 15 minutes and records what the firmware answered; for fans that stop responding during a game.
    - `tools\test\modetest.cmd`: sends every known mode byte and watches the fans, for laptops where the modes do nothing.
3. **Command-line programs**
    - `tools\omenprobe.exe`: CLI for raw BIOS calls.
    - `tools\ohmanctl.exe`: command line for the running Ohman: status, get, set, mode, fan, apply, readback, keys; see [docs/omen16-ogh-parity.md](docs/omen16-ogh-parity.md).

---

## Layout

1. **Source tree**
    - Every folder and file role: [ARCHITECTURE.md](ARCHITECTURE.md).
2. **Release**
    - Pushing a `v*` tag builds on a Windows runner and attaches the binaries to a release.

---

## Later

1. **Planned**
    - **Inbuilt stress test**
    - **FPS overlay**
2. **Feedback**
    - Ideas and issues are welcome.

---

## Risk

1. **Firmware commands**
    - While this has been tested extensively, it is still sending commands to your laptop's firmware.
    - Use at your own risk.

---

## Declaration

1. **AI assistance**
    - Fable 5.1 was used for in-depth research on laptop models and their manuals so I can add extensive device support to Ohman.
    - It also assisted in code-writing.
    - The code has been independently verified and security reviewed; feel free to review it on your own terms and suggest improvements if any.

---

## License

1. **Terms**
    - GPL-3.0-or-later for the code: [LICENSE.md](LICENSE.md).
    - OFL 1.1 for the Font: [assets/fonts/OFL.txt](assets/fonts/OFL.txt).
    - LGPL-2.1 for the PawnIO modules embedded in the exe (`third_party\PawnIO.Modules`, unmodified signed binaries from their author).
2. **Trademark**
    - OMEN is a trademark of HP Inc. This project is not affiliated with HP.

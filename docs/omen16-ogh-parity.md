# OMEN 16 (8D3F): OGH parity, command line and tuning

- This page covers the fork additions on branch `omen16-ogh-parity`: the command line, the OGH tuning keys and the recommended gaming settings.
- Every key, bound and default below comes from `src/core/Engine.cs` (`ApplyKey`, `CheckKey`, `CheckExtra`, `KeyInfo`), `src/hardware/Platform.cs` (`OghLimits`) and the live `ohmanctl keys` output of a running 8D3F.
- `ohmanctl keys` on your machine is the authority: bounds follow the board and the driver.

---

## Command line

### Entry points

1. **Clients**
    - `tools\ohmanctl.exe`: built by `.cmd\build.cmd` from `tools\ohmanctl\ohmanctl.cs`.
    - `Ohman.exe --cmd <request>`: the same request, sent by the app executable.
    - Both talk to the running Ohman over the named pipe `Ohman_Cmd` (`Ohman_Demo_Cmd` with `--demo`, the simulated instance). Nothing starts Ohman; a stopped Ohman answers exit code 2.
2. **Who may connect**
    - The pipe grants full control to the user that runs Ohman, read/write to Administrators and SYSTEM, and denies network logons.
    - Ohman runs elevated under the logged-on user, so that user and an administrator prompt both work; a remote client never does.
3. **Limits**
    - One request line per connection, at most 4096 bytes, sent within 5 s.
    - The client waits 2 s to connect and 5 s for the reply.
    - Verbs and keys are case-insensitive. Values are split at spaces, so a value never holds a space (`FanLevels=30,30`, never `30 30`).

### Verbs

| Verb | Meaning |
|---|---|
| `status` | every key as `Key=Value` lines |
| `get K` | one `Key=Value` line; an unknown key is rejected |
| `set K=V...` | one or more keys, applied in order |
| `mode eco\|balanced\|performance\|unleash` | same as `set Mode=...` |
| `fan auto` \| `fan max` | same as `set Fan=auto` or `Fan=max` |
| `fan manual [L1 L2]` | `Fan=manual`, or `FanLevels=L1,L2` with two levels |
| `fan pct N` | `SystemFanPct=N` |
| `fan curve [T:L,...]` | `Fan=curve`, or `FanCurve=...` with points |
| `apply` | re-sends the current settings to the hardware |
| `readback` | what the hardware holds now, where it can be read |
| `keys` | every key with type, bounds, default, current value |
| `help` | verbs, then the key list |

- `ohmanctl --help`, `-h`, `/?` print the usage locally (no running Ohman needed, exit 0); `ohmanctl --version` prints `ohmanctl <version>`.
- `ohmanctl` with no arguments prints the usage to stderr and exits 1.

### Output and exit codes

1. **`--json`**
    - After `status`, `get`, `keys` or `readback` it prints one JSON value. Whole numbers and `true`/`false` stay unquoted.
    - `keys --json` is an array of `{ key, type, bounds, default, current, offered }`; `offered` is `false` when this board or driver does not offer the key.
2. **Exit codes**
    - `0` ok; `1` rejected; `2` Ohman not running; `3` no reply within 5 s.
    - `ohmanctl` writes the text of a non-zero exit to stderr and prints nothing else; `Ohman.exe --cmd` prints the reply to stdout whatever the code.
3. **`set` with several keys**
    - Each `K=V` prints `K=V: ok` or `K=V: rejected: why`; the exit code is 1 if any one was rejected.
    - Keys before the rejected one stay applied: there is no rollback.
4. **Rejection text**
    - A bound failure reads `250 W is outside 35..90 W`; an unknown key reads `unknown key 'X'`; an unsupported board or missing driver names the cause.

### Examples

```bash
ohmanctl status
ohmanctl status --json
ohmanctl get CpuPl1
ohmanctl set CurveSource=max CurveHysteresisC=4
ohmanctl set CpuPl1=75 CpuPl2=110
ohmanctl mode performance
ohmanctl fan curve 30:21,50:21,70:36,90:52
ohmanctl fan manual 30 30
ohmanctl readback --json
ohmanctl keys --json
Ohman.exe --cmd status
```

```bash
ohmanctl set CpuPl1=250 ; echo $?
```

```markdown
CpuPl1=250: rejected: 250 W is outside 35..90 W
1
```

- A script branches on the exit code: `ohmanctl get Mode || echo "Ohman is not running"` (exit 2 prints `not running: no Ohman instance answers on its command pipe` to stderr).

---

## Keys

### Settable keys

1. **Columns**
    - Range and default are what `ohmanctl keys` prints on an 8D3F with the driver loaded.
    - `0 = off` means `0` switches the feature off; `leave` means Ohman does not touch the setting and puts back what it found.
    - Route names the hardware path: BIOS WMI command (`0x..` on `hpqBIntM`), MSR through PawnIO, NVAPI, `powercfg`, or Ohman only.
    - Keys marked **driver** need PawnIO loaded; without it they are rejected and shown `offered: false`.
    - Keys marked **8D3F** are offered only on boards with OGH tuning (`P.OghTuning`); other boards reject them with `<key> is not offered on this board`.

| Key | Type | Range | Default | Effect and route |
|---|---|---|---|---|
| `Mode` | word | `eco\|balanced\|performance\|unleash` | `balanced` | Mode byte by BIOS `0x1A`; `unleash` is Performance with the Unleash flag (byte `0x04`) |
| `PerfUnleash` | bool | `true\|false` | `False` | Unleash flag for Performance; on lifts Performance's power gain to +30 W. **8D3F** |
| `TdpOffset` | int W | `0..30` | per mode | Power gain over the 45 W base: BIOS `0x29` concurrent CPU+GPU budget. The live budget reads `TdpBudget` |
| `Fan` | word | `auto\|manual\|curve\|max` | `auto` | Fan mode. `max` is refused on 8D3F, see below |
| `FanLevels` | `L1,L2` | `0..57` each | per mode | Manual levels, BIOS `0x2E`; level = rpm / 100 |
| `SystemFanPct` | int % | `-1` (unset) or `0..100` | `-1` | OGH's percent: level = round(29 + N x 28 / 100) on both fans, manual mode |
| `FanCurve` | `T:L,...` | T `0..110` rising, L `0..57` | board curve | Software curve, sampled at the curve points; selects `Fan=curve` |
| `CurveSource` | word | `cpu\|gpu\|max` | `max` | Which chip drives the curve. Ohman only |
| `CurveHysteresisC` | int C | `0..8` | `0` | A step down waits until the hotter chip is this far below where the fans last stepped up. Ohman only |
| `CpuPl1` | int W | `35..90` | `90` | Unleash PL1, BIOS `0x29` {PL2, PL1, PL4, FF}. **8D3F** |
| `CpuPl2` | int W | `35..130` | `130` | Unleash PL2, never under PL1. **8D3F** |
| `CpuPl4` | int W | `169..180` | `180` | Unleash PL4. **8D3F** |
| `CpuIccMax` | int A | `0` (off) or `160..200` | `0` | IccMax through the OC mailbox, MSR `0x150`, while Unleash is on. **8D3F, driver** |
| `SurfaceTempC` | int C | `0` (off) or `45..55` | `0` | Surface limit: lowers PL1 when the chassis IR sensor (BIOS `0x23`, sensor 0) reaches it. **8D3F** |
| `BatteryMinPct` | int % | `0` (off) or `10..40` | `0` | Lowers PL1 below this charge on battery. **8D3F** |
| `LoadLine` | int | `0` (off) or `1..3` | `-1` (leave) | CPU load line, BIOS `0x37`, read back with `0x36`. **8D3F** |
| `CpuRatioP` | 8 ratios | `0..startup value` each; empty = leave | empty | P-core turbo ratio limits, MSR `0x1AD`. Never above what was read at startup. **8D3F, driver** |
| `CpuRatioE` | 8 ratios | `0..startup value` each; empty = leave | empty | E-core turbo ratio limits, MSR `0x650`. **8D3F, driver** |
| `CpuVoltOffsetMv` | int mV | `-995..0` (undervolt only) | `0` | Core voltage offset through the OC mailbox, MSR `0x150`. **8D3F, driver** |
| `GpuCoreOffsetMhz` | int MHz | `0..200` | `0` | NVIDIA core clock offset, NVAPI Pstates20. **8D3F** |
| `GpuMemOffsetMhz` | int MHz | `0..400` | `0` | NVIDIA memory clock offset, NVAPI Pstates20. **8D3F** |
| `GameMode` | word | `off\|eco\|balanced\|performance\|unleash` | `off` | Mode while a game runs. Ohman only (the mode itself is `0x1A`) |
| `GameCurve` | word | `leave\|cpu\|gpu\|max` | `leave` | Curve source while a game runs |
| `GamePl1` | int W | `0` (leave) or `35..90` | `0` | PL1 while a game runs, `0x29`. **8D3F** |
| `GamePl2` | int W | `0` (leave) or `35..130` | `0` | PL2 while a game runs, `0x29`. **8D3F** |
| `GameExtra` | exe list | names split by `;` or `,`, at most 400 characters | empty | Extra game executables (with or without `.exe`); no `\ / : * ? " < > \| =`, no spaces |
| `BatteryHz` | int Hz | `0` (leave) or `40..500` | `0` | Display refresh rate on battery |
| `AcHz` | int Hz | `0` (leave) or `40..500` | `0` | Display refresh rate on AC |
| `BoostBalanced`, `BoostEco`, `BoostPerf` | word | `leave\|disabled\|enabled\|efficient\|aggressive` | `leave` | Processor boost mode (`PERFBOOSTMODE`) of the active power scheme, AC and DC, while that mode is active; `powercfg.exe` |
| `CpuTccOffset` | int C | `-1` (leave) or `0..20` below TjMax | `-1` | MSR `0x1A2`. Unsupported on this board, see below. **driver** |
| `Language` | word | `auto\|en\|ko` | `auto` | Window language: `auto` follows the Windows UI language, `ko` is Korean. Applies on the next start. Ohman only |

### Read-only keys

1. **State keys** (`status`, `get`, `keys`; `set` rejects them as unknown)
    - `Board`: DMI board id (`8D3F`).
    - `TdpBudget`: concurrent CPU+GPU budget in W now (base 45 plus the power gain).
    - `MaxOffset`: the largest `TdpOffset` now (30 in every mode).
    - `ClipPl1`: PL1 in W while the surface or battery rule clips it, `0` when neither does.
    - `Game`: the running game's exe name, or `none`.
    - `WinGameMode`: Windows Game Mode, `on`, `off`, `on (default)` (never set, Windows has it on) or `unknown`.
    - `VoltageSupported`: `True` or `False`, `unknown` without the driver.

### Behaviour of the settable keys

1. **Power limits**
    - `CpuPl1`, `CpuPl2`, `CpuPl4`, `CpuIccMax` are written only while Unleash is on (Performance with `PerfUnleash`, or `Mode=unleash`) or a game profile with `GamePl1` or `GamePl2` runs.
    - Outside those times PL1, PL2, PL4 are the firmware default of the current mode: Ohman writes the mode byte and sends no `0x29` restore, because a mode write resets the firmware's copy of the limits. IccMax goes back to the value read at startup.
    - Every mode write (mode change, heartbeat, display off or on, power source, fan change) clears what was sent; the limits follow right after it, while Unleash or a game profile holds.
    - The limits are re-sent with the heartbeat, as OGH does.
2. **Game profile**
    - Active when any of `GameMode`, `GameCurve`, `GamePl1`, `GamePl2` is set.
    - Ohman scans the processes every 5 s. A game is an exe in `third_party\CapFrameX\games.txt` (embedded as `Ohman.games.txt`) that the deny list lets through, or a name in `GameExtra`.
    - While a game runs: the mode switches to `GameMode`, the curve source to `GameCurve`, PL1 and PL2 to the game values. When the last game ends the previous mode and limits return.
    - A game that starts on battery leaves the forced Eco mode alone.
3. **Boost mode**
    - A per-mode value is written when that mode becomes active and by `set`; `leave` puts back the value found at the first write; exit puts it back.
4. **Failures**
    - A tuning part that fails three times in a row stops until a setting changes; any accepted write resets the count.
    - A failed write logs at once; a repeat of the same accepted limits logs nothing.
    - The load line is never written while the level found at startup is unknown.
    - A voltage write that does not read back marks the CPU: `CpuVoltOffsetMv` resets to 0 and is refused from then on (`VoltageSupported` reads `False`).

---

## OMEN 16, board 8D3F

### What the fork adds

1. **OGH parity**
    - Unleash mode (mode byte `0x04`) and its PL1, PL2, PL4, IccMax limits.
    - Surface and battery PL1 clip (`PowerClip`, one step per second; surface rule every 30th step).
    - Load line, P/E core ratio limits, voltage offset, GPU core and memory offsets.
    - Game profile, display refresh rate per power source, processor boost mode per mode, fan curve hysteresis and source.
    - The command pipe and `ohmanctl`.
2. **Same behaviour as OGH**
    - Bounds are OGH's own slider bounds (`OghLimits`).
    - Fan level 29 (2900 rpm) is the floor of `SystemFanPct`.

### Facts

1. **Max fan is refused**
    - BIOS `0x27` locks up the embedded controller on this board and is never sent.
    - `set Fan=max` and `fan max` answer `rejected: max fan is refused on this board (its firmware locks up on 0x27); use manual`.
    - The thermal guard's "max" is the curve ceiling (level 57) written as a fan level.
    - `ohmanctl keys` lists the `Fan` bounds as `auto|manual|curve` here.
2. **TCC offset is unsupported**
    - The firmware locks `0x1A2` (bit 31 set), so a write is ignored.
    - `CpuTccOffset` reads `unsupported`, and a `set` answers `rejected: unsupported: TCC offset locked by the firmware (0x1A2 bit 31)`.
3. **Voltage offset is undervolt only**
    - `CpuVoltOffsetMv` accepts `-995..0` mV; positive values are out of range.
4. **Power limits live outside MSR `0x610`**
    - BIOS `0x29` sets the firmware's own copy of PL1, PL2, PL4; `0x610` keeps reading its old value (live test: PL1 55 held the package at 55 W while `0x610` read 90).
    - A mode write resets that copy to the mode's default: Performance `0x31` 90 W, Unleash `0x04` 90 W, Balanced `0x30` 55 W; in `0x30` PL1 can go below 55 W, never above.
    - `readback` shows both: `CpuLimits` is the value in force, either `firmware default for mode 0xNN (no 0x29 since the last mode write)` or the limits `sent by 0x29 after the last mode write`; `CpuLimits0x610` is the MSR copy, "not the limit in force".
    - To check a limit, watch package power under load (the Live CPU watts), not `0x610`.
5. **Exit restores what it read**
    - On exit Ohman writes back the values read at startup, before it applied anything: IccMax, ratios, voltage, TCC, boost mode, load line, GPU offsets to 0 when Ohman set them; each register is written only when it differs from that value and is read back.
    - PL1, PL2, PL4 get no `0x29` on exit: the exit mode write leaves the mode's firmware default.
    - The startup values live in `ohman.baseline` beside `ohman.state`, with `Clean=0` while Ohman runs; `Clean=1` only when every restore step succeeded, else the log names the failed parts (`exit restore incomplete (...)`). The baseline is saved even when the restore throws, before the fan hand-off.
    - The baseline also holds `Board`, `Boot` (boot time, UTC) and the voltage planes `VoltCore`, `VoltCache`.
    - After a crash (`Clean=0`) the next start keeps that baseline instead of reading the registers again, which still hold Ohman's writes; a baseline from another board or with a value outside its register's bounds is read again instead.
6. **Driver requirement**
    - `CpuIccMax`, `CpuVoltOffsetMv`, `CpuRatioP`, `CpuRatioE`, `CpuTccOffset` need the PawnIO driver and its `IntelMSR` module.
    - The embedded `IntelMSR.bin` is release 0.2.12; it allow-lists the writes to MSR `0x610`, `0x601`, `0x150`, `0x1AD`, `0x650` and `0x1A2` (`third_party\PawnIO.Modules\README.md`).
    - Settings, Driver downloads the signed PawnIO installer and installs it; installer 2.2.0 upgrades PawnIO 2.1.0 in place, and Ohman removes any older PawnIO first. Ohman does not check for a minimum 2.2.
    - Without the driver `readback` shows `Cpu=no driver (...)` and those keys are rejected `needs the driver, which is not loaded`.

---

## Recommended settings

- These are recommendations for gaming with thermal headroom on an 8D3F, not firmware limits. The reasons below are inference from how the keys act; test on your machine.

### Settings

1. **Fans**
    - `CurveSource=max`: the curve follows the hotter of CPU and GPU, so a GPU-bound game cools the CPU too.
    - `CurveHysteresisC=4`: the fans step down only 4 C below where they stepped up, so they do not hunt around a threshold.
    - No manual 100% fan (`SystemFanPct=100` holds level 57 constantly): use the curve; max fan is refused anyway.
2. **Processor boost**
    - `BoostPerf`, `BoostBalanced`, `BoostEco`: leave at `leave` or use `enabled`; avoid `aggressive`, which pushes the CPU to boost harder and hotter than the curve is tuned for.
3. **Windows Game Mode**
    - Keep it on (`WinGameMode` reads `on` or `on (default)`); Ohman only reads it.
4. **Game profile**
    - Set `GameMode=unleash` (or `performance`) and `GameCurve=max`, so the laptop leaves its everyday mode only while a game runs.
    - Add executables that `games.txt` lacks to `GameExtra`.
5. **Sustained power**
    - Default PL1 is 90 W. Try 70 to 75 W as a candidate: `GamePl1=75`, and compare frame rate, temperatures and fan noise against 90 W (A/B).
    - Check with package power under load, not `CpuLimits0x610`.

### Apply

```bash
ohmanctl set CurveSource=max CurveHysteresisC=4
ohmanctl set GameMode=unleash GameCurve=max GamePl1=75
ohmanctl set BoostPerf=enabled
ohmanctl get WinGameMode
```

```bash
ohmanctl set GamePl1=0 GamePl2=0 GameCurve=leave GameMode=off
```

- The second block clears the game profile.

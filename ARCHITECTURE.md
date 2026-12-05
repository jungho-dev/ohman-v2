# Architecture

## Source Tree

```markdown
ohman-v2/
├── src/ : shared C# source; Windows builds it with .cmd/build.cmd, Linux with linux/Core.props
│   ├── Program.cs : Windows entry point, command-line switches
│   ├── core/
│   │   ├── App.cs : app name on every platform
│   │   ├── Meta.cs : version number and publisher strings every binary carries
│   │   ├── Engine.cs : settings, apply logic, keep-alive heartbeat, thermal guard, OMEN key watcher, OGH takeover
│   │   ├── Choice.cs : order of the multiple-choice controls, shared by every front end
│   │   ├── Hotkeys.cs : global hotkeys as data: actions and default bindings
│   │   ├── Scenario.cs : scripted run on simulated hardware, recorded engine calls for parity tests
│   │   └── Update.cs : update check against the project's newest GitHub release
│   ├── hardware/
│   │   ├── Platform.cs : platform profiles, the only model-specific file
│   │   ├── Hardware.cs : WMI/BIOS mailbox layer plus simulated hardware
│   │   ├── Ec.cs : embedded controller through the driver: handshake, per-generation register map, fan hold
│   │   ├── Cpu.cs : CPU registers through the driver: die temperature, power limits, throttle reasons
│   │   ├── Sensors.cs : sensors without the BIOS: ACPI thermal zone, CPU load, nvidia-smi
│   │   └── PowerClip.cs : OGH Unleash PL1 clip from the 8D3F surface and battery limits
│   ├── lighting/
│   │   ├── Lighting.cs : keyboard lighting (0x20009) and the Windows Dynamic Lighting hand-over
│   │   ├── Hid.cs : HID LampArray interface over the per-OS raw HID
│   │   ├── McuKeyboard.cs : per-key lighting on HP's Primax keyboards
│   │   └── Keyboard.cs : keyboard layouts shared by every platform
│   ├── bench/
│   │   └── Bench.cs : benchmark run shared by every system: warm-up, FPS, lows, stutter
│   ├── ui/ : WPF window, Windows only
│   │   ├── Ui.xaml : window layout, embedded as a resource
│   │   ├── Ui.cs : main window: rail, pages, tray, hotkeys, on-screen flash
│   │   ├── BenchUi.cs : Benchmark page, in-game pill, share card
│   │   ├── Controls.cs : small controls the pages are built from
│   │   ├── Curve.cs : fan-curve graph
│   │   ├── KeyboardView.cs : keyboard drawing on Home and Keyboard pages
│   │   ├── Theme.cs : palette, embedded fonts, animation curves
│   │   └── Lang.cs : GUI language, English source text with Korean lookup
│   ├── win/ : Windows-only halves of per-OS classes
│   │   ├── AppPaths.cs : files beside the exe
│   │   ├── Bench.cs : frames through PresentMon
│   │   ├── BiosEvents.cs : firmware events: OMEN key, backlight key, AC changes
│   │   ├── CommandPipe.cs : command pipe behind ohmanctl and Ohman.exe --cmd
│   │   ├── Display.cs : panel refresh rate, display off
│   │   ├── Dmi.cs : SMBIOS identity through WMI
│   │   ├── Driver.cs : PawnIO driver: find, install, open, load a signed module, call it
│   │   ├── EcLock.cs : lock shared by every EC tool
│   │   ├── Games.cs : game detection for the game profile
│   │   ├── GpuOc.cs : NVIDIA clock offsets through NVAPI
│   │   ├── Hid.cs : raw HID through hid.dll and setupapi.dll
│   │   ├── Host.cs : OS capabilities the shared engine asks for
│   │   ├── KeyNames.cs : hotkey key names, WPF key events
│   │   ├── Mailbox.cs : mailbox calls through root\wmi:hpqBIntM
│   │   ├── Power.cs : battery or AC
│   │   ├── PowerCfg.cs : processor boost mode through powercfg, Windows Game Mode
│   │   ├── Sensors.cs : ACPI thermal zone, CPU load
│   │   ├── Support.cs : support report
│   │   ├── Update.cs : download and swap of the release binary
│   │   └── WinLighting.cs : Windows Dynamic Lighting control
│   └── linux/ : Linux-only halves of the same classes, plus Autostart, Helper, HpWmi, KernelModule, MangoHud, Msr, Native
├── tools/
│   ├── ohmanctl/ohmanctl.cs : command-line client for the running Ohman
│   ├── omenprobe/omenprobe.cs : CLI for raw hpqBIntM BIOS calls
│   ├── check/ : check-*.ps1 one-shot diagnostics for a reported board
│   ├── test/ : driver, fan, fanwatch, lighting, mode and power tests, .cmd launchers beside their .ps1
│   └── support/ : support-info.cmd/.ps1 report, verify.cmd read-only BIOS queries
├── linux/
│   ├── Core.props : shared compile list of src/ for every Linux project
│   ├── Directory.Build.props : build output under linux/.build
│   ├── app/ : Avalonia port of the WPF window
│   ├── helper/ : ohman-helper, the root end of Ohman on Linux
│   ├── probe/ : ohman-probe, terminal view of the engine and benchmark
│   ├── driver/ : ohman-wmi passthrough kernel module, DKMS config
│   ├── packaging/ : udev, systemd, sysusers, desktop entry, AUR, publish and get scripts
│   ├── test/ : parity and Windows-baseline scripts, fake MangoHud
│   ├── tools/ : helper check script
│   ├── app-ui-test/ : interaction test of the real window
│   ├── app-controls-test/ : harness for the ported controls
│   ├── app-bench-test/ : harness for the ported benchmark page
│   ├── install.sh : installer
│   └── uninstall.sh : uninstaller
├── assets/
│   ├── manifest/ : app.manifest (administrator) and app.demo.manifest (preview build)
│   ├── fonts/ : IBM Plex, embedded in the exe, OFL.txt license
│   ├── brand/ : logo mark sources
│   └── icon/ : app.ico generated by the build, ignored
├── docs/ : GitHub Pages site (index.html, llms.txt, images) and reference documents
│   ├── research.md : firmware commands, measured behaviour, EC registers
│   ├── laptops.md : supported models, board ids, verification checklist
│   ├── linux.md : Linux install and use
│   ├── benchmark.md : how the benchmark measures
│   └── omen16-ogh-parity.md : OMEN 16 (8D3F) Unleash, tuning and ohmanctl reference
├── third_party/
│   ├── PawnIO.Modules/ : signed PawnIO modules embedded in the exe (LGPL-2.1)
│   └── CapFrameX/ : games.txt, exe name to game name, embedded in the exe (MIT)
├── .cmd/
│   └── build.cmd : Windows build with the .NET Framework csc: Ohman.exe, .preview\Ohman.exe, tools\omenprobe.exe, tools\ohmanctl.exe
├── .github/ : issue templates, pull request template, release and Linux workflows
├── README.md : English overview
├── README-ko.md : Korean overview
├── ARCHITECTURE.md : this source tree
├── ARCHITECTURE-ko.md : Korean source tree
├── CONTRIBUTING.md : laptop profiles, shared code rules, parity checks
└── LICENSE.md : GPL-3.0 text
```

---

## Build Outputs

1. **Windows**
    - `.cmd\build.cmd` writes `Ohman.exe`, `.preview\Ohman.exe`, `tools\omenprobe.exe`, `tools\ohmanctl.exe`, and `assets\icon\app.ico`; all are ignored by git.
2. **Runtime files**
    - `ohman.state`, `ohman.log` and `bench\runs` sit beside the executable; all are ignored by git.

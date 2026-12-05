@echo off
rem .cmd/build.cmd
rem Builds Ohman with the C# compiler that ships inside Windows (.NET Framework 4.8) - no SDK needed.
rem   .cmd\build.cmd            -> Ohman.exe (real; asks for administrator rights), .preview\Ohman.exe, tools\omenprobe.exe
rem   .cmd\build.cmd preview    -> only .preview\Ohman.exe (same UI, simulated hardware, no elevation)
rem The exe icon (assets\icon\app.ico) is drawn by the app itself so the mark has a single source of truth.
setlocal
cd /d "%~dp0.."
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
set WPF=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\WPF
set REFS=/r:System.Management.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xaml.dll /r:"%WPF%\PresentationCore.dll" /r:"%WPF%\PresentationFramework.dll" /r:"%WPF%\WindowsBase.dll"
set SRC=src\core\Meta.cs src\core\App.cs src\core\Choice.cs src\win\Support.cs src\hardware\Platform.cs src\hardware\Hardware.cs src\win\Mailbox.cs src\win\Dmi.cs src\win\BiosEvents.cs src\win\KeyNames.cs src\win\Sensors.cs src\win\EcLock.cs src\win\Power.cs src\win\Host.cs src\win\Display.cs src\win\AppPaths.cs src\win\Driver.cs src\win\Hid.cs src\win\WinLighting.cs src\win\Update.cs src\hardware\Ec.cs src\hardware\Cpu.cs src\lighting\Hid.cs src\lighting\McuKeyboard.cs src\lighting\Lighting.cs src\lighting\Keyboard.cs src\ui\KeyboardView.cs src\core\Update.cs src\ui\Theme.cs src\ui\Controls.cs src\ui\Curve.cs src\hardware\Sensors.cs src\core\Hotkeys.cs src\win\GpuOc.cs src\win\Games.cs src\win\PowerCfg.cs src\hardware\PowerClip.cs src\core\Engine.cs src\core\Scenario.cs src\bench\Bench.cs src\win\Bench.cs src\ui\BenchUi.cs src\ui\Lang.cs src\ui\Ui.cs src\win\CommandPipe.cs src\Program.cs
set RES=/resource:src\ui\Ui.xaml,Ohman.Ui.xaml /resource:assets\fonts\IBMPlexSans-Regular.ttf,Ohman.fonts.IBMPlexSans-Regular.ttf /resource:assets\fonts\IBMPlexSans-Medium.ttf,Ohman.fonts.IBMPlexSans-Medium.ttf /resource:assets\fonts\IBMPlexSans-SemiBold.ttf,Ohman.fonts.IBMPlexSans-SemiBold.ttf /resource:assets\fonts\IBMPlexMono-Regular.ttf,Ohman.fonts.IBMPlexMono-Regular.ttf /resource:assets\fonts\IBMPlexMono-Medium.ttf,Ohman.fonts.IBMPlexMono-Medium.ttf /resource:assets\fonts\OFL.txt,Ohman.fonts.OFL.txt
rem Signed PawnIO modules (third_party\PawnIO.Modules, LGPL-2.1): the driver loads only these, so they travel inside the exe.
rem Game names for the benchmark (third_party\CapFrameX, MIT): exe name to the name people know the game by.
set RES=%RES% /resource:third_party\CapFrameX\games.txt,Ohman.games.txt
set RES=%RES% /resource:third_party\PawnIO.Modules\LpcACPIEC.bin,Ohman.pawnio.LpcACPIEC.bin /resource:third_party\PawnIO.Modules\IntelMSR.bin,Ohman.pawnio.IntelMSR.bin /resource:third_party\PawnIO.Modules\AMDFamily17.bin,Ohman.pawnio.AMDFamily17.bin /resource:third_party\PawnIO.Modules\COPYING,Ohman.pawnio.COPYING
set ICO_FILE=assets\icon\app.ico
if not exist .preview mkdir .preview
if not exist assets\icon mkdir assets\icon

rem 1. preview build without an icon, used to generate the icon
"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /warn:1 /out:.preview\Ohman.exe /win32manifest:assets\manifest\app.demo.manifest %RES% %REFS% %SRC%
if errorlevel 1 exit /b 1
.preview\Ohman.exe --make-ico %ICO_FILE%
if exist %ICO_FILE% (set ICO=/win32icon:%ICO_FILE%) else (set ICO=)

rem 2. preview build with the icon
"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /warn:1 /out:.preview\Ohman.exe /win32manifest:assets\manifest\app.demo.manifest %ICO% %RES% %REFS% %SRC%
if errorlevel 1 exit /b 1
if /i "%~1"=="preview" (echo Built .preview\Ohman.exe & exit /b 0)

rem 3. the real thing + the probe tool
"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /warn:1 /out:Ohman.exe /win32manifest:assets\manifest\app.manifest %ICO% %RES% %REFS% %SRC%
if errorlevel 1 exit /b 1
"%CSC%" /nologo /target:exe /platform:x64 /optimize+ /warn:1 /out:tools\omenprobe.exe /r:System.Management.dll tools\omenprobe\omenprobe.cs src\core\Meta.cs
if errorlevel 1 exit /b 1
"%CSC%" /nologo /target:exe /platform:x64 /optimize+ /warn:1 /out:tools\ohmanctl.exe /r:System.Core.dll tools\ohmanctl\ohmanctl.cs src\core\Meta.cs
if errorlevel 1 exit /b 1
echo Built Ohman.exe, .preview\Ohman.exe, tools\omenprobe.exe and tools\ohmanctl.exe

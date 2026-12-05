// SPDX-License-Identifier: GPL-3.0-or-later
// Ohman: the GUI language. English is the source text; Korean is looked up as each TextBlock gets its text.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Threading;

namespace Ohman {

    /// <summary>[GUI 언어]</summary>
    /// <remarks>
    /// - Init once before the window is built; in English T returns its input and no hook is installed.
    /// - Korean hooks every TextBlock, so code that sets English text needs no change; MessageBox, tray and balloon text call T at the site.
    /// </remarks>
    static class L {
        const int CacheMax = 4000;
        static readonly string[] Words = {
            "APP", "앱",
            "AUTOMATION", "자동화",
            "CPU TUNING", "CPU 튜닝",
            "DISPLAY", "디스플레이",
            "DRIVER", "드라이버",
            "FANS", "팬",
            "GPU OVERCLOCK", "GPU 오버클럭",
            "OMEN KEY", "OMEN 키",
            "POWER LIMITS", "전력 제한",
            "POWER", "전력",
            "Home", "홈",
            "Fans", "팬",
            "Fan", "팬",
            "Keyboard", "키보드",
            "Settings", "설정",
            "Benchmark", "벤치마크",
            "benchmark", "벤치마크",
            "Screen", "화면",
            "Exit", "종료",
            "Eco", "에코",
            "Balanced", "균형",
            "Performance", "성능",
            "Hybrid", "하이브리드",
            "Discrete", "외장 GPU 전용",
            "iGPU only", "iGPU 전용",
            "Auto", "자동",
            "auto", "자동",
            "Max", "최대",
            "max", "최대",
            "Manual", "수동",
            "Curve", "곡선",
            "Cycle", "순환",
            "Panel", "패널",
            "Max fan", "최대 팬",
            "max fan", "최대 팬",
            "Run", "실행",
            "Off", "끔",
            "off", "끔",
            "On", "켬",
            "on", "켬",
            "Static", "고정",
            "static", "고정",
            "Breathe", "숨쉬기",
            "breathe", "숨쉬기",
            "cycle", "순환",
            "Wave", "물결",
            "wave", "물결",
            "Cycle modes", "모드 순환",
            "Left", "왼쪽",
            "Middle", "가운데",
            "Right", "오른쪽",
            "Key", "키",
            "Row", "줄",
            "Zone", "구역",
            "All", "전체",
            "1 zone", "1구역",
            "per-key", "키별",
            "white backlight", "흰색 백라이트",
            "Base", "기본",
            "Boost", "부스트",
            "Leave", "유지",
            "leave", "유지",
            "Hotter", "더 뜨거운 쪽",
            "Efficient", "효율",
            "Aggressive", "적극",
            "Never", "안 함",
            "unknown", "알 수 없음",
            "none", "없음",
            "(nothing)", "(없음)",
            "Done", "완료",
            "asleep", "절전",
            "Applied to Balanced", "적용: 균형",
            "Back to Auto when cool", "식으면 자동으로 복귀",
            "Back to your choice when plugged in", "전원 연결 시 원래 설정으로 복귀",
            "Benchmark overlay", "벤치마크 오버레이",
            "Brightness", "밝기",
            "Built-in display", "내장 디스플레이",
            "CPU curve", "CPU 곡선",
            "CPU fan", "CPU 팬",
            "GPU fan", "GPU 팬",
            "CPU temperature drawn on the tray icon", "트레이 아이콘에 CPU 온도 표시",
            "Check for updates", "업데이트 확인",
            "Check now", "지금 확인",
            "Click the map to select", "배열을 클릭해 선택",
            "Command line, e.g. steam://open/bigpicture", "명령줄, 예: steam://open/bigpicture",
            "Cooler fans in Eco", "에코 모드 냉각 강화",
            "Diagnostics", "진단",
            "Eco on battery", "배터리에서 에코",
            "Edit as curve", "곡선으로 편집",
            "Efficiency", "효율",
            "Best performance", "최고 성능",
            "Floor", "최저",
            "Follows the mode", "모드 따름",
            "GPU power", "GPU 전력",
            "Graphics", "그래픽",
            "Hardware driver", "하드웨어 드라이버",
            "Hardware driver not detected", "하드웨어 드라이버 감지 안 됨",
            "Hotkeys", "단축키",
            "Install driver", "드라이버 설치",
            "Install", "설치",
            "Keyboard lighting controls", "키보드 조명 제어",
            "Keyboard lighting", "키보드 조명",
            "Lighting", "조명",
            "Link GPU fan to CPU curve", "GPU 팬을 CPU 곡선에 연동",
            "Log", "로그",
            "Lowest refresh rate on battery", "배터리에서 최저 주사율",
            "Move both together", "둘 다 함께 이동",
            "OMEN key auto-detected", "OMEN 키 자동 감지됨",
            "OMEN key learned", "OMEN 키 학습됨",
            "OMEN key not detected", "OMEN 키 감지 안 됨",
            "OMEN key", "OMEN 키",
            "The OMEN key", "OMEN 키",
            "Open Windows lighting settings", "Windows 조명 설정 열기",
            "Power gain", "전력 증강",
            "Ramp delay", "가속 지연",
            "Refresh rate", "주사율",
            "Learn", "학습",
            "Relearn", "다시 학습",
            "Report Issue", "문제 신고",
            "Reset", "초기화",
            "Resets to default then quits", "기본값으로 되돌리고 종료",
            "Restores your mode when plugged in", "전원 연결 시 모드 복원",
            "Running at max", "최대로 동작 중",
            "Until it stops", "중지까지",
            "Scheduled task, no prompt at logon", "예약 작업, 로그온 시 확인 창 없음",
            "Select", "선택",
            "Sensor refresh", "센서 갱신",
            "Speed", "속도",
            "Start with Windows", "Windows 시작 시 실행",
            "Stop after", "자동 중지",
            "Stops the vendor key handler and its logon task", "제조사 키 처리기와 로그온 작업 중지",
            "Sync Windows power mode", "Windows 전원 모드 동기화",
            "Take over the OMEN key", "OMEN 키 가져오기",
            "Takes effect after a restart", "다시 시작 후 적용",
            "Temperature in the tray", "트레이 온도 표시",
            "Thermal guard", "과열 보호",
            "thermal guard", "과열 보호",
            "Turn off for a white-only backlight. Fn still switches it", "흰색 백라이트 전용이면 끄세요. Fn 키 전환은 그대로",
            "Uninstall", "제거",
            "Warm-up, countdown and result over the game", "게임 위에 예열, 카운트다운, 결과 표시",
            "While the window is open. Faster costs a little battery", "창이 열린 동안. 빠를수록 전력 소모",
            "Applies on next start", "다시 시작 후 적용",
            "(detecting)", "(감지 중)",
            "Change the rule", "규칙 변경",
            "Change the shortcuts: click one, then press the keys you want. Esc keeps the old one, Backspace removes it.", "단축키 변경: 하나를 클릭한 뒤 원하는 키를 누르세요. Esc는 기존 키 유지, Backspace는 삭제입니다.",
            "Check once a day when Ohman starts, and download a new version in the background", "Ohman 시작 시 하루 한 번 확인하고 새 버전을 백그라운드에서 내려받습니다",
            "Click, then press the key you want to bind", "클릭한 뒤 지정할 키를 누르세요",
            "Collects everything needed to add or fix this laptop, copies it, and opens a prefilled GitHub issue", "이 노트북 지원 추가나 수정에 필요한 정보를 모아 복사하고, 미리 채운 GitHub 이슈를 엽니다",
            "Colour", "색상",
            "Command line the OMEN key starts, e.g. a game launcher or a script", "OMEN 키가 실행할 명령줄 (예: 게임 런처, 스크립트)",
            "Hide (keeps running in the tray)", "숨기기 (트레이에서 계속 실행)",
            "How long the curve has to want the fans before they start, and how gently they climb after", "곡선이 팬을 요구한 뒤 돌기 시작할 때까지의 시간과, 이후 올라가는 완만함",
            "Not now", "나중에",
            "Not running as administrator: hardware is simulated", "관리자 권한 아님: 하드웨어 시뮬레이션 중",
            "On: one curve, both fans follow the hotter chip. Off: a curve per fan.", "켬: 곡선 하나, 두 팬이 더 뜨거운 칩을 따름. 끔: 팬마다 곡선.",
            "Read the CPU's own temperature and power limits through the driver, and drive the fans through it where the firmware refuses", "드라이버로 CPU 자체 온도와 전력 제한을 읽고, 펌웨어가 거부하면 팬도 드라이버로 제어",
            "The lowest speed the curve may hold, whatever the temperature", "온도와 관계없이 곡선이 유지할 최저 속도",
            "What OMEN Gaming Hub calls Smart Performance Gain: a bigger shared CPU + GPU power budget", "OMEN Gaming Hub의 Smart Performance Gain: 더 큰 CPU + GPU 공유 전력 예산",
            "Windows efficiency mode", "Windows 효율 모드",
            "GPU base power", "GPU 기본 전력",
            "Default thermal policy", "기본 열 정책",
            "Performance thermal policy", "성능 열 정책",
            "GPU base", "GPU 기본",
            "GPU boost", "GPU 부스트",
            "GPU max", "GPU 최대",
            "Update available", "업데이트 있음",
            "This model's own curve", "이 모델 기본 곡선",
            "Both fans at full speed", "두 팬 최고 속도",
            "Your own levels or curve, on the Fans page", "팬 페이지에서 직접 정한 단계나 곡선",
            "Your own curve, remembered per mode", "모드별로 기억하는 내 곡선",
            "Fixed levels, held", "고정 단계 유지",
            "Next mode", "다음 모드",
            "Open this window", "이 창 열기",
            "Toggle max fan", "최대 팬 전환",
            "Start a command of your choice", "원하는 명령 실행",
            "The GPU's standard power limit", "GPU 표준 전력 제한",
            "Lets the GPU borrow power from the CPU when it needs it", "필요할 때 GPU가 CPU 전력을 빌려 씀",
            "A raised power limit as well as the borrowing", "전력 빌리기에 더해 전력 제한 상향",
            "Base in Eco, Boost in Balanced, Max in Performance", "에코는 기본, 균형은 부스트, 성능은 최대",
            "Updates twice a second", "초당 두 번 갱신",
            "Updates every second", "매초 갱신",
            "The default", "기본값",
            "The keyboard page comes back when Ohman next starts", "키보드 페이지는 Ohman을 다시 시작하면 돌아옵니다",
            "checking…", "확인 중…",
            "running…", "실행 중…",
            "collecting…", "수집 중…",
            "resetting...", "초기화 중...",
            "press the OMEN key now… (10 s)", "지금 OMEN 키를 누르세요… (10초)",
            "Copied. Paste it into the issue, or drag support-info.txt in", "복사됨. 이슈에 붙여넣거나 support-info.txt를 끌어다 놓으세요",
            "Saved as support-info.txt, drag it into the issue", "support-info.txt로 저장됨. 이슈에 끌어다 놓으세요",
            "Curve follows", "곡선 기준",
            "The sensor this mode's fan curve reads", "이 모드의 팬 곡선이 읽는 센서",
            "Curve hysteresis", "곡선 히스테리시스",
            "Fans step down only this far below the last rise", "마지막 상승보다 이만큼 내려가야 팬 감속",
            "System fan", "시스템 팬",
            "Both fans held at this speed (Manual)", "두 팬을 이 속도로 유지 (수동)",
            "Performance with the top power limits", "최고 전력 제한의 성능 모드",
            "Sustained power (PL1)", "지속 전력 (PL1)",
            "Boost power (PL2)", "부스트 전력 (PL2)",
            "Peak power (PL4)", "최대 전력 (PL4)",
            "Current limit (IccMax)", "전류 제한 (IccMax)",
            "Battery limit", "배터리 제한",
            "Unleash lowers PL1 below this charge", "이 충전량 아래에서 Unleash가 PL1을 낮춤",
            "Surface limit", "표면 온도 제한",
            "Unleash lowers PL1 above this temperature", "이 온도 위에서 Unleash가 PL1을 낮춤",
            "Load line", "로드 라인",
            "P-core ratios", "P코어 배수",
            "E-core ratios", "E코어 배수",
            "Voltage offset", "전압 오프셋",
            "Temperature target", "목표 온도",
            "Degrees below TjMax", "TjMax보다 낮출 온도",
            "Core clock", "코어 클럭",
            "Memory clock", "메모리 클럭",
            "Mode in games", "게임 중 모드",
            "Not on this laptop", "이 노트북에서 지원 안 됨",
            "Fan curve in games", "게임 중 팬 곡선",
            "PL1 in games", "게임 중 PL1",
            "PL2 in games", "게임 중 PL2",
            "More games", "추가 게임",
            "Exe names, e.g. mygame.exe;other.exe", "exe 이름, 예: mygame.exe;other.exe",
            "Windows Game Mode", "Windows 게임 모드",
            "Refresh rate on AC", "AC 전원 주사율",
            "Refresh rate on battery", "배터리 주사율",
            "Processor boost in Eco", "에코 프로세서 부스트",
            "Processor boost in Balanced", "균형 프로세서 부스트",
            "Processor boost in Performance", "성능 프로세서 부스트",
            "Not supported on this CPU (undervolt protection)", "이 CPU에서 지원 안 됨 (언더볼트 보호)",
            "Read-only on this laptop", "이 노트북에서는 읽기 전용",
            "Needs the driver", "드라이버 필요",
            "Not available in demo mode", "데모 모드에서 사용 불가",
            "No game running", "실행 중인 게임 없음",
            "Not on this laptop: its firmware locks up at max. Use Manual", "이 노트북에서 불가: 최대에서 펌웨어가 멈춤. 수동을 쓰세요",
            "Show", "열기",
            "Benchmark done", "벤치마크 완료",
            "Benchmark not saved", "벤치마크 저장 안 됨",
            "Benchmark stopped", "벤치마크 중지됨",
            "Benchmark ended", "벤치마크 종료",
            "Click for the full result and the card.", "클릭하면 전체 결과와 카드를 봅니다.",
            "Switch to your game", "게임으로 전환하세요",
            "warm", "예열",
            "settling", "안정화 중",
            "measuring in", "측정까지",
            "avg", "평균",
            "ended", "종료",
            "waiting for a game", "게임 대기 중",
            "paused", "일시정지",
            "starting", "시작 중",
            "simulated hardware", "시뮬레이션 하드웨어",
            "firmware unavailable", "펌웨어 사용 불가",
            "Firmware unavailable", "펌웨어 사용 불가",
            "The zone colours pulse", "구역 색이 맥동",
            "Every zone through the spectrum together", "모든 구역이 함께 색상 순환",
            "The spectrum travels across the zones", "색상이 구역을 가로질러 흐름",
            "Hand the keyboard to Windows Dynamic Lighting", "키보드를 Windows 동적 조명에 넘김",
            "This keyboard offers no lighting interface Ohman can drive; see the note below", "이 키보드에는 Ohman이 제어할 조명 인터페이스가 없음. 아래 설명 참고",
            "Windows Dynamic Lighting cannot drive this keyboard", "Windows 동적 조명이 이 키보드를 제어할 수 없음",
            "Windows Dynamic Lighting", "Windows 동적 조명",
            "This keyboard lights in zones, not per key", "이 키보드는 키별이 아닌 구역별 조명",
            "whole keyboard", "키보드 전체",
            "every zone", "모든 구역",
            "The keyboard is showing its own lighting; Ohman has not written to it. Pick a mode to light it from here.", "키보드가 자체 조명을 표시 중입니다. Ohman은 아직 쓰지 않았습니다. 여기서 모드를 고르면 조명을 켭니다.",
            "Ohman cannot light this keyboard. HP's firmware interface answers for per-key boards but does nothing, and this keyboard offers no lighting interface of its own. Windows Dynamic Lighting can still light it. Run Ohman.exe --lamps and open an issue with what it prints.", "Ohman은 이 키보드 조명을 켤 수 없습니다. HP 펌웨어 인터페이스는 키별 조명 보드에 응답만 하고 동작하지 않으며, 이 키보드에는 자체 조명 인터페이스가 없습니다. Windows 동적 조명으로는 켤 수 있습니다. Ohman.exe --lamps를 실행하고 출력 내용으로 이슈를 열어 주세요.",
            "Ohman cannot light this keyboard. HP's firmware interface answers for per-key boards but does nothing, and this keyboard offers no lighting interface of its own. Run Ohman.exe --lamps and open an issue with what it prints.", "Ohman은 이 키보드 조명을 켤 수 없습니다. HP 펌웨어 인터페이스는 키별 조명 보드에 응답만 하고 동작하지 않으며, 이 키보드에는 자체 조명 인터페이스가 없습니다. Ohman.exe --lamps를 실행하고 출력 내용으로 이슈를 열어 주세요.",
            "The backlight is off. Pick a mode to turn it back on, or press the keyboard backlight key.", "백라이트가 꺼져 있습니다. 모드를 고르거나 키보드 백라이트 키를 누르면 다시 켜집니다.",
            "Windows Dynamic Lighting has the keyboard. Its colours and effects come from Windows settings.", "Windows 동적 조명이 키보드를 제어 중입니다. 색과 효과는 Windows 설정에서 정합니다.",
            "No Dynamic Lighting device for this keyboard was found; Windows cannot drive it.", "이 키보드의 동적 조명 장치를 찾지 못했습니다. Windows가 제어할 수 없습니다.",
            "keyboard's own lighting", "키보드 자체 조명",
            "Keyboard's own lighting", "키보드 자체 조명",
            "no interface we can drive", "제어 가능한 인터페이스 없음",
            "windows lighting", "Windows 조명",
            "backlight off", "백라이트 꺼짐",
            "own colours", "자체 색",
            "This model's curve", "이 모델 곡선",
            "read-only", "읽기 전용",
            "Fan curve", "팬 곡선",
            "drag a point", "점 끌기",
            "shift-drag moves all", "Shift+끌기로 전체 이동",
            "steady", "유지",
            "rising", "상승",
            "falling", "하강",
            "Reset curve", "곡선 초기화",
            "Loud", "소음 큼",
            "Fans auto", "팬 자동",
            "Both fans to full speed", "두 팬 최고 속도",
            "Back to the firmware curve", "펌웨어 곡선으로 복귀",
            "manual fans", "수동 팬",
            "OMEN key: no command set (Settings)", "OMEN 키: 명령 없음 (설정)",
            "to update", "하여 업데이트",
            "never checked", "확인한 적 없음",
            "checked just now", "방금 확인",
            "Changelog", "변경 내역",
            "Downloading…", "다운로드 중…",
            "Download", "다운로드",
            "more accurate CPU temperature", "더 정확한 CPU 온도",
            "a more accurate CPU temperature", "더 정확한 CPU 온도",
            "power limits & throttle reasons", "전력 제한과 스로틀 원인",
            "and fan levels on this board", "이 보드의 팬 단계",
            "Installed", "설치됨",
            "restart Windows to finish", "Windows를 다시 시작해 마무리",
            "Restart now", "지금 다시 시작",
            "Update", "업데이트",
            "fan levels", "팬 단계",
            "CPU temperature and power limits", "CPU 온도와 전력 제한",
            "CPU temperature", "CPU 온도",
            "simulated", "시뮬레이션",
            "open", "사용 중",
            "Remove", "제거",
            "Troubleshoot", "문제 해결",
            "Same driver FanControl, LibreHardwareMonitor and a dozen other hardware tools install. Removable any time.", "FanControl, LibreHardwareMonitor 등 여러 하드웨어 도구가 설치하는 같은 드라이버입니다. 언제든 제거할 수 있습니다.",
            "The driver is installed and waits for a restart", "드라이버 설치됨, 다시 시작 대기 중",
            "Windows gives one fixed number for this CPU, so the fans hold a safe speed. The driver reads the real one.", "Windows가 이 CPU 온도를 고정값으로만 알려 주어 팬이 안전 속도를 유지합니다. 드라이버는 실제 온도를 읽습니다.",
            "Simulated hardware: nothing to install", "시뮬레이션 하드웨어: 설치할 것 없음",
            "Copied - paste it into a GitHub issue or Discord", "복사됨. GitHub 이슈나 Discord에 붙여넣으세요",
            "See below", "아래 참고",
            "the driver", "드라이버",
            "Custom TGP + PPAB", "사용자 TGP + PPAB",
            "Base TGP", "기본 TGP",
            "Back when Ohman next starts", "Ohman을 다시 시작하면 돌아옴",
            "cycles", "순환",
            "runs a command", "명령 실행",
            "You're the first to try this on your laptop. If it works, tell us on Discord or Reddit and we'll mark it verified.", "이 노트북에서 처음 시도하는 사용자입니다. 잘 동작하면 Discord나 Reddit에 알려 주세요. 검증됨으로 표시합니다.",
            "Ohman is driving this laptop's firmware", "Ohman이 이 노트북 펌웨어를 제어 중",
            "Die temperature, read from the CPU itself", "CPU에서 직접 읽은 다이 온도",
            "Press keys…", "키 입력…",
            "Press keys", "키 입력",
            "Reset all", "모두 초기화",
            "Hold Ctrl, Alt, Shift or Win with it, or use an F-key", "Ctrl, Alt, Shift, Win 중 하나와 함께 누르거나 F 키를 쓰세요",
            "In use by another program, so it does nothing here. Click to pick a different one.", "다른 프로그램이 사용 중이라 여기서는 동작하지 않습니다. 클릭해 다른 키를 고르세요.",
            "No shortcuts set", "단축키 없음",
            "A stalled fan always gets max, whatever this says", "멈춘 팬은 이 설정과 관계없이 항상 최대",
            "How long it holds on after both readings are back under", "두 값이 기준 아래로 돌아온 뒤 유지하는 시간",
            "When CPU", "CPU",
            "or chassis", "또는 섀시",
            "turn fans", "이상이면 팬",
            "for", "유지",
            "Starts with Windows from now on (Settings to change)", "이제 Windows 시작 시 실행됩니다 (설정에서 변경)",
            "Autostart needs the administrator build", "자동 시작에는 관리자 빌드가 필요합니다",
            "Ohman is running from a temporary folder. Move it somewhere permanent or it will not start with Windows", "Ohman이 임시 폴더에서 실행 중입니다. 고정된 위치로 옮기지 않으면 Windows 시작 시 실행되지 않습니다",
            "Starts with Windows", "Windows 시작 시 실행",
            "Autostart removed", "자동 시작 해제됨",
            "Click to change", "클릭해 변경",
            "GPU temperature", "GPU 온도",
            "CPU power", "CPU 전력",
            "CPU clock", "CPU 클럭",
            "GPU load", "GPU 사용률",
            "The game's own settings for this run: click to edit", "이 실행의 게임 설정: 클릭해 편집",
            "1% low", "1% 최저",
            "1% low ·", "1% 최저 ·",
            "0.1% low —", "0.1% 최저 —",
            "1% LOW", "1% 최저",
            "0.1% LOW", "0.1% 최저",
            "low", "최저",
            "first in this setup", "이 구성에서 첫 실행",
            "frame time", "프레임 시간",
            "It starts once a game in front is drawing", "앞에 있는 게임이 화면을 그리기 시작하면 시작합니다",
            "Back", "뒤로",
            "Runs", "실행 기록",
            "BEST", "최고",
            "LAST", "최근",
            "Best", "최고",
            "Last", "최근",
            "last", "최근",
            "fps avg / 1% low", "fps 평균 / 1% 최저",
            "Export CSV", "CSV 내보내기",
            "Every run as a spreadsheet, in Documents\\Ohman", "모든 실행 기록을 스프레드시트로 저장 (Documents\\Ohman)",
            "Share", "공유",
            "Layout", "레이아웃",
            "Graph", "그래프",
            "Summary", "요약",
            "Graphs", "그래프 전체",
            "Square", "정사각형",
            "The numbers and one graph, 1080 x 1350", "수치와 그래프 1개, 1080 x 1350",
            "All eight graphs, 1080 x 1350", "그래프 8개 전체, 1080 x 1350",
            "The numbers and one graph, 1080 x 1080", "수치와 그래프 1개, 1080 x 1080",
            "Copy", "복사",
            "to the clipboard", "클립보드로",
            "Save", "저장",
            "Copied: paste it anywhere", "복사됨: 원하는 곳에 붙여넣으세요",
            "measuring", "측정 중",
            "no runs yet", "실행 기록 없음",
            "warm up", "예열",
            "measure", "측정",
            "card", "카드",
            "warmed", "예열됨",
            "measured", "측정됨",
            "ready", "준비됨",
            "waiting", "대기 중",
            "making", "생성 중",
            "Add the game's settings", "게임 설정 추가",
            "Downloading PresentMon…", "PresentMon 다운로드 중…",
            "Get PresentMon", "PresentMon 받기",
            "Intel, signed", "Intel 서명",
            "Intel's open-source frame counter (MIT). Downloaded once from its GitHub release, checked before every run.", "Intel의 오픈 소스 프레임 측정기 (MIT). GitHub 릴리스에서 한 번 내려받고, 매 실행 전 검사합니다.",
            "Start", "시작",
            "Past runs", "이전 기록",
            "Share card", "카드 공유",
            "pick a layout", "레이아웃 선택",
            "Run again", "다시 실행",
            "Ohman stays in the tray meanwhile", "그동안 Ohman은 트레이에 있습니다",
            "Cancel", "취소",
            "until temperatures settle", "온도 안정까지",
            "counts only while the game is in front", "게임이 앞에 있을 때만 측정",
            "Skip", "건너뛰기",
            "Stop", "중지",
            "hands on the game", "게임에 집중하세요",
            "resumes in the game", "게임으로 돌아가면 재개",
            "peak", "최고",
            "a minute", "1분",
            "settled", "안정됨",
            "nearly settled", "거의 안정",
            "still rising", "아직 상승",
            "still falling", "아직 하강",
            "average so far", "현재까지 평균",
            "so far", "현재까지",
            "now, not counted", "현재, 미집계",
            "needs a game", "게임 필요",
            "counting frames", "프레임 집계 중",
            "warming up, not counted", "예열 중, 미집계",
            "your runs show up here", "실행 기록이 여기에 표시됩니다",
            "live", "실시간",
            "GPU · not read", "GPU · 읽지 못함",
            "of top speed", "최고 속도 대비",
            "Delete this run", "이 기록 삭제",
            "Click again to delete", "다시 클릭하면 삭제",
            "delete", "삭제",
            "Run deleted", "기록 삭제됨",
            "Could not delete this run", "기록을 삭제하지 못함",
            "Update check failed", "업데이트 확인 실패",
            "Ohman is up to date", "Ohman이 최신 버전입니다",
            "Max fan off", "최대 팬 꺼짐",
            "Fan levels now go through the driver", "이제 팬 단계는 드라이버로 제어합니다",
            "Driver installed", "드라이버 설치됨",
            "Driver removed", "드라이버 제거됨",
            "Game profile off", "게임 프로필 꺼짐",
            "Fans on your curve", "팬: 내 곡선",
            "On battery → Eco", "배터리 → 에코",
            "Simulated hardware: OMEN Gaming Hub is left alone", "시뮬레이션 하드웨어: OMEN Gaming Hub는 건드리지 않음",
            "Unsupported board: OMEN Gaming Hub keeps the key", "지원하지 않는 보드: OMEN 키는 OMEN Gaming Hub가 유지",
            "OMEN Gaming Hub's launcher restored at next logon", "다음 로그온 시 OMEN Gaming Hub 실행기 복원",
            "Keyboard off", "키보드 꺼짐",
            "This firmware will not take fan levels; its own curve stays in charge", "이 펌웨어는 팬 단계를 받지 않습니다. 펌웨어 곡선이 계속 제어합니다",
            "Fan writes failing; firmware curve will take over", "팬 쓰기 실패. 펌웨어 곡선이 제어를 넘겨받습니다",
            "Max fan is refused on this board (its firmware locks up on it); use Manual instead", "이 보드는 최대 팬을 거부합니다 (펌웨어가 멈춤). 대신 수동을 쓰세요",
            "The fans are not answering the thermal guard. Save your work and restart the machine.", "팬이 과열 보호에 응답하지 않습니다. 작업을 저장하고 기기를 다시 시작하세요.",
            "Thermal guard released", "과열 보호 해제됨"
        };
        static readonly string[] Formats = {
            "Undo everything {0} changed, then quit?\n\nIt re-enables OMEN Gaming Hub's tasks, gives the keyboard back to Windows, puts the refresh rate back, sets the mode to balanced, hands the fans back to the firmware, turns the backlight on, and deletes its own settings and log.\n\nThe graphics mode is left as you set it, because changing that needs a restart.\n\nAfterwards you can delete {1}.exe and nothing of it is left behind.",
            "{0}에서 바꾼 모든 설정을 되돌리고 종료할까요?\n\nOMEN Gaming Hub 작업을 다시 켜고, 키보드를 Windows에 돌려주고, 주사율을 되돌리고, 모드를 균형으로 바꾸고, 팬을 펌웨어에 넘기고, 백라이트를 켜고, 자체 설정과 로그를 삭제합니다.\n\n그래픽 모드는 바꾸려면 다시 시작이 필요하므로 그대로 둡니다.\n\n그 후 {1}.exe를 삭제하면 아무것도 남지 않습니다.",
            "Also remove the driver {0} installed?\n\nSay No if another program (FanControl, LibreHardwareMonitor) uses it.",
            "{0}에서 설치한 드라이버도 제거할까요?\n\n다른 프로그램(FanControl, LibreHardwareMonitor)이 사용 중이면 아니요를 누르세요.",
            "Done:\n\n{0}\n{1} closes now. Delete {2}.exe when it does.",
            "완료:\n\n{0}\n{1}이(가) 이제 종료됩니다. 종료되면 {2}.exe를 삭제하세요.",
            "Done.\n\n{0} closes now. Delete {1}.exe when it does.",
            "완료.\n\n{0}이(가) 이제 종료됩니다. 종료되면 {1}.exe를 삭제하세요.",
            "Turn the thermal guard off?\n\nThe guard forces both fans to maximum when the CPU passes {0}°, the chassis sensor passes {1}°, or the fans read stalled while the machine is warm. With it off, nothing in {2} will step in.\n\nTurn it off?",
            "과열 보호를 끌까요?\n\n과열 보호는 CPU가 {0}°, 섀시 센서가 {1}°를 넘거나, 기기가 뜨거운데 팬이 멈춘 것으로 읽히면 두 팬을 최대로 돌립니다. 끄면 {2}의 개입이 없습니다.\n\n끌까요?",
            "Switch graphics to {0}?\n\nThe change is written now and takes effect after a restart, the same way OMEN Gaming Hub does it.\n\nRestart now?",
            "그래픽 모드 전환: {0}\n\n변경은 지금 기록되고 다시 시작 후 적용됩니다. OMEN Gaming Hub와 같은 방식입니다.\n\n지금 다시 시작할까요?",
            "Restart Windows now to finish installing {0}?",
            "{0} 설치를 마치려면 지금 Windows를 다시 시작할까요?",
            "Desktops aren't supported (board {0}). Read-only: nothing is written to the firmware and OMEN Gaming Hub stays in charge.",
            "데스크톱은 지원하지 않습니다 (보드 {0}). 읽기 전용: 펌웨어에 아무것도 쓰지 않으며 OMEN Gaming Hub가 계속 제어합니다.",
            "Unsupported laptop (board {0}). Read-only: nothing is written to the firmware. Run tools\\support\\support-info.cmd and open a GitHub issue to add it.",
            "지원하지 않는 노트북 (보드 {0}). 읽기 전용: 펌웨어에 아무것도 쓰지 않습니다. tools\\support\\support-info.cmd를 실행하고 GitHub 이슈를 열어 지원을 요청하세요.",
            "Ohman cannot light this keyboard. {0}",
            "Ohman은 이 키보드 조명을 켤 수 없습니다. {0}",
            "Your firmware refuses fan levels through BIOS commands. {0} can set them through a driver.",
            "펌웨어가 BIOS 명령의 팬 단계를 거부합니다. 드라이버를 통하면 {0}에서 설정할 수 있습니다.",
            "Safe, {0} falls back to the temperature Windows reports.",
            "안전함: 드라이버가 없으면 Windows가 알려 주는 온도를 씁니다.",
            "The firmware is holding the fans at {0} and ignoring the curve. Switching modes usually frees them.",
            "펌웨어가 팬을 {0}에 고정하고 곡선을 무시합니다. 모드를 바꾸면 보통 풀립니다.",
            "The driver could not hold the fans ({0}); firmware curve in charge",
            "드라이버가 팬을 유지하지 못함 ({0}). 펌웨어 곡선이 제어",
            "Thermal guard is holding the fans; {0} resumes when cool",
            "과열 보호가 팬을 잡고 있습니다. 식으면 {0} 재개",
            "Thermal guard: fans to max (CPU {0}, ambient {1})",
            "과열 보호: 팬 최대 (CPU {0}, 주변 {1})",
            "Thermal guard: {0} until cool",
            "과열 보호: 식을 때까지 {0}",
            "Lets go once the CPU is under {0}° and the chassis under {1}°",
            "CPU {0}° 미만, 섀시 {1}° 미만이면 해제",
            "Lets go once the CPU is under {0}°",
            "CPU {0}° 미만이면 해제",
            "{0} forces {1} above {2}° CPU",
            "CPU {2}° 초과 시 {1} 강제",
            "Below {0}° for {1} minutes",
            "{0}° 미만 {1}분 유지",
            "Driver installed, but it could not be opened: {0}",
            "드라이버 설치됨, 열지 못함: {0}",
            "Driver install failed: {0}",
            "드라이버 설치 실패: {0}",
            "Could not remove the driver: {0}",
            "드라이버 제거 실패: {0}",
            "Could not switch to {0} Hz",
            "{0} Hz로 전환하지 못함",
            "Could not install the update: {0}",
            "업데이트 설치 실패: {0}",
            "Cannot open the releases page: {0}",
            "릴리스 페이지를 열 수 없음: {0}",
            "Cannot open Windows settings: {0}",
            "Windows 설정을 열 수 없음: {0}",
            "Cannot open log: {0}",
            "로그를 열 수 없음: {0}",
            "Cannot open {0}: {1}",
            "열 수 없음 ({0}): {1}",
            "BIOS interface unavailable: {0}",
            "BIOS 인터페이스 사용 불가: {0}",
            "Not supported on this CPU: {0}",
            "이 CPU에서 지원 안 됨: {0}",
            "Benchmark done, but it could not be saved: {0}",
            "벤치마크 완료, 저장 실패: {0}",
            "Benchmark done: {0}",
            "벤치마크 완료: {0}",
            "Benchmark ended: {0}",
            "벤치마크 종료: {0}",
            "OMEN key command failed: {0}",
            "OMEN 키 명령 실패: {0}",
            "OMEN key runs: {0}",
            "OMEN 키 실행: {0}",
            "OMEN key bound to event {0}",
            "OMEN 키 이벤트 연결: {0}",
            "The OMEN key now belongs to {0}",
            "이제 OMEN 키는 {0}에서 처리합니다",
            "Restart failed: {0}",
            "다시 시작 실패: {0}",
            "Export failed: {0}",
            "내보내기 실패: {0}",
            "Game running: {0}",
            "게임 실행 중: {0}",
            "Game profile: {0}",
            "게임 프로필: {0}",
            "Version {0} is available",
            "버전 {0} 사용 가능",
            "Update to {0} is ready",
            "{0} 업데이트 준비됨",
            "Updated to {0}",
            "업데이트 완료: {0}",
            "{0} is already used by another program",
            "다른 프로그램이 이미 사용 중: {0}",
            "{0} runs saved to {1}",
            "실행 기록 {0}개 저장: {1}",
            "Saved to {0}",
            "저장 위치: {0}",
            "schtasks failed ({0})",
            "schtasks 실패 ({0})",
            "{0} failed: {1}",
            "{0} 실패: {1}",
            "{0}, last refreshed {1}",
            "{0}, 마지막 갱신 {1}",
            "{0}; the refresh is overdue",
            "{0}; 갱신 지연",
            "8 values, e.g. {0}",
            "값 8개, 예: {0}",
            "Applied to {0}",
            "적용: {0}",
            "Applied {0}",
            "적용: {0}",
            "Exit {0}",
            "{0} 종료",
            "Show {0}",
            "{0} 열기",
            "Restart {0}",
            "{0} 다시 시작",
            "Plugged in → {0}",
            "전원 연결 → {0}",
            "Power gain {0}",
            "전력 증강 {0}",
            "Fans {0} / {1}",
            "팬 {0} / {1}",
            "Keyboard {0}",
            "키보드 {0}",
            "CPU is {0}° right now",
            "현재 CPU {0}°",
            "Chassis is {0}° right now",
            "현재 섀시 {0}°",
            "Battery {0}",
            "배터리 {0}",
            "board {0}",
            "보드 {0}",
            "ambient {0}",
            "주변 {0}",
            "at least {0}",
            "최소 {0}",
            "warming up {0}",
            "예열 중 {0}",
            "measuring in {0}",
            "{0}초 후 측정",
            "measuring {0} of {1}",
            "측정 중 {0} / {1}",
            "checked {0} min ago",
            "{0}분 전 확인",
            "checked {0} hour ago",
            "{0}시간 전 확인",
            "checked {0} hours ago",
            "{0}시간 전 확인",
            "checked {0} day ago",
            "{0}일 전 확인",
            "checked {0} days ago",
            "{0}일 전 확인",
            "needs {0} or newer",
            "{0} 이상 필요",
            "Adds {0}",
            "추가 기능: {0}",
            "adds {0}",
            "추가 기능: {0}",
            "first {0} run",
            "첫 {0} 실행",
            "{0} in the game stops it",
            "게임에서 {0} 누르면 중지",
            "{0} stops it",
            "{0} 누르면 중지",
            "{0} frames so far",
            "지금까지 {0} 프레임",
            "{0} of {1}",
            "{0} / {1}",
            "of {0}",
            "최대 {0}",
            "cap {0}",
            "최대 {0}",
            "{0} left",
            "{0} 남음",
            "in {0}",
            "{0} 후",
            "vs {0}",
            "{0} 대비",
            "peak {0}",
            "최고 {0}",
            "limit {0} W",
            "제한 {0} W",
            "power limit {0}",
            "전력 제한 {0}",
            "{0} W now",
            "현재 {0} W",
            "{0} W budget",
            "{0} W 예산",
            "{0} at the end",
            "종료 시 {0}",
            "{0} 0.1% low",
            "0.1% 최저 {0}",
            "{0} 1% low",
            "1% 최저 {0}",
            "{0} fps avg",
            "평균 {0} fps",
            "stutter {0}",
            "끊김 {0}",
            "{0} GPU fan",
            "GPU 팬 {0}",
            "{0} of top speed",
            "최고 속도의 {0}",
            "{0} key selected",
            "키 {0}개 선택됨",
            "{0} keys selected",
            "키 {0}개 선택됨",
            "{0} zones",
            "{0}구역",
            "{0} fans",
            "팬 {0}개",
            "{0} runs",
            "{0}회",
            "{0} run",
            "{0}회",
            "{0} games",
            "게임 {0}개",
            "{0} game",
            "게임 {0}개",
            "{0} Hz refresh rate",
            "{0} Hz 주사율",
            "{0} graphics",
            "{0} 그래픽",
            "{0} after the next restart",
            "다음 재시작 후 {0}",
            "{0} available",
            "{0} 사용 가능",
            "{0} toggles",
            "{0} 전환",
            "{0} modes",
            "{0} 모드",
            "{0} mode",
            "{0} 모드",
            "{0} max fan",
            "{0} 최대 팬",
            "{0} cycles",
            "{0} 순환",
            "{0} runs a command",
            "{0} 명령 실행",
            "{0} benchmark",
            "{0} 벤치",
            "{0} eco",
            "{0} 에코",
            "{0} balanced",
            "{0} 균형",
            "{0} performance",
            "{0} 성능",
            "{0} min",
            "{0}분",
            "{0} s",
            "{0}초",
            "{0} and {1}",
            "{0}, {1}",
            "CPU {0}",
            "CPU {0}",
            "GPU {0}",
            "GPU {0}",
            "{0}: {1}",
            "{0}: {1}"
        };
        static readonly Dictionary<string, string> words = new Dictionary<string, string>(StringComparer.Ordinal);
        static readonly List<Regex> formatRx = new List<Regex>();
        static readonly List<string> formatKo = new List<string>();
        static readonly Dictionary<string, string> cache = new Dictionary<string, string>(StringComparer.Ordinal);
        static readonly DependencyProperty WatchProperty = DependencyProperty.RegisterAttached("LangWatch", typeof(Watch), typeof(L));

        public static bool Korean { get; private set; }

        /// <summary>Pick the language and, for Korean, hook every TextBlock in the process.</summary>
        public static void Init(
            string setting
        ) {
            // 1. auto follows the Windows display language
            string lang = setting;
            if (lang == "auto") lang = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            Korean = lang == "ko";
            if (!Korean) return;

            // 2. Tables: exact text, then format strings turned into anchored patterns
            for (int i = 0; i + 1 < Words.Length; i += 2) words[Words[i]] = Words[i + 1];
            for (int i = 0; i + 1 < Formats.Length; i += 2) {
                string rx = Regex.Escape(Formats[i]);
                for (int n = 0; n < 4; n++) rx = rx.Replace("\\{" + n + "}", "(.+?)");
                formatRx.Add(new Regex("^" + rx + "$", RegexOptions.Singleline | RegexOptions.CultureInvariant));
                formatKo.Add(Formats[i + 1]);
            }

            // 3. Every TextBlock, from XAML or code, is translated at its first layout and whenever its text changes.
            //    Loaded is no use here: WPF only raises it on elements with an instance handler.
            EventManager.RegisterClassHandler(typeof(TextBlock), FrameworkElement.SizeChangedEvent, new SizeChangedEventHandler(OnSized));
        }

        /// <summary>The text in the chosen language; English, or text with no table entry, comes back unchanged.</summary>
        public static string T(
            string s
        ) {
            if (!Korean || string.IsNullOrEmpty(s)) return s;
            lock (cache) {
                string hit;
                if (cache.TryGetValue(s, out hit)) return hit;
            }
            string ko = Translate(s);
            lock (cache) {
                if (cache.Count > CacheMax) cache.Clear();
                cache[s] = ko;
                cache[ko] = ko;
            }
            return ko;
        }

        static string Translate(
            string s
        ) {
            // 1. Nothing to translate without a Latin letter
            bool letters = false;
            foreach (char c in s) letters |= (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
            if (!letters) return s;

            // 2. Keep the edge whitespace, translate what is inside it
            string core = s.Trim();
            if (core.Length != s.Length) {
                int lead = s.IndexOf(core, StringComparison.Ordinal);
                return s.Substring(0, lead) + T(core) + s.Substring(lead + core.Length);
            }

            // 3. Whole text, then the parts of a dotted line, or the tail of one split into runs
            string ko;
            if (words.TryGetValue(s, out ko)) return ko;
            if (s.Contains(" · ")) return Join(s, " · ");
            if (s.StartsWith("· ", StringComparison.Ordinal)) return "· " + T(s.Substring(2));

            // 4. A format string, with its values translated in turn
            for (int i = 0; i < formatRx.Count; i++) {
                Match m = formatRx[i].Match(s);
                if (!m.Success) continue;
                object[] values = new object[m.Groups.Count - 1];
                for (int g = 1; g < m.Groups.Count; g++) values[g - 1] = T(m.Groups[g].Value);
                return string.Format(CultureInfo.InvariantCulture, formatKo[i], values);
            }

            // 5. Lists
            if (s.Contains(" + ")) return Join(s, " + ");
            if (s.Contains(", ")) return Join(s, ", ");
            return s;
        }

        static string Join(
            string s,
            string separator
        ) {
            string[] parts = s.Split(new[] { separator }, StringSplitOptions.None);
            for (int i = 0; i < parts.Length; i++) parts[i] = T(parts[i]);
            return string.Join(separator, parts);
        }

        static void OnSized(
            object sender,
            SizeChangedEventArgs e
        ) {
            TextBlock tb = sender as TextBlock;
            if (tb == null || tb.GetValue(WatchProperty) != null) return;

            // The watch lives on the TextBlock and binds to it, so the two are collected together
            Watch w = new Watch(tb);
            tb.SetValue(WatchProperty, w);
            BindingOperations.SetBinding(w, Watch.TextProperty, new Binding { Source = tb, Path = new PropertyPath(TextBlock.TextProperty), Mode = BindingMode.OneWay });
            Apply(tb);
        }

        static void Apply(
            TextBlock tb
        ) {
            // 1. Formatted content (several runs, a link) is translated run by run so each keeps its colour
            List<Run> runs = new List<Run>();
            foreach (object child in LogicalTreeHelper.GetChildren(tb)) {
                Run run = child as Run;
                Span span = child as Span;
                if (run != null) runs.Add(run);
                if (span != null) runs.AddRange(span.Inlines.OfType<Run>());
            }

            // 2. Plain text is replaced whole, at once, so whatever measures it next sees the Korean
            if (runs.Count == 0) {
                string ko = T(tb.Text);
                if (ko != tb.Text) tb.SetCurrentValue(TextBlock.TextProperty, ko);
                return;
            }

            // 3. Runs change after the text container has finished its own update
            tb.Dispatcher.BeginInvoke(DispatcherPriority.DataBind, new Action(delegate {
                foreach (Run r in runs) {
                    string ko = T(r.Text);
                    if (ko != r.Text) r.Text = ko;
                }
            }));
        }

        /// <summary>[TextBlock 텍스트 감시]</summary>
        sealed class Watch : DependencyObject {
            public static readonly DependencyProperty TextProperty = DependencyProperty.Register("Text", typeof(string), typeof(Watch), new PropertyMetadata(null, OnText));
            readonly TextBlock owner;

            public Watch(
                TextBlock owner
            ) {
                this.owner = owner;
            }

            static void OnText(
                DependencyObject d,
                DependencyPropertyChangedEventArgs e
            ) {
                Apply(((Watch)d).owner);
            }
        }
    }
}

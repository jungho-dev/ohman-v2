# Ohman

## 개요

1. **소개**
    - ![Ohman 창: 모드, 실시간 온도와 팬 속도, 팬 곡선, 키보드 조명 편집기, 벤치마크 결과](docs/hero.png)
    - 2,500달러짜리 노트북을 사고도 대안 없는 필수 소프트웨어로 광고를 떠안는 상황의 대안이 Ohman.
    - 모드, 팬 곡선, 전력, 그래픽 전환, 키보드 조명, 게임 벤치마크를 1.8 MB 실행 파일 하나에 담음.
    - OMEN Gaming Hub, OMEN Light Studio를 대체하고 같은 펌웨어 인터페이스 사용; 광고, 서비스, 계정 없음.
    - Windows, [Linux](#linux) 지원.
2. **이 포크**
    - 원저자의 [P4R1H/Ohman](https://github.com/P4R1H/Ohman) 포크; 원본 크레딧은 그 프로젝트에 있음.
    - OMEN 16(보드 8D3F)용 OMEN Gaming Hub 동등 기능 추가: Unleash, PL1/PL2/PL4, IccMax, 표면, 배터리 제한, 로드 라인, 코어 배수, 전압 오프셋, GPU 오프셋, 게임 프로필; [OMEN 16(8D3F)과 명령줄](#omen-168d3f과-명령줄) 참고.
    - `ohmanctl` 명령줄(모든 키 get, set), 영어 또는 한국어 창 추가.
3. **링크**
    - 다운로드: [Ohman.exe](https://github.com/jungho-dev/ohman-v2/releases/latest/download/Ohman.exe)
    - 웹사이트: [ohmanapp.github.io](https://ohmanapp.github.io/)
    - 지원 노트북: [docs/laptops.md](docs/laptops.md)
    - 펌웨어 동작 원리: [docs/research.md](docs/research.md)
4. **문서**
    - 영어판: [README.md](README.md)
    - 소스 트리: [ARCHITECTURE-ko.md](ARCHITECTURE-ko.md)
    - 기여: [CONTRIBUTING.md](CONTRIBUTING.md)
    - 라이선스: [LICENSE.md](LICENSE.md)

---

## 기능

1. **모드**
    - Eco · Balanced · Performance; 클릭 한 번, OMEN 키, 단축키로 전환.
    - 모드마다 팬, 전력 게인, GPU 선택을 따로 기억; 창 전체가 그 모드 색으로 바뀜.
2. **팬**
    - Auto(이 모델 고유 곡선), Max, 팬별 Manual, 사용자 곡선: 드래그하는 7개 점, 하한, 상승 지연, 연결 해제 시 별도 GPU 곡선.
    - 실시간 값이 곡선 위에 표시됨.
3. **최대 팬**
    - 복귀 경로가 있는 최고 속도: 칩이 2분간 60° 미만이면 Auto로 복귀, 또는 15, 30, 60분 뒤 복귀.
4. **전력 게인**
    - OGH "Smart Performance Gain": NVIDIA Dynamic Boost가 쓰는 CPU+GPU 예산에 +0 ~ +15 W.
    - OMEN 16(8D3F): 45 W 기본값 위 모든 모드에서 +0 ~ +30 W(`TdpOffset`).
5. **GPU 전력**
    - Base · Boost · Max, 또는 모드 따름.
6. **그래픽**
    - Hybrid, Optimus, Discrete(MUX), iGPU 전용 중 펌웨어가 제공하는 것; 필요한 재시작 포함.
7. **조명**
    - 실제 켜지는 모양 그대로 그린 키보드.
    - 키, 행, 영역, 전체 선택 후 색상과 명도 선택; 또는 Breathe, Cycle, Wave, Windows 동적 조명에 인계.
    - 1영역, 4영역, 키별 중 키보드가 가진 방식.
8. **디스플레이**
    - 주사율, 원하면 배터리에서 최저 주사율.
9. **벤치마크**
    - 게임 중 Ctrl+Alt+R: 예열 후 평균 FPS, 1%와 0.1% 하위 프레임, 끊김 측정; 온도, 전력, 팬을 옆에 표시.
    - 모든 실행을 보관하고 공유 카드 생성; [측정 방식](docs/benchmark.md).
10. **실시간**
    - CPU, GPU 온도, CPU 패키지 와트, 팬 속도, 부하, 클럭, 섀시 센서, 배터리.
    - 트레이 아이콘에 CPU 온도.
11. **트레이**
    - 창을 열지 않고 모드, 팬 모드, 백라이트, 주사율, 그래픽 변경.
12. **OMEN 키**
    - 패널 열기, 모드 순환, 최대 팬 전환, 지정 명령 실행.
    - OGH 키 처리기는 되돌릴 수 있게 중지.
    - Shift+F11 모드 순환; 나머지는 Ctrl+Alt+E/B/P/M/O.
13. **안전**
    - CPU 과열, 섀시 과열, 팬 정지 시 열 보호가 최대 팬 강제; 경고와 함께 끌 수 있음.
    - 1 ~ 1800 rpm 레벨은 어떤 팬도 유지 못 하므로 거부; 0은 허용, 팬 정지.
14. **업데이트**
    - 새 빌드를 백그라운드로 받아 대기; 설정이나 레일에서 원할 때 재시작해 적용.
    - 몰래 설치하지 않음.
15. **드라이버**
    - 선택 사항; 설정에서 클릭 한 번으로 FanControl, LibreHardwareMonitor가 쓰는 서명 드라이버 [PawnIO](https://pawnio.eu) 설치.
    - 설치 시 CPU 다이 온도, 전력 제한, 스로틀 사유를 읽고, 펌웨어가 팬 레벨을 거부하는 보드에서는 임베디드 컨트롤러로 설정.
    - 없어도 Ohman 동작은 그대로.
16. **기타**
    - UAC 없이 Windows와 함께 시작, 배터리에서 Eco, Windows 전원 모드 동기화, 키로 설정 변경 시 화면 플래시.
    - 영어 또는 한국어 창(`Language=auto|en|ko`).
17. **Linux**
    - Linux에서도 같은 앱; [설치 방법](#linux).
18. **파일**
    - 설정은 `ohman.state`, 모든 동작 기록은 `ohman.log`, 벤치마크 실행은 `bench\runs`; 모두 실행 파일 옆.
19. **제거**
    - 설정의 **Uninstall**: Ohman이 바꾼 모든 것 원복, 팬과 키보드 반환, OMEN Gaming Hub 작업 재활성화, 자체 설정과 로그 삭제 후 종료.
    - 이후 폴더를 지우면 흔적 없음.

---

## 설치

1. **릴리스**
    - [Releases](../../releases/latest)에서 `Ohman.exe`를 받아 실행.
    - 펌웨어 인터페이스가 요구하므로 관리자 권한 요청.
    - 이후 Windows와 함께 시작; 설정에서 끌 수 있음.
    - Linux는 아래 [Linux](#linux) 참고.
2. **빌드**
    - Windows에 기본 포함된 컴파일러 사용: SDK, NuGet, 툴체인 불필요.
    - `.preview\Ohman.exe`는 시뮬레이션 하드웨어 위 같은 UI; 관리자 권한 불필요.
3. **로컬 빌드 설치**
    - 실행 중인 Ohman을 종료한 뒤 빌드된 `Ohman.exe`(명령줄용 `tools\ohmanctl.exe` 포함)를 설치본 위에 복사; 옆의 `ohman.state` 설정은 유지.

```bat
.cmd\build.cmd
```

---

## Linux

1. **상태**
    - HP는 Linux용 OMEN Gaming Hub를 만들지 않음; Ohman은 Linux에서도 동작.
    - Linux 지원은 버전 1.4.2부터 안정판, 베타 아님.
2. **설치**
    - 나머지는 [docs/linux.md](docs/linux.md).

```bash
curl -fsSL https://github.com/jungho-dev/ohman-v2/releases/latest/download/ohman-install.sh | sudo bash
```

---

## 내 노트북

1. **지원**
    - **모든 OMEN, Victus 노트북 지원.** Ohman이 펌웨어에 세대를 묻고 그에 맞게 구동.
    - 펌웨어가 제공하지 않는 컨트롤은 깨진 채가 아니라 숨김.
2. **모델**
    - OMEN 15, 16, 17 · OMEN MAX 16 · OMEN Transcend 14, 16 · Victus 15, 16(S, R 포함).
3. **검증**
    - Ohman은 HP OMEN Transcend 14(2024, 보드 8C58) 한 대에서 OMEN Gaming Hub와 바이트 단위로 대조해 제작, 확인.
    - 이후 소유자들이 자기 보드에서 체크리스트를 실행해 확인; 모든 모델과 보드 id는 [docs/laptops.md](docs/laptops.md).
4. **내 노트북 검증받기**
    - 5분: [체크리스트](docs/laptops.md#verifying-your-laptop)와 `tools\support\support-info.cmd` 실행 후, 생성된 파일로 **Verify my laptop** 이슈 등록.
    - 같은 보드 사용자 모두 펌웨어 추정이 아닌 실기기 검증 프로필을 받음.
5. **컨트롤 오동작**
    - 같은 파일과, 가능하면 모든 모드를 클릭한 세션의 OGH 자체 로그로 **New laptop support** 이슈 등록.
    - 로그 폴더: `%LOCALAPPDATA%\Packages\AD2F1837.OMENCommandCenter_v10z8vjag6ke6\LocalCache\Local\HPOMEN\`
    - 그 로그가 Transcend 14 프로필을 정확하게 만듦.

---

## OMEN 16(8D3F)과 명령줄

1. **Unleash와 튜닝**
    - 이 포크는 OMEN 16(보드 8D3F)용 OMEN Gaming Hub Unleash 모드와 튜닝 페이지 추가; 범위는 OGH 자체 슬라이더 범위.
    - 설정: PL1, PL2, PL4, IccMax, 표면, 배터리 PL1 제한, 로드 라인, P/E 코어 배수, 전압 오프셋(언더볼트만), GPU 코어, 메모리 클럭 오프셋, 전원별 주사율, 모드별 프로세서 부스트 모드.
    - 전력 게인: 모든 모드에서 +0 ~ +30 W.
    - IccMax, 코어 배수, 전압 오프셋은 PawnIO 드라이버 필요.
    - 최대 팬(BIOS `0x27`)은 펌웨어가 멈추므로 이 보드에서 거부; 곡선 최대값이 대신함.
    - 종료 시 시작 때 읽은 값으로 복원.
2. **게임 프로필**
    - 내장 게임 목록 또는 `GameExtra`의 게임 실행 중: 전용 모드, 곡선 기준, PL1, PL2 적용; 마지막 게임 종료 시 이전 값 복귀.
3. **ohmanctl**
    - 모든 설정을 스크립트에서 `ohmanctl`로 접근 가능: `status`, `get`, `set`, `mode`, `fan`, `apply`, `readback`, `keys`, `--json` 출력.
    - 종료 코드: 0 성공, 1 거부, 2 Ohman 미실행, 3 시간 초과.
    - 명령, 키별 범위, 8D3F 사실, 권장 게임 설정은 [docs/omen16-ogh-parity.md](docs/omen16-ogh-parity.md).

```bat
ohmanctl status
ohmanctl set CurveSource=max CurveHysteresisC=4
ohmanctl keys --json
```

---

## 동작 원리

1. **BIOS 메일박스**
    - HP는 BIOS 메일박스를 WMI 클래스 `hpqBIntM`으로 노출.
    - Ohman은 OGH와 같은 명령 사용: 성능 모드(`0x1A`), 최대 팬(`0x27`), 팬 레벨(`0x2E`), CPU+GPU 전력 예산(`0x29`), GPU 전력(`0x22`), 그래픽 모드(`0x52`), 키보드 조명(`0x20009`), 읽기 전용 조회.
    - OMEN 키는 WMI 이벤트(`hpqBEvnt`)로 도착.
    - 모든 바이트와 측정한 펌웨어 동작은 [docs/research.md](docs/research.md)에 기록; 안전하지 *않은* 동작과 이유 포함.
2. **팬 유지**
    - 펌웨어는 사용자 팬 상태를 약 120초 뒤 잊으므로 Ohman이 계속 갱신; 곡선 유지에 실행 상태가 필요한 이유.
    - 어떤 팬도 유지 못 하므로 1 ~ 1800 rpm 레벨은 쓰지 않음; 0은 꺼짐이고 HP 자체 표가 요구하므로 씀.
3. **열 보호**
    - 자체 10초 타이머로 동작; 선택한 모드와 무관하게 최대 팬 강제.
4. **임베디드 컨트롤러**
    - 선택 드라이버로 EC 레지스터 접근 가능: OmenMon, omen-fan과 같은 맵.
    - 컨트롤러가 자기 레지스터를 인식하기 전에는 아무것도 쓰지 않음: 제어 레지스터가 팬 제어 상태를 가짐, 온도가 CPU 자체 센서와 일치, 타코미터가 펌웨어와 일치.
    - 2025 OMEN MAX는 레지스터 위치가 달라 쓰면 EC 상태가 손상되므로 전혀 건드리지 않음.
    - 레지스터와 이유는 [docs/research.md](docs/research.md) §12.

---

## 코드로 노트북 추가

1. **프로필 항목**
    - 검증된 노트북은 [`src/hardware/Platform.cs`](src/hardware/Platform.cs)의 항목 하나.
    - 나머지는 기본값이 있거나 실행 시 펌웨어에서 읽음.
    - 근거가 다르다고 말하는 것만 덮어쓰고, 근거는 `Notes`에 기록.
    - 지원 이슈는 정확히 그 항목과 PR이 됨; [CONTRIBUTING.md](CONTRIBUTING.md) 참고.

```csharp
new PlatformProfile {
    Name = "HP OMEN 16 (2023, 16-wf0xxx)",
    Boards = new[] { "8BAA" },
    Notes  = "Verified 2026-09-10 against OGH 1101.x logs."
}
```

---

## 도구

1. **읽기 전용 점검**
    - `tools\support\support-info.cmd`: 지원 요청용 데이터.
    - `tools\support\verify.cmd`: 문서화된 펌웨어 조회 읽기 전용 점검, 키 이벤트 캡처.
    - `tools\test\lighttest.cmd`: 기기의 모든 조명 장치와 켜진 장치.
    - `tools\test\drivertest.cmd`: 드라이버 동작 여부와 이유, 드라이버 없이 읽은 값과 비교.
2. **능동 테스트**
    - `tools\test\powertest.ps1`: 전력 게인 슬라이더의 GPU 와트, 클럭 A/B 비교.
    - `tools\test\fantest.cmd`: 팬을 60초간 0으로 유지 후 자동 중단; 식은 유휴 상태에서 실행.
    - `tools\test\fanwatch.cmd`: 15분간 5초마다 팬 레벨을 쓰고 펌웨어 응답 기록; 게임 중 팬이 반응을 멈출 때용.
    - `tools\test\modetest.cmd`: 알려진 모든 모드 바이트를 보내고 팬 관찰; 모드가 효과 없는 노트북용.
3. **명령줄 프로그램**
    - `tools\omenprobe.exe`: BIOS 원시 호출 CLI.
    - `tools\ohmanctl.exe`: 실행 중 Ohman 명령줄: status, get, set, mode, fan, apply, readback, keys; [docs/omen16-ogh-parity.md](docs/omen16-ogh-parity.md) 참고.

---

## 구조

1. **소스 트리**
    - 폴더, 파일 역할 전체: [ARCHITECTURE-ko.md](ARCHITECTURE-ko.md).
2. **릴리스**
    - `v*` 태그 푸시 시 Windows 러너에서 빌드하고 바이너리를 릴리스에 첨부.

---

## 예정

1. **계획**
    - **내장 스트레스 테스트**
    - **FPS 오버레이**
2. **피드백**
    - 아이디어, 이슈 환영.

---

## 위험

1. **펌웨어 명령**
    - 충분히 테스트했지만 여전히 노트북 펌웨어로 명령을 보냄.
    - 사용 책임은 사용자에게 있음.

---

## 고지

1. **AI 보조**
    - 노트북 모델과 매뉴얼 심층 조사에 Fable 5.1을 사용해 폭넓은 기기 지원을 추가.
    - 코드 작성도 보조.
    - 코드는 독립 검증과 보안 검토를 거침; 직접 검토하고 개선점을 제안해도 됨.

---

## 라이선스

1. **조건**
    - 코드: GPL-3.0-or-later, [LICENSE.md](LICENSE.md).
    - 글꼴: OFL 1.1, [assets/fonts/OFL.txt](assets/fonts/OFL.txt).
    - exe 내장 PawnIO 모듈: LGPL-2.1(`third_party\PawnIO.Modules`, 원저자의 미수정 서명 바이너리).
2. **상표**
    - OMEN은 HP Inc.의 상표. 이 프로젝트는 HP와 무관.

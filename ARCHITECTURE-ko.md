# 아키텍처

## 소스 트리

```markdown
ohman-v2/
├── src/ : 공유 C# 소스; Windows는 .cmd/build.cmd, Linux는 linux/Core.props로 빌드
│   ├── Program.cs : Windows 진입점, 명령줄 스위치
│   ├── core/
│   │   ├── App.cs : 모든 플랫폼 공통 앱 이름
│   │   ├── Meta.cs : 모든 바이너리가 담는 버전 번호, 게시자 문자열
│   │   ├── Engine.cs : 설정, 적용 로직, keep-alive 하트비트, 열 보호, OMEN 키 감시, OGH 인수
│   │   ├── Choice.cs : 다중 선택 컨트롤 순서, 모든 프런트엔드 공유
│   │   ├── Hotkeys.cs : 전역 단축키 데이터: 동작, 기본 바인딩
│   │   ├── Scenario.cs : 시뮬레이션 하드웨어 위 스크립트 실행, parity 테스트용 엔진 호출 기록
│   │   └── Update.cs : 프로젝트 최신 GitHub 릴리스 업데이트 확인
│   ├── hardware/
│   │   ├── Platform.cs : 플랫폼 프로필, 유일한 모델별 파일
│   │   ├── Hardware.cs : WMI/BIOS 메일박스 계층, 시뮬레이션 하드웨어
│   │   ├── Ec.cs : 드라이버 경유 임베디드 컨트롤러: 핸드셰이크, 세대별 레지스터 맵, 팬 유지
│   │   ├── Cpu.cs : 드라이버 경유 CPU 레지스터: 다이 온도, 전력 제한, 스로틀 사유
│   │   ├── Sensors.cs : BIOS 불필요 센서: ACPI 열 영역, CPU 부하, nvidia-smi
│   │   └── PowerClip.cs : 8D3F 표면, 배터리 제한 기반 OGH Unleash PL1 클립
│   ├── lighting/
│   │   ├── Lighting.cs : 키보드 조명(0x20009), Windows 동적 조명 인계
│   │   ├── Hid.cs : OS별 raw HID 위 HID LampArray 인터페이스
│   │   ├── McuKeyboard.cs : HP Primax 키보드 키별 조명
│   │   └── Keyboard.cs : 모든 플랫폼 공유 키보드 배열
│   ├── bench/
│   │   └── Bench.cs : 모든 시스템 공유 벤치마크 실행: 예열, FPS, 하위 프레임, 끊김
│   ├── ui/ : WPF 창, Windows 전용
│   │   ├── Ui.xaml : 창 레이아웃, 리소스로 내장
│   │   ├── Ui.cs : 메인 창: 레일, 페이지, 트레이, 단축키, 화면 플래시
│   │   ├── BenchUi.cs : 벤치마크 페이지, 게임 내 알약, 공유 카드
│   │   ├── Controls.cs : 페이지 구성 소형 컨트롤
│   │   ├── Curve.cs : 팬 곡선 그래프
│   │   ├── KeyboardView.cs : Home, Keyboard 페이지 키보드 그림
│   │   ├── Theme.cs : 팔레트, 내장 글꼴, 애니메이션 곡선
│   │   └── Lang.cs : GUI 언어, 영어 원문과 한국어 조회
│   ├── win/ : OS별 클래스의 Windows 쪽
│   │   ├── AppPaths.cs : exe 옆 파일 위치
│   │   ├── Bench.cs : PresentMon 프레임 수집
│   │   ├── BiosEvents.cs : 펌웨어 이벤트: OMEN 키, 백라이트 키, AC 변경
│   │   ├── CommandPipe.cs : ohmanctl, Ohman.exe --cmd 뒤 명령 파이프
│   │   ├── Display.cs : 패널 주사율, 화면 끄기
│   │   ├── Dmi.cs : WMI 경유 SMBIOS 식별
│   │   ├── Driver.cs : PawnIO 드라이버: 찾기, 설치, 열기, 서명 모듈 적재, 호출
│   │   ├── EcLock.cs : 모든 EC 도구 공유 잠금
│   │   ├── Games.cs : 게임 프로필용 게임 감지
│   │   ├── GpuOc.cs : NVAPI 경유 NVIDIA 클럭 오프셋
│   │   ├── Hid.cs : hid.dll, setupapi.dll 경유 raw HID
│   │   ├── Host.cs : 공유 엔진이 묻는 OS 기능
│   │   ├── KeyNames.cs : 단축키 키 이름, WPF 키 이벤트
│   │   ├── Mailbox.cs : root\wmi:hpqBIntM 경유 메일박스 호출
│   │   ├── Power.cs : 배터리 또는 AC
│   │   ├── PowerCfg.cs : powercfg 경유 프로세서 부스트 모드, Windows 게임 모드
│   │   ├── Sensors.cs : ACPI 열 영역, CPU 부하
│   │   ├── Support.cs : 지원 보고서
│   │   ├── Update.cs : 릴리스 바이너리 다운로드, 교체
│   │   └── WinLighting.cs : Windows 동적 조명 제어
│   └── linux/ : 같은 클래스의 Linux 쪽, Autostart, Helper, HpWmi, KernelModule, MangoHud, Msr, Native 추가
├── tools/
│   ├── ohmanctl/ohmanctl.cs : 실행 중 Ohman 명령줄 클라이언트
│   ├── omenprobe/omenprobe.cs : hpqBIntM BIOS 원시 호출 CLI
│   ├── check/ : 보고된 보드용 check-*.ps1 일회성 진단
│   ├── test/ : 드라이버, 팬, fanwatch, 조명, 모드, 전력 테스트, .ps1 옆 .cmd 실행기
│   └── support/ : support-info.cmd/.ps1 보고서, verify.cmd 읽기 전용 BIOS 조회
├── linux/
│   ├── Core.props : 모든 Linux 프로젝트 공유 src/ 컴파일 목록
│   ├── Directory.Build.props : 빌드 출력 linux/.build 아래
│   ├── app/ : WPF 창의 Avalonia 이식
│   ├── helper/ : ohman-helper, Linux에서 root 쪽
│   ├── probe/ : ohman-probe, 엔진, 벤치마크 터미널 확인
│   ├── driver/ : ohman-wmi 패스스루 커널 모듈, DKMS 설정
│   ├── packaging/ : udev, systemd, sysusers, 데스크톱 항목, AUR, publish, get 스크립트
│   ├── test/ : parity, Windows 기준선 스크립트, 가짜 MangoHud
│   ├── tools/ : helper 점검 스크립트
│   ├── app-ui-test/ : 실제 창 상호작용 테스트
│   ├── app-controls-test/ : 이식 컨트롤 하네스
│   ├── app-bench-test/ : 이식 벤치마크 페이지 하네스
│   ├── install.sh : 설치 스크립트
│   └── uninstall.sh : 제거 스크립트
├── assets/
│   ├── manifest/ : app.manifest(관리자), app.demo.manifest(preview 빌드)
│   ├── fonts/ : exe 내장 IBM Plex, OFL.txt 라이선스
│   ├── brand/ : 로고 마크 원본
│   └── icon/ : 빌드가 생성하는 app.ico, git 제외
├── docs/ : GitHub Pages 사이트(index.html, llms.txt, 이미지), 참고 문서
│   ├── research.md : 펌웨어 명령, 측정 동작, EC 레지스터
│   ├── laptops.md : 지원 모델, 보드 id, 검증 체크리스트
│   ├── linux.md : Linux 설치, 사용
│   ├── benchmark.md : 벤치마크 측정 방식
│   └── omen16-ogh-parity.md : OMEN 16(8D3F) Unleash, 튜닝, ohmanctl 참고
├── third_party/
│   ├── PawnIO.Modules/ : exe 내장 서명 PawnIO 모듈(LGPL-2.1)
│   └── CapFrameX/ : games.txt, exe 이름 → 게임 이름, exe 내장(MIT)
├── .cmd/
│   └── build.cmd : .NET Framework csc Windows 빌드: Ohman.exe, .preview\Ohman.exe, tools\omenprobe.exe, tools\ohmanctl.exe
├── .github/ : 이슈 템플릿, PR 템플릿, 릴리스, Linux 워크플로
├── README.md : 영어 개요
├── README-ko.md : 한국어 개요
├── ARCHITECTURE.md : 영어 소스 트리
├── ARCHITECTURE-ko.md : 이 소스 트리
├── CONTRIBUTING.md : 노트북 프로필, 공유 코드 규칙, parity 점검
└── LICENSE.md : GPL-3.0 전문
```

---

## 빌드 산출물

1. **Windows**
    - `.cmd\build.cmd`가 `Ohman.exe`, `.preview\Ohman.exe`, `tools\omenprobe.exe`, `tools\ohmanctl.exe`, `assets\icon\app.ico` 생성; 모두 git 제외.
2. **런타임 파일**
    - `ohman.state`, `ohman.log`, `bench\runs`는 실행 파일 옆; 모두 git 제외.

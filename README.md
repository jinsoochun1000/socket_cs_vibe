# socket_cs_vibe — C# TCP 소켓 통신 학습 저장소

![v2_argon WinForms 실습 워크벤치: 서버·클라이언트 패널과 실시간 패킷 인스펙터](v2_argon/screenshot/스크린샷%202026-12-04%20195826.png)

*v2_argon `TcpSocketTutorial.Gui`: 한 창에서 서버(좌)와 클라이언트(우)를 함께 제어하고, 하단 인스펙터에서 송수신 바이트를 Hex로 확인합니다.*

![v2_argon 콘솔 튜토리얼 메뉴: Step 1~4와 자동 시연](v2_argon/screenshot/스크린샷%202026-12-04%20195548.png)

*v2_argon `TcpSocketTutorial.Console`: Step 1~4 실습을 메뉴에서 고르거나 전체 자동 시연을 실행합니다.*

C#으로 TCP 소켓 통신을 단계별로 익히기 위한 예제 모음입니다. 구현 세대가 다른 두 폴더로 나뉩니다.

| 폴더 | 한 줄 요약 | 런타임 | 소켓 방식 |
| --- | --- | --- | --- |
| [`v1/`](v1/) | 동기(블로킹) `Socket` 에코 서버·클라이언트 콘솔 예제 (rev1 / rev2) | .NET Framework 4.7.2 | `Socket.Accept/Receive/Send`, 연결당 스레드 |
| [`v2_argon/`](v2_argon/) | 비동기 서버·클라이언트 라이브러리 + 콘솔·WinForms 실습 도구 (Step 1~4) | .NET 8 | `TcpListener`/`TcpClient` + `async/await`, 길이 접두 프레이밍 |

**새로 작업한다면 `v2_argon`을 기준으로 삼으세요.** `v1`은 블로킹 소켓의 기본 흐름과 흔한 실수(부분 송신, 종료 처리 등)를 rev1과 rev2로 비교해 보는 용도로 남아 있습니다.

---

## 1. 저장소 구조

```
socket_cs_vibe/
├── README.md                          ← 이 문서 (저장소 전체 개발자 가이드)
├── .gitignore                         bin/obj, .vs, *.user, NuGet 산출물 등 제외
│
├── v1/                                [1세대] .NET Framework 4.7.2 동기 소켓
│   ├── README.md                      v1 상세 개발자 가이드
│   ├── socket_server_console/         rev1 에코 서버      (ConsoleServer.sln)
│   ├── socket_server_console_rev2/    rev2 에코 서버      (ConsoleServer.sln)
│   ├── socket_client_console/         rev1 콘솔 클라이언트 (ConsoleClient.sln)
│   └── socket_client_console_rev2/    rev2 콘솔 클라이언트 (ConsoleClient.sln)
│
└── v2_argon/                          [2세대] .NET 8 비동기 소켓 튜토리얼 솔루션
    ├── TcpSocketTutorial.sln / .slnx  솔루션 (프로젝트 3개)
    ├── README.md                      커리큘럼·실행 요약
    ├── 분석결과_261101.md             상세 분석 보고서
    ├── TcpSocketTutorial.Core/        통신 엔진 클래스 라이브러리 (net8.0)
    │   ├── RawSocketDemo.cs           Step 1  로우레벨 Socket 수명주기
    │   ├── TutorialTcpServer.cs       Step 2·3 비동기 멀티 클라이언트 서버
    │   ├── TutorialTcpClient.cs       Step 2·4 비동기 클라이언트
    │   └── PacketFraming.cs           Step 4  4바이트 길이 헤더 프레이밍 + Hex 덤프
    ├── TcpSocketTutorial.Console/     콘솔 메뉴 / 자동 시연 (net8.0, Exe)
    │   └── Program.cs
    └── TcpSocketTutorial.Gui/         WinForms 실습 워크벤치 (net8.0-windows, WinExe)
        ├── Program.cs
        ├── Form1.cs                   UI를 코드로 구성 (디자이너 미사용)
        └── Form1.Designer.cs          빈 기본 템플릿
```

---

## 2. 개발 환경

| 대상 | 필요 항목 |
| --- | --- |
| 공통 | Windows, Git |
| `v2_argon` | .NET 8 이상 SDK, .NET 8 런타임(`Microsoft.NETCore.App` + GUI용 `Microsoft.WindowsDesktop.App`) |
| `v1` | .NET Framework 4.7.2 Developer Pack. Visual Studio 2022(".NET 데스크톱 개발") 또는 `dotnet msbuild` |
| IDE | Visual Studio 2022 권장. `.slnx`를 열려면 VS 2022 17.13 이상 또는 최신 .NET SDK가 필요하고, 이전 버전에서는 `.sln`을 사용합니다. VS Code는 C# Dev Kit 확장으로 사용 가능 |

외부 NuGet 패키지는 두 세대 모두 사용하지 않습니다(BCL만 사용).

---

## 3. 빌드와 실행

### 3.1 v2_argon (권장)

```bash
cd v2_argon

# 빌드 (경고 0, 오류 0 확인됨)
dotnet build TcpSocketTutorial.sln

# 콘솔: 대화형 메뉴
dotnet run --project TcpSocketTutorial.Console

# 콘솔: Step 1~4 무인 자동 시연 (동작 확인용으로 가장 빠름)
dotnet run --project TcpSocketTutorial.Console -- --auto-demo

# WinForms 워크벤치
dotnet run --project TcpSocketTutorial.Gui
```

Visual Studio에서는 `TcpSocketTutorial.sln`을 열고 `TcpSocketTutorial.Gui` 또는 `TcpSocketTutorial.Console`을 시작 프로젝트로 지정한 뒤 F5로 실행합니다.

### 3.2 v1

각 폴더가 독립 솔루션입니다. 서버를 먼저 띄우고 클라이언트를 실행합니다.

```bash
cd v1
dotnet msbuild socket_server_console_rev2/ConsoleServer.sln -p:Configuration=Debug
dotnet msbuild socket_client_console_rev2/ConsoleClient.sln -p:Configuration=Debug

socket_server_console_rev2/bin/Debug/ConsoleServer.exe      # 터미널 1 (Ctrl+C로 종료)
socket_client_console_rev2/bin/Debug/ConsoleClient.exe      # 터미널 2 (Q 입력으로 종료)
```

자세한 내용은 [v1/README.md](v1/README.md)에 있습니다.

### 3.3 포트 사용표

여러 예제를 동시에 띄울 때 충돌을 피하려면 아래 표를 참고하세요. 모두 루프백(`127.0.0.1`) 기준입니다.

| 실행 대상 | 포트 |
| --- | --- |
| v1 서버 / 클라이언트 | `7000` (서버는 `0.0.0.0` 바인드) |
| v2 GUI 서버·클라이언트 기본값 | `9000` (화면에서 변경 가능) |
| v2 GUI의 "Step 1 Raw Socket 시연" | GUI 서버 포트 + 1 (기본 `9001`) |
| v2 콘솔 메뉴 `[1]` / `[2]` / `[3]` | `9050` / `9051` / `9052` |
| v2 콘솔 메뉴 `[4]` 전체 시연 | `9060` ~ `9062` |
| v2 콘솔 `--auto-demo` | `9050` ~ `9052` |

---

## 4. v2_argon 아키텍처

### 4.1 프로젝트 의존 관계

```mermaid
flowchart LR
    GUI["TcpSocketTutorial.Gui<br/>WinForms (net8.0-windows)"] --> CORE
    CLI["TcpSocketTutorial.Console<br/>콘솔 (net8.0)"] --> CORE
    subgraph CORE["TcpSocketTutorial.Core (net8.0 Library)"]
        RAW[RawSocketDemo]
        SRV[TutorialTcpServer] --> FRM[PacketFraming]
        CLT[TutorialTcpClient] --> FRM
        RAW --> FRM
    end
```

`Core`는 UI를 알지 못하고 **이벤트로만** 바깥에 상태를 알립니다. Console과 Gui는 같은 엔진을 쓰는 프론트엔드일 뿐이므로, 통신 로직을 고칠 때는 `Core`만 수정하면 됩니다.

### 4.2 Core 공개 API

**`TutorialTcpServer`** (`IAsyncDisposable`)

| 멤버 | 설명 |
| --- | --- |
| `Start(IPAddress, int port)` | `TcpListener` 시작 후 백그라운드 Accept 루프 실행. 이미 실행 중이면 `InvalidOperationException` |
| `StopAsync()` | 취소 토큰 발행, 리스너 중지, 모든 클라이언트 `Close` |
| `SendToClientAsync(clientId, message)` | 특정 클라이언트에 1:1 전송. `clientId`는 `RemoteEndPoint` 문자열(예: `127.0.0.1:63589`) |
| `BroadcastAsync(message)` | 접속자 전원에게 `Task.WhenAll`로 병렬 전송 |
| `UseLengthPrefixFraming` | `true`(기본): 4바이트 길이 헤더 사용 / `false`: Raw 스트림 |
| `AutoEcho` | `true`(기본): 받은 메시지를 `[Server Echo] ...`로 회신 |
| `ConnectedClientIds`, `IsRunning` | 상태 조회 |
| `OnLog`, `OnPacketTransferred`, `OnClientListChanged` | 이벤트 (백그라운드 스레드에서 발생) |

**`TutorialTcpClient`** (`IAsyncDisposable`)

| 멤버 | 설명 |
| --- | --- |
| `ConnectAsync(host, port)` | 연결 후 백그라운드 수신 루프 시작 |
| `SendAsync(message)` | 프레이밍 설정에 맞춰 인코딩 후 `WriteAsync` + `FlushAsync` |
| `DisconnectAsync()` | 취소 후 `Close` |
| `UseLengthPrefixFraming`, `IsConnected`, `LocalEndPoint` | 설정과 상태 |
| `OnLog`, `OnPacketTransferred`, `OnConnectionStateChanged` | 이벤트 |

**`PacketFraming`** (static)

| 멤버 | 설명 |
| --- | --- |
| `EncodeMessage(string)` | `[Int32 BE 길이][UTF-8 페이로드]` 바이트 배열 생성 |
| `ReadExactlyAsync(stream, n)` | 정확히 `n`바이트가 모일 때까지 반복해서 읽음. 상대가 종료하면 `null` |
| `ReadFramedMessageAsync(stream)` | 헤더 4바이트 → 길이 검증(0 ~ `MaxPacketSize` 10MB) → 페이로드 읽기. `(Message, RawPacket)` 반환 |
| `ToHexViewerString(bytes, max=64)` | `00 00 00 05 48 65 6C 6C 6F \| ....Hello` 형식의 덤프 |

**`SocketPacketEventArgs`** (record): `Direction`("TX"/"RX"), `RemoteEndPoint`, `Message`, `RawBytes`, `IsFramed`

**`RawSocketDemo.RunEchoDemoAsync(port, log)`**: 한 프로세스 안에서 Socket 생성 → Bind → Listen → Accept/Connect → Send → Receive → Echo → Shutdown 전 과정을 로그로 보여 줍니다.

### 4.3 와이어 프로토콜 (프레이밍 ON)

```
 0               4                                   4+N
 +---------------+-----------------------------------+
 | Length N      | Payload (UTF-8)                   |
 | Int32 Big-End |                                   |
 +---------------+-----------------------------------+
 예) "Hello" → 00 00 00 05 48 65 6C 6C 6F
```

서버와 클라이언트의 `UseLengthPrefixFraming` 값이 **반드시 같아야** 합니다. 한쪽만 켜면 Raw 텍스트의 앞 4바이트를 길이로 해석해 `InvalidDataException`(길이 초과)이 나거나 엉뚱한 길이만큼 기다리게 됩니다. GUI는 두 체크박스를 서로 동기화해 이를 막고 있습니다.

### 4.4 수신 루프와 종료 처리

서버의 `HandleClientAsync`와 클라이언트의 `ReceiveLoopAsync`는 같은 구조입니다.

```
while (!취소 && 연결됨)
    프레이밍 ON  → ReadFramedMessageAsync  (null이면 상대 종료 → break)
    프레이밍 OFF → ReadAsync(4096B 버퍼)    (0이면 상대 종료 → break)
    → OnLog / OnPacketTransferred 발생
    → (서버, AutoEcho) SendToClientAsync
catch OperationCanceledException → 정상 종료 (Stop/Disconnect)
catch IOException                → 상대가 강제로 연결을 끊음
finally                          → 세션 제거 / 연결 상태 false 알림
```

### 4.5 프론트엔드

**Console** (`Program.cs`, top-level statements): 시작 시 콘솔 입출력 인코딩을 UTF-8로 맞춥니다.

| 메뉴 | 내용 |
| --- | --- |
| `[1]` | Step 1 `RawSocketDemo` |
| `[2]` | Step 2·3 대화형 실습. 일반 입력은 클라이언트 → 서버 전송(자동 에코), `/b 메시지`는 서버 브로드캐스트, `/q`는 종료 |
| `[3]` | Step 4 프레이밍 연속 5패킷 전송과 Wire Hex 출력 |
| `[4]` / `--auto-demo` | Step 1 → 클라이언트 2개 접속·에코·브로드캐스트 → Step 4를 차례로 실행 |
| `0`, `q`, `exit` | 종료 |

**Gui** (`Form1.cs`): 화면 전체를 `BuildTutorialDashboardUi()`에서 코드로 구성합니다(`TableLayoutPanel` 3행). `Form1.Designer.cs`는 빈 템플릿이므로 **VS 디자이너로 편집하지 말고 코드에서 수정**하세요.

| 영역 | 기능 |
| --- | --- |
| 상단 헤더 | Step 1 Raw Socket 자동 시연 버튼 |
| `[1] TCP Server` | Bind IP/Port, 시작/중지, 프레이밍·자동 에코 체크, 접속자 목록, 선택 전송·브로드캐스트, 서버 로그 |
| `[2] TCP Client` | 서버 IP/Port, 접속/해제, 프레이밍 체크(서버와 동기화), 5패킷 연속 전송 실험, Enter 전송, 클라이언트 로그 |
| `[3] 패킷 인스펙터` | `DataGridView`에 시간·구분·EndPoint·프레이밍·크기·메시지·Hex 기록 |

Core 이벤트는 백그라운드 스레드에서 오므로 UI 갱신은 반드시 `InvokeUI()`(`InvokeRequired` → `BeginInvoke`)를 거칩니다. 새 이벤트 핸들러를 추가할 때도 같은 헬퍼를 사용하세요.

**프레이밍 비교 실험**: GUI에서 프레이밍을 끄고 "연속 5개 패킷 고속 전송"을 누르면 `BurstPacket #1BurstPacket #2...`처럼 여러 메시지가 한 번의 `ReadAsync`로 뭉쳐 들어오는 것(Sticky Packet)을 인스펙터에서 볼 수 있습니다. 프레이밍을 켜면 5개 행으로 정확히 분리됩니다.

---

## 5. v1 → v2 무엇이 달라졌나

| 관점 | v1 (rev2 기준) | v2_argon |
| --- | --- | --- |
| 런타임 / 프로젝트 | .NET Framework 4.7.2, 레거시 csproj, 프로젝트별 솔루션 | .NET 8, SDK 스타일 csproj, 단일 솔루션 3개 프로젝트 |
| I/O 모델 | 블로킹 호출 + 연결당 `Thread` | `async/await` + `CancellationToken`, 연결당 `Task` |
| API 수준 | `Socket` 직접 사용 | `TcpListener`/`TcpClient`/`NetworkStream` (Step 1만 `Socket`) |
| 메시지 경계 | 없음 (한 번 `Receive` = 한 메시지라고 가정) | 4바이트 길이 헤더 프레이밍 (끄고 비교 가능) |
| 서버 기능 | 에코 | 에코 ON/OFF, 1:1 전송, 브로드캐스트, 접속자 목록 |
| 구조 | `Program.cs` 하나에 모든 로직 | 엔진(Core)과 UI(Console/Gui) 분리, 이벤트 기반 |
| 관찰 도구 | 콘솔 로그 | Hex 덤프, GUI 패킷 인스펙터 |
| 종료 | Ctrl+C 처리, 스레드 `Join` | `StopAsync`/`DisconnectAsync`, `IAsyncDisposable` |

---

## 6. 알려진 제약과 주의 사항 (v2_argon)

코드를 읽고 실행해 보며 확인한 사항입니다. 튜토리얼 동작에는 지장이 없지만 기능을 확장하거나 실제 서비스에 가져다 쓸 때 먼저 손봐야 할 부분입니다.

1. **동시 쓰기 보호 없음**: `SendToClientAsync`는 쓰기 잠금 없이 `NetworkStream.WriteAsync`를 호출합니다. 자동 에코(수신 루프)와 브로드캐스트(UI)가 같은 클라이언트에 동시에 쓰면 프레임 바이트가 섞일 수 있습니다. 확장할 때는 클라이언트별 `SemaphoreSlim(1,1)`이나 송신 큐(`Channel<T>`)를 두세요.
2. **연결 중 프레이밍 전환**: `UseLengthPrefixFraming`은 루프가 다음 메시지를 읽을 때마다 다시 확인합니다. 이미 `Read`에서 대기 중인 루프는 이전 모드로 한 번 더 읽고, 상대는 새 모드로 보내므로 스트림이 어긋날 수 있습니다. 모드를 바꾼 뒤에는 다시 접속하는 것이 안전합니다. 서버 설정은 모든 접속자에 한꺼번에 적용됩니다.
3. **`StopAsync`가 작업 완료를 기다리지 않음**: 취소와 `Close`만 하고 Accept 루프와 클라이언트 처리 Task의 종료는 기다리지 않습니다(`await Task.CompletedTask`). 종료 직후 같은 포트로 다시 `Start`하는 코드를 짤 때 주의하세요.
4. **`TcpClient` 재연결 시 자원**: `ConnectAsync`가 매번 새 `CancellationTokenSource`를 만들지만 이전 것을 `Dispose`하지 않습니다. 연결·해제를 반복하는 기능을 넣는다면 정리 코드를 추가하세요.
5. **IPv6 매핑 주소 표기**: `new TcpClient()`가 듀얼 모드 소켓을 만들기 때문에 클라이언트 로그에는 `[::ffff:127.0.0.1]:9051`처럼 찍힙니다. 정상 동작입니다.
6. **Raw 모드 한계**: 프레이밍 OFF에서는 4096바이트 단위로 읽어 그대로 UTF-8 디코딩하므로, 멀티바이트 문자가 경계에 걸치면 깨져 보일 수 있습니다(의도된 비교 실험용 동작).
7. **`RawSocketDemo`**: 루프백에서 한 번의 `ReceiveAsync`로 전체 메시지를 받는다고 가정합니다(1024바이트 버퍼). 학습용으로만 쓰세요.
8. **보안**: 인증·암호화(TLS)가 없습니다. `MaxPacketSize`(10MB) 검사 외에는 입력 검증이 없으므로 신뢰할 수 없는 네트워크에 노출하지 마세요. GUI 서버의 기본 바인드 주소는 `127.0.0.1`입니다.

v1의 제약(메시지 경계 없음, 빈 줄 입력 시 클라이언트가 멈춘 것처럼 보임, 하드코딩된 주소 등)은 [v1/README.md 7장](v1/README.md)을 참고하세요.

---

## 7. 개발 가이드

### 7.1 어디를 고치면 되나

| 하고 싶은 일 | 수정 위치 |
| --- | --- |
| 프로토콜 변경 (헤더에 타입 필드 추가 등) | `Core/PacketFraming.cs`의 `EncodeMessage`와 `ReadFramedMessageAsync`를 함께 수정 |
| 서버 동작 (명령 처리, 라우팅, 인증) | `Core/TutorialTcpServer.cs`의 `HandleClientAsync` |
| 클라이언트 수신 처리 | `Core/TutorialTcpClient.cs`의 `ReceiveLoopAsync` |
| 새 실습 시나리오 (콘솔) | `Console/Program.cs`에 `static async Task RunXxxAsync(int port)`를 추가하고 메뉴·`RunAllAutomatedTutorialsAsync`에 연결 |
| GUI 컨트롤 추가 | `Gui/Form1.cs`의 `Create...Group()`에서 생성하고 `BindEvents()`에서 연결 |

### 7.2 코딩 규칙

- `Core`에는 UI 코드(`Console.*`, WinForms)를 넣지 않습니다. 바깥에 알릴 일은 이벤트로 노출합니다.
- 비동기 메서드는 `CancellationToken`을 받고, 수신 루프에서는 `OperationCanceledException`을 정상 종료로 처리합니다.
- 스트림에서는 "요청한 만큼 읽힌다"고 가정하지 말고 `ReadExactlyAsync`처럼 누적해서 읽습니다.
- 바이트 순서가 드러나는 값은 `BinaryPrimitives`의 Big-Endian 메서드로 씁니다.
- 프로젝트는 `Nullable`과 `ImplicitUsings`가 켜져 있으므로 새 코드에서 nullable 경고를 남기지 않습니다.
- 로그·주석은 기존처럼 한국어로 쓰고, 학습 단계 표기(`[Step N]`)를 유지합니다.

### 7.3 검증

자동 테스트 프로젝트는 없습니다. 변경 후 최소한 아래를 확인하세요.

```bash
cd v2_argon
dotnet build TcpSocketTutorial.sln            # 경고 0 / 오류 0
dotnet run --project TcpSocketTutorial.Console -- --auto-demo
# 마지막 줄이 ">>> [전체 시연 완료] ..." 이고 Step 4에서 Packet #1~#5가 각각 분리되어 출력되는지 확인
```

GUI를 바꿨다면 수동으로 확인합니다.

| 시나리오 | 기대 결과 |
| --- | --- |
| 서버 시작 → 클라이언트 접속 → 메시지 전송 | 인스펙터에 Client TX → Server RX → Server TX(Echo) → Client RX 4행 |
| 프레이밍 ON + 5패킷 연속 전송 | Server RX가 5행으로 분리 |
| 프레이밍 OFF + 5패킷 연속 전송 | Server RX가 1~몇 행으로 뭉침 |
| 접속자 선택 후 선택 전송 / 브로드캐스트 | 해당 클라이언트(들)에만 RX 기록 |
| 서버 중지 (클라이언트 접속 중) | 클라이언트 상태가 "미연결"로 바뀌고 오류 대화상자가 뜨지 않음 |
| 서버 없이 접속 | "연결 실패" 안내 대화상자 |

`v1`을 수정했다면 [v1/README.md 8장](v1/README.md)의 체크리스트와 수동 테스트표를 따릅니다.

자동 테스트를 추가한다면 `PacketFraming`이 가장 쉬운 대상입니다. `MemoryStream`이나 일부러 조각내어 읽게 만든 `Stream`으로 인코딩·디코딩이 왕복되는지, 길이 검증(음수, 10MB 초과)이 동작하는지 xUnit 프로젝트에서 검증할 수 있습니다.

### 7.4 커밋 시 주의

- `bin/`, `obj/`, `.vs/`, `*.user`(예: `TcpSocketTutorial.Gui.csproj.user`)는 `.gitignore`로 제외됩니다. 강제로 추가하지 마세요.
- `v2_argon/README.md`와 `분석결과_261101.md`의 링크는 이전 위치의 로컬 절대 경로(`file:///c:/Users/.../sandbox/tcpip_socket_argon/...`)를 가리켜 현재 저장소에서는 열리지 않습니다. 또 PC 사용자 이름이 문서에 노출됩니다. 공유 전에 `TcpSocketTutorial.Core/PacketFraming.cs` 같은 상대 경로로 바꾸는 것을 권장합니다.

---

## 8. 참고 문서

- [v1/README.md](v1/README.md): v1 전체 가이드 (rev1 → rev2 변경점, 제약, 체크리스트)
- [v2_argon/README.md](v2_argon/README.md): Step 1~4 커리큘럼과 실행 요약
- [v2_argon/분석결과_261101.md](v2_argon/분석결과_261101.md): v2 클래스와 메서드별 상세 분석
- [System.Net.Sockets (Microsoft Learn)](https://learn.microsoft.com/dotnet/api/system.net.sockets)

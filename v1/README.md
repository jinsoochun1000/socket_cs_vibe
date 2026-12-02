# socket_cs_vibe — C# 동기 TCP 소켓 에코 예제

`System.Net.Sockets.Socket`의 동기(블로킹) API로 만든 TCP **에코 서버**와 **콘솔 클라이언트** 예제 모음입니다. 소켓 생성 → 바인드/연결 → 송수신 → 종료의 기본 흐름을 단계 주석 `(1)~(7)`로 따라가며 볼 수 있습니다.

같은 예제가 두 버전으로 들어 있습니다.

- **rev1** (`socket_server_console`, `socket_client_console`): 흐름을 보여 주는 최소 구현입니다.
- **rev2** (`*_rev2`): rev1의 단계 구성은 유지하고, 실제로 문제가 되는 종료·부분 송신·예외 처리를 고친 버전입니다.

새로 작업할 때는 **rev2를 기준으로** 삼고, rev1은 비교용으로 보시면 됩니다.

---

## 1. 저장소 구성

```
socket_cs_vibe/
├── README.md                        ← 이 문서 (개발자 가이드)
├── .gitignore                       bin/obj, .vs, NuGet 등 제외
├── .vscode/settings.json            C# 확장 사용 설정
├── socket_server_console/           [rev1] 에코 서버
│   ├── ConsoleServer.sln / .csproj
│   ├── Program.cs
│   └── README.md
├── socket_server_console_rev2/      [rev2] 에코 서버 (수정판)
│   ├── ConsoleServer.sln / .csproj
│   ├── Program.cs
│   ├── README.md                    동작 설명
│   └── README_rev2.md               rev1 대비 수정 계획·근거
├── socket_client_console/           [rev1] 콘솔 클라이언트
│   ├── ConsoleClient.sln / .csproj
│   ├── Program.cs
│   └── readme.md
└── socket_client_console_rev2/      [rev2] 콘솔 클라이언트 (수정판)
    ├── ConsoleClient.sln / .csproj
    ├── Program.cs
    ├── readme.md                    동작 설명
    └── README_rev2.md               rev1 대비 수정 계획·근거
```

각 폴더는 독립된 솔루션(프로젝트 1개)입니다. 저장소 루트에 통합 솔루션은 없습니다.

| 폴더 | 솔루션 | 어셈블리 / 네임스페이스 | 역할 |
| --- | --- | --- | --- |
| `socket_server_console` | `ConsoleServer.sln` | `ConsoleServer` | rev1 서버 |
| `socket_server_console_rev2` | `ConsoleServer.sln` | `ConsoleServer` | rev2 서버 |
| `socket_client_console` | `ConsoleClient.sln` | `ConsoleClient` | rev1 클라이언트 |
| `socket_client_console_rev2` | `ConsoleClient.sln` | `ConsoleClient` | rev2 클라이언트 |

> rev1과 rev2는 어셈블리 이름과 `ProjectGuid`가 같습니다. 두 버전을 한 솔루션에 함께 넣으려면 GUID와 어셈블리 이름부터 바꿔야 합니다.

### 공통 기술 사양

| 항목 | 값 |
| --- | --- |
| 언어 / 런타임 | C#, .NET Framework 4.7.2 (`App.config`의 `supportedRuntime`) |
| 프로젝트 형식 | 레거시(비 SDK) `.csproj`, `OutputType=Exe` |
| 솔루션 | Visual Studio 2022 (VisualStudioVersion 17.x, Format 12.00) |
| 구성 / 플랫폼 | Debug, Release / Any CPU |
| 외부 패키지 | 없음 (BCL만 사용) |
| 프로토콜 | IPv4 TCP, 포트 `7000`, UTF-8 텍스트 에코 |
| 소스 파일 | 프로젝트마다 `Program.cs` 하나 (+ `Properties/AssemblyInfo.cs`) |

---

## 2. 개발 환경

- Windows (.NET Framework 4.7.2 런타임)
- 다음 중 하나
  - Visual Studio 2022 (".NET 데스크톱 개발" 워크로드)
  - .NET SDK의 `dotnet msbuild` + .NET Framework 4.7.2 Developer Pack(참조 어셈블리)
  - VS Code + C# 확장 (`.vscode/settings.json`에 `dotnet.preferCSharpExtension: true`)

---

## 3. 빌드

Visual Studio에서는 각 폴더의 `.sln`을 열고 빌드(F6)합니다. 명령줄에서는 저장소 루트에서 아래처럼 실행합니다.

```bash
# rev2 (권장)
dotnet msbuild socket_server_console_rev2/ConsoleServer.sln -p:Configuration=Debug
dotnet msbuild socket_client_console_rev2/ConsoleClient.sln -p:Configuration=Debug

# Visual Studio 개발자 명령 프롬프트라면
msbuild socket_server_console_rev2\ConsoleServer.sln /p:Configuration=Debug
```

결과물은 각 프로젝트 폴더의 `bin\Debug\` 또는 `bin\Release\`에 생성됩니다(`ConsoleServer.exe`, `ConsoleClient.exe`). `bin/`, `obj/`는 `.gitignore`로 제외되어 있습니다.

---

## 4. 실행

서버를 먼저 띄우고, 다른 터미널에서 클라이언트를 실행합니다.

```bash
# 터미널 1
socket_server_console_rev2/bin/Debug/ConsoleServer.exe

# 터미널 2
socket_client_console_rev2/bin/Debug/ConsoleClient.exe
```

실행 예시:

```
[서버]                                   [클라이언트]
서버 시작... 대기 중                      Connected... Enter Q to exit
클라이언트 접속: 127.0.0.1:55563          hello
[수신] hello                              hello
클라이언트 연결 종료: 127.0.0.1:55563     Q
                                         소켓이 정상적으로 닫혔습니다.
```

- 클라이언트 종료: 대문자 `Q` 입력 (rev2는 Ctrl+Z로 입력을 끝내도 종료)
- 서버 종료: rev2는 Ctrl+C → `서버 종료` 출력 후 정상 종료. rev1은 콘솔 창을 닫아야 합니다.
- 서버 없이 클라이언트만 실행하면 `Connect`에서 `소켓 오류: ConnectionRefused - ...`가 출력되고 종료됩니다.

클라이언트 없이 서버만 확인하려면 PowerShell로 접속할 수 있습니다.

```powershell
$c = New-Object System.Net.Sockets.TcpClient("127.0.0.1", 7000)
$s = $c.GetStream(); $b = [Text.Encoding]::UTF8.GetBytes("hello")
$s.Write($b, 0, $b.Length); $r = New-Object byte[] 8192
[Text.Encoding]::UTF8.GetString($r, 0, $s.Read($r, 0, $r.Length)); $c.Close()
```

---

## 5. 아키텍처

### 5.1 전체 흐름

```mermaid
sequenceDiagram
    participant C as ConsoleClient
    participant L as Server Main (Listen 소켓)
    participant W as Server Worker 스레드
    L->>L: (1) Socket 생성 (2) Bind 0.0.0.0:7000 (3) Listen(10)
    C->>L: (2) Connect 127.0.0.1:7000
    L->>W: (4) Accept → 클라이언트마다 백그라운드 Thread
    loop Q 입력 전까지
        C->>W: (3) Send(UTF-8 한 줄)
        W->>W: (5) Receive → 콘솔 출력
        W->>C: (6) Send(받은 바이트 그대로)
        C->>C: (4) Receive → 콘솔 출력
    end
    C->>W: (5) Shutdown + Close
    W->>W: Receive == 0 → (7) Shutdown + Close
```

### 5.2 서버 (`ConsoleServer`)

**스레드 모델**: 메인 스레드가 `Accept` 루프를 돌고, 연결마다 `IsBackground = true` 스레드를 하나 만들어 `HandleClient`를 실행합니다(thread-per-connection). 수신 버퍼는 연결당 8192바이트입니다.

rev2 서버 [`Program.cs`](socket_server_console_rev2/Program.cs)의 구성 요소:

| 멤버 | 역할 |
| --- | --- |
| `_gate` | `_clients`, `_workers` 보호용 락 |
| `_clients` / `_workers` | 접속 중 소켓과 워커 스레드 목록 (종료 시 정리용) |
| `_running` (`volatile`) | 종료 플래그. Ctrl+C에서 `false` |
| `Main` | 소켓 옵션 설정, Bind/Listen, Accept 루프, `finally`에서 전체 정리 |
| `HandleClient` | 연결 하나의 수신 → 출력 → 에코 루프 |
| `SendAll` | `Send`가 일부만 보낸 경우 offset을 올리며 끝까지 전송 |
| `IsExpectedShutdown` | 종료 중이거나 `Interrupted`/`OperationAborted`/`Shutdown`이면 오류 로그 생략 |
| `CloseAllClients` | 스냅샷을 떠서 모든 클라이언트 소켓을 닫음 |
| `CloseSocket` | `Shutdown`·`Close`의 예외를 삼키는 안전한 닫기 |

**종료 순서 (rev2)**: Ctrl+C → `CancelKeyPress`에서 `e.Cancel = true`, `_running = false`, 리스닝 소켓을 닫음 → 블로킹된 `Accept`가 예외로 풀림 → `finally`에서 클라이언트 소켓을 모두 닫음 → 각 워커의 `Receive`가 풀림 → 워커마다 최대 2초 `Join` → `서버 종료` 출력.

### 5.3 클라이언트 (`ConsoleClient`)

단일 스레드, 요청 1회당 `Send` → `Receive` 한 번씩 주고받습니다. 접속 주소 `127.0.0.1:7000`은 코드에 고정되어 있고 `args`는 사용하지 않습니다.

1. `ReadLine`으로 한 줄을 읽습니다. `Q`(대소문자 구분, 공백 불허)이거나 `null`이면 종료합니다(rev2).
2. UTF-8로 인코딩해 전송합니다(rev2는 부분 송신을 이어서 보냄).
3. 최대 8192바이트를 한 번 `Receive`해 출력합니다. 0바이트면 `서버가 연결을 종료했습니다.`를 출력하고 종료합니다(rev2).
4. `finally`: 연결되어 있으면 `Shutdown(Both)` → `Close` → `소켓이 정상적으로 닫혔습니다.`

---

## 6. rev1 → rev2 변경점

변경 배경과 계획은 각 폴더의 `README_rev2.md`에 있습니다. 요약하면 다음과 같습니다.

### 서버

| 문제 (rev1) | 영향 | 수정 (rev2) |
| --- | --- | --- |
| `HandleClient`의 `finally`가 항상 `Shutdown` 호출 | 상대가 비정상으로 끊으면 `Shutdown`이 다시 예외를 던지고, 워커 스레드의 미처리 예외로 **서버 프로세스가 종료**될 수 있음 | `CloseSocket`에서 `SocketException`/`ObjectDisposedException`을 삼키고 `Close` |
| `Send` 반환값 무시 | 에코가 잘릴 수 있음 | `SendAll` 루프 |
| `while (true)` Accept 루프 | 정상 종료 경로 없음, `finally` 미도달 | `_running` 플래그 + Ctrl+C 처리 + 정리 후 `Join` |
| 재시작 시 포트 점유 | 바로 다시 띄우면 바인드 실패 가능 | `ExclusiveAddressUse=false`, `ReuseAddress=true` |
| 끊긴 뒤 `RemoteEndPoint` 조회 | 로그 출력 중 예외 가능 | 접속 직후 지역 변수에 저장 |
| 한글 로그 | 콘솔 코드 페이지에 따라 깨짐 | `Console.OutputEncoding = UTF8` |

### 클라이언트

| 문제 (rev1) | 영향 | 수정 (rev2) |
| --- | --- | --- |
| `ReadLine()`이 `null`(Ctrl+Z)일 때 루프 진입 | `GetBytes(null)`에서 잡히지 않는 예외로 크래시 | `null`이면 루프 종료 |
| `Send` 반환값 무시 | 일부만 전송될 수 있음 | offset 루프, 0이면 `SocketException` |
| `Receive == 0` 미처리 | 서버가 끊어도 빈 줄 출력 후 계속 입력 대기 | 메시지 출력 후 루프 종료 |
| `finally`의 `Shutdown` 예외 | `Close`까지 도달하지 못함 | `Shutdown`을 try/catch로 감싸 `Close` 보장 |
| 사용하지 않는 `using` | — | 제거 |

---

## 7. 알려진 제약 (rev2에도 남아 있음)

예제를 확장하거나 실제 서비스에 응용할 때 먼저 고려해야 할 부분입니다.

- **메시지 경계 없음**: TCP는 스트림입니다. 한 번의 `Receive`가 한 메시지라는 보장이 없어, 긴 메시지가 나뉘거나 여러 메시지가 합쳐질 수 있습니다. 클라이언트는 응답을 한 번만 `Receive`하므로, 응답이 나뉘어 도착하면 다음 입력의 응답과 어긋나 보일 수 있습니다. 확장할 때는 길이 접두(length-prefix)나 구분자(`\n`) 기반 프레이밍을 넣으세요.
- **8192바이트 버퍼**: 한 번에 이보다 큰 응답은 잘린 채 출력됩니다.
- **빈 줄 입력**: rev2 클라이언트는 빈 줄이면 보낼 바이트가 없어 `Send`를 건너뛰지만 곧바로 `Receive`에서 대기합니다. 서버는 받은 것이 없어 응답하지 않으므로 **클라이언트가 멈춘 것처럼 보입니다**.
- **UTF-8 경계**: 서버의 콘솔 출력은 수신 조각 단위로 디코딩하므로, 멀티바이트 문자가 두 `Receive`에 걸치면 로그에서 깨질 수 있습니다. 에코 바이트 자체는 그대로 전달됩니다.
- **클라이언트 콘솔 인코딩**: 클라이언트는 `Console.InputEncoding`/`OutputEncoding`을 설정하지 않습니다. 콘솔 코드 페이지가 UTF-8이 아니거나 입력을 파이프로 넘기면 한글이 깨질 수 있습니다(`chcp 65001` 또는 인코딩 설정 추가로 해결).
- **하드코딩된 설정**: 포트 `7000`, 주소 `127.0.0.1`, 백로그 `10`, 버퍼 크기가 모두 코드 상수입니다. `App.config`에는 런타임 설정만 있습니다.
- **확장성**: thread-per-connection 구조라 동시 접속이 많아지면 스레드 비용이 커집니다. 대량 접속이 필요하면 `async`/`await`(`ReceiveAsync`, `TcpListener.AcceptTcpClientAsync`)나 `SocketAsyncEventArgs`로 옮기는 것을 검토하세요.
- **rev1 서버**: 종료 경로가 없고, 비정상 끊김 한 번에 프로세스가 종료될 수 있으므로 실습·비교 외 용도로 쓰지 마세요.

---

## 8. 개발 가이드

### 코드 수정 원칙

- 이 저장소는 **학습용 단계 주석 `(1)~(7)`**을 기준으로 구성되어 있습니다. 동작을 바꿔도 단계 순서와 주석은 유지해 rev1과 나란히 비교할 수 있게 합니다.
- rev2의 방향은 "재작성이 아닌 보정"입니다. 동기 `Socket` API, 클라이언트당 스레드, 포트 7000, 바이트 에코는 그대로 두고 실제로 깨지는 경우만 고쳤습니다. 큰 구조 변경(`async`, `TcpListener` 등)은 새 리비전 폴더(예: `*_rev3`)로 분리하는 것을 권장합니다.
- 동작을 바꾸면 해당 폴더의 `README.md`/`readme.md`도 함께 갱신합니다. 변경 계획과 근거는 rev2처럼 `README_revN.md`에 남깁니다.

### 소켓 코드 작성 시 체크리스트

- [ ] `Send` 반환값을 확인해 남은 바이트를 이어서 보내는가
- [ ] `Receive == 0`(상대 정상 종료)을 처리하는가
- [ ] `Shutdown`이 예외를 던져도 `Close`가 실행되는가
- [ ] 워커 스레드에서 예외가 밖으로 새지 않는가 (미처리 예외는 프로세스를 종료시킴)
- [ ] 공유 컬렉션 접근을 락으로 보호하는가
- [ ] 종료 신호(Ctrl+C 등)로 블로킹 호출(`Accept`, `Receive`)을 풀 수 있는가

### 새 리비전 추가 절차

1. 기존 rev2 폴더를 복사해 `*_rev3` 등으로 이름을 바꿉니다.
2. 다른 리비전과 같은 솔루션에서 열 계획이라면 `.csproj`의 `ProjectGuid`, `AssemblyName`을 바꿉니다.
3. `Program.cs`를 수정하고, 폴더의 README와 `README_rev3.md`(변경 근거)를 작성합니다.
4. 이 문서의 1장 표와 6장 변경점에 새 리비전을 추가합니다.

### 수동 테스트 시나리오

자동 테스트 프로젝트는 없습니다. 변경 후 아래를 직접 확인하세요.

| 시나리오 | 기대 결과 (rev2) |
| --- | --- |
| 서버 실행 → 클라이언트 접속 → `hello` 입력 | 양쪽에 `hello` 출력 |
| 클라이언트 2개 이상 동시 접속 | 각각 독립적으로 에코 |
| 클라이언트에서 `Q` | 서버에 `클라이언트 연결 종료: ...` |
| 클라이언트 창을 강제로 닫음 | 서버가 오류 로그만 남기고 계속 동작 |
| 서버 Ctrl+C (클라이언트 접속 중) | 서버 `서버 종료`, 클라이언트는 다음 입력 때 `서버가 연결을 종료했습니다.` 또는 `소켓 오류`를 출력하고 종료 |
| 서버 종료 직후 재실행 | 바인드 실패 없이 기동 |
| 서버 없이 클라이언트 실행 | `소켓 오류: ConnectionRefused - ...` 후 종료 |

---

## 9. 참고 문서

- 서버 상세: [socket_server_console_rev2/README.md](socket_server_console_rev2/README.md), 변경 근거: [README_rev2.md](socket_server_console_rev2/README_rev2.md)
- 클라이언트 상세: [socket_client_console_rev2/readme.md](socket_client_console_rev2/readme.md), 변경 근거: [README_rev2.md](socket_client_console_rev2/README_rev2.md)
- rev1: [socket_server_console/README.md](socket_server_console/README.md), [socket_client_console/readme.md](socket_client_console/readme.md)
- [System.Net.Sockets.Socket (Microsoft Learn)](https://learn.microsoft.com/dotnet/api/system.net.sockets.socket)

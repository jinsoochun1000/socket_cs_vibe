# C# TCP/IP 소켓 통신 단계별 튜토리얼 (Visual Studio Solution)

C# (.NET 8) 기반의 **TCP/IP 소켓 통신 기초부터 실전 패킷 프레이밍(Message Framing)까지** 직접 눈으로 확인하고 실습할 수 있는 올인원 Visual Studio 솔루션입니다.

---

## 프로젝트 구성

| 프로젝트 | 역할 및 설명 |
| :--- | :--- |
| **[TcpSocketTutorial.sln](file:///c:/Users/jinso/source/sandbox/tcpip_socket_argon/TcpSocketTutorial.sln)** | Visual Studio 2022+ 호환 솔루션 파일 |
| **[TcpSocketTutorial.Core](file:///c:/Users/jinso/source/sandbox/tcpip_socket_argon/TcpSocketTutorial.Core/TcpSocketTutorial.Core.csproj)** | TCP/IP 소켓 핵심 엔진 클래스 라이브러리 (`Socket`, `TcpListener`, `TcpClient`, `PacketFraming`) |
| **[TcpSocketTutorial.Gui](file:///c:/Users/jinso/source/sandbox/tcpip_socket_argon/TcpSocketTutorial.Gui/TcpSocketTutorial.Gui.csproj)** | **WinForms 올인원 실습 워크벤치** (서버 + 클라이언트 + 실시간 Wire Hex 패킷 분석기) |
| **[TcpSocketTutorial.Console](file:///c:/Users/jinso/source/sandbox/tcpip_socket_argon/TcpSocketTutorial.Console/TcpSocketTutorial.Console.csproj)** | **콘솔 단계별 튜토리얼** (대화형 실습 및 Step 1~4 자동 시연 모드 지원) |

---

## 커리큘럼 (Step 1 ~ Step 4)

1. **Step 1: 로우레벨 `Socket` API 수명주기 ([`RawSocketDemo`](file:///c:/Users/jinso/source/sandbox/tcpip_socket_argon/TcpSocketTutorial.Core/RawSocketDemo.cs))**
   - `new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp)`
   - 서버: `Bind()` -> `Listen()` -> `AcceptAsync()` -> `ReceiveAsync()` / `SendAsync()` -> `Shutdown()`
   - 클라이언트: `ConnectAsync()` -> `SendAsync()` / `ReceiveAsync()` -> `Shutdown()`
2. **Step 2: 비동기 `TcpListener` 서버 & `TcpClient` 클라이언트 ([`TutorialTcpServer`](file:///c:/Users/jinso/source/sandbox/tcpip_socket_argon/TcpSocketTutorial.Core/TutorialTcpServer.cs), [`TutorialTcpClient`](file:///c:/Users/jinso/source/sandbox/tcpip_socket_argon/TcpSocketTutorial.Core/TutorialTcpClient.cs))**
   - `async/await`와 `CancellationToken`을 활용한 논블로킹(Non-blocking) 소켓 송수신 루프
3. **Step 3: 멀티 클라이언트 동시 접속 관리 및 브로드캐스트**
   - `ConcurrentDictionary<string, TcpClient>`로 다중 클라이언트 세션을 안전하게 관리
   - 특정 클라이언트 1:1 전송(`SendToClientAsync`) 및 전체 공지(`BroadcastAsync`)
4. **Step 4: TCP 스트림 메시지 경계 처리 ([`PacketFraming`](file:///c:/Users/jinso/source/sandbox/tcpip_socket_argon/TcpSocketTutorial.Core/PacketFraming.cs))**
   - TCP는 바이트 스트림 프로토콜이므로 패킷 분할(Fragmentation)이나 패킷 병합(Sticky Packet)이 발생할 수 있습니다.
   - **[4바이트 Big-Endian 길이 헤더 + UTF-8 페이로드]** 구조의 Length-Prefixed Framing을 구현하여 연속 고속 전송 시에도 메시지가 정확히 분리되는 과정을 Hex 덤프로 확인할 수 있습니다.

---

## 실행 방법

### 1) Visual Studio에서 실행
1. `TcpSocketTutorial.sln` 파일을 Visual Studio에서 엽니다.
2. 솔루션 탐색기에서 **`TcpSocketTutorial.Gui`** (또는 `TcpSocketTutorial.Console`)를 **시작 프로젝트로 설정(Set as Startup Project)** 후 `F5`를 눌러 실행합니다.

### 2) 터미널(`dotnet` CLI)에서 실행

```powershell
# WinForms GUI 튜토리얼 워크벤치 실행
dotnet run --project TcpSocketTutorial.Gui/TcpSocketTutorial.Gui.csproj

# 콘솔 대화형 메뉴 실행
dotnet run --project TcpSocketTutorial.Console/TcpSocketTutorial.Console.csproj

# 콘솔 전체 튜토리얼(Step 1~4) 자동 시연 실행
dotnet run --project TcpSocketTutorial.Console/TcpSocketTutorial.Console.csproj -- --auto-demo
```


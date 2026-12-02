---
name: Socket server fixes
overview: .NET Framework 4.7.2 블로킹 Socket 에코 서버 튜토리얼의 단계 구성은 유지하고, 프로세스 종료로 이어질 수 있는 소켓 닫기 버그와 부분 송신, Ctrl+C 종료를 고칩니다.
todos:
  - id: fix-program
    content: "Program.cs: 안전한 소켓 닫기, 부분 송신, Ctrl+C 종료, 재바인드"
    status: completed
  - id: update-readme
    content: README.md 동작/실행 설명을 변경된 종료·송신 동작에 맞춤
    status: completed
isProject: false
---

# Console Socket 서버 튜토리얼 보정

대상은 [Program.cs](c:\Data\source_bank\socket_console\socket_server_console_rev2\Program.cs)와 [README.md](c:\Data\source_bank\socket_console\socket_server_console_rev2\README.md)입니다. 프레임워크(.NET Framework 4.7.2), 포트 `7000`, IPv4 TCP `Socket` API, 클라이언트당 스레드, 바이트 에코는 그대로 둡니다. `async`/`TcpListener`로 바꾸는 재작성은 하지 않습니다.

## 고칠 동작

`HandleClient`의 `finally`가 항상 `Shutdown`을 호출합니다. 상대가 연결을 끊으면 `Receive`가 `SocketException`을 던진 뒤 `Shutdown`이 다시 예외를 던지고, .NET 4부터는 그 스레드의 미처리 예외가 프로세스를 종료할 수 있습니다.

`Send` 반환값을 보지 않습니다. TCP는 요청한 길이보다 적게 보낼 수 있어, 에코가 잘릴 수 있습니다.

`Accept` 루프가 `while (true)`라서 Ctrl+C 전에는 `Main`의 `finally`에 도달하지 않습니다. 콘솔을 죽여야 서버가 끝납니다.

## 코드 변경 ([Program.cs](c:\Data\source_bank\socket_console\socket_server_console_rev2\Program.cs))

기존 (1)~(7) 주석 순서는 유지합니다.

- 쓰지 않는 `System.Linq`, `System.Threading.Tasks`를 제거합니다. 접속 목록에 `List<Socket>`이 필요하므로 `System.Collections.Generic`은 남깁니다.
- `Console.OutputEncoding = Encoding.UTF8`로 한글 로그가 콘솔 코드 페이지에 깨지지 않게 합니다.
- `Bind` 전에 `ExclusiveAddressUse = false`, `ReuseAddress = true`를 설정해 직전 프로세스가 포트를 놓은 뒤 바로 다시 뜰 수 있게 합니다.
- `Console.CancelKeyPress`에서 종료 플래그를 세우고 리스닝 소켓을 닫아 `Accept`를 풀어 줍니다. `e.Cancel = true`로 프로세스가 바로 죽지 않게 한 뒤, 접속 중인 클라이언트 소켓을 닫고 워커 스레드를 짧게 `Join`한 다음 `서버 종료`를 출력합니다.
- `Accept`가 종료 중 `SocketException` / `ObjectDisposedException`이면 루프를 빠져나옵니다.
- 송신은 offset을 올리며 `Send`가 0을 반환하거나 요청 길이를 다 보낼 때까지 반복합니다.
- 클라이언트 종료는 `Shutdown` 예외(`SocketException`, `ObjectDisposedException`)를 삼킨 뒤 `Close`합니다. 의도된 종료(Ctrl+C, `Interrupted`, `OperationAborted`, `Shutdown`)는 오류 로그로 찍지 않습니다.
- 접속 직후 `RemoteEndPoint`를 지역 변수에 담아, 끊긴 뒤 엔드포인트 조회가 실패하지 않게 합니다.

```mermaid
sequenceDiagram
    participant Main
    participant Listener
    participant Worker
    Main->>Listener: Bind Listen Accept
    Listener->>Worker: HandleClient
    Note over Main: Ctrl+C
    Main->>Listener: Close
    Main->>Worker: Close client sockets
    Worker-->>Main: Receive unblocks and thread exits
    Main->>Main: Join then log shutdown
```

## 문서 ([README.md](c:\Data\source_bank\socket_console\socket_server_console_rev2\README.md))

동작 절에 부분 송신 루프, `Shutdown` 예외 처리, Ctrl+C 종료를 반영합니다. 실행 절의 “콘솔을 종료한다”는 문장을 Ctrl+C로 바꿉니다. TCP는 메시지 경계를 보장하지 않는다는 기존 설명은 유지합니다. 에코 프로토콜과 PowerShell 확인 예제는 그대로입니다.

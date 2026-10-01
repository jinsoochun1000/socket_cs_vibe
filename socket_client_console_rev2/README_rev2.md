---
name: Socket client fixes
overview: .NET Framework 4.7.2와 동기 Socket 수업 흐름은 그대로 두고, 송수신·종료에서 실제로 깨지는 경우만 Program.cs와 readme.md에 반영합니다.
todos:
  - id: fix-program
    content: "Program.cs: 부분 Send 루프, Receive 0, ReadLine null, Shutdown 후 Close 보장"
    status: completed
  - id: update-readme
    content: readme.md를 바뀐 동작과 종료 경로에 맞게 수정
    status: completed
isProject: false
---

# 동기 Socket 클라이언트 정확성 수정

대상은 [Program.cs](Program.cs)와 [readme.md](readme.md)입니다. 프로젝트 형식(.NET Framework 4.7.2), 동기 `Socket`, 단계 주석 (1)~(5), 주소 `127.0.0.1:7000`, 대문자 `Q` 종료, 한 번의 `Receive`(최대 8192바이트, 프레이밍 없음)는 유지합니다.

## [Program.cs](Program.cs)

- 사용하지 않는 `using`(`Collections.Generic`, `Linq`, `Threading.Tasks`)을 제거합니다.
- `Console.ReadLine()`이 `null`(Ctrl+Z)이면 전송하지 않고 루프를 끝냅니다. 지금은 `null`이 `Q`와 달라 루프에 들어간 뒤 `Encoding.UTF8.GetBytes`에서 잡히지 않는 예외가 납니다.
- `Send` 반환값으로 오프셋을 올려, 요청한 바이트가 모두 나갈 때까지 반복합니다. 반환이 0이면 무한 루프 대신 `SocketException`으로 빠져 기존 catch가 처리하게 합니다.
- `Receive`가 0이면 상대가 연결을 닫은 것으로 보고 메시지를 출력한 뒤 루프를 종료합니다. 빈 문자열을 출력하고 다음 입력으로 가지 않습니다.
- `finally`에서 `Shutdown`이 실패해도 `Close`는 실행합니다. 이미 끊긴 소켓에서 `Shutdown`이 `SocketException`을 던지면 지금은 `Close`까지 도달하지 않습니다.

유지하는 동작: 빈 줄은 보낼 바이트가 없어 `Send`를 건너뛰고, 이어서 `Receive`에서 응답을 기다립니다. 8192바이트를 넘는 응답은 이번 `Receive`에 들어온 만큼만 출력합니다.

## [readme.md](readme.md)

코드와 어긋난 설명을 고칩니다.

- 부분 송신은 재시도하고, 수신은 여전히 한 번이라는 점을 구분합니다.
- `Receive == 0`, `ReadLine == null` 종료를 동작 순서와 예외 절에 추가합니다.
- `Shutdown` 예외 후에도 `Close`한다는 점을 종료 절에 반영합니다.
- 트리 루트 이름을 실제 폴더 `socket_client_console_rev2`에 맞춥니다.

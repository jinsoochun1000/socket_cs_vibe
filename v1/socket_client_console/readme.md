# ConsoleClient

로컬 TCP 서버(`127.0.0.1:7000`)에 연결해 키보드 입력을 보내고, 서버가 돌려준 데이터를 콘솔에 출력하는 C# 콘솔 클라이언트입니다. `Q`를 입력하면 송수신을 멈추고 소켓을 닫습니다.

## 개요

| 항목 | 내용 |
| --- | --- |
| 솔루션 | `ConsoleClient.sln` (Visual Studio 2022, Format 12.00) |
| 프로젝트 | `ConsoleClient` (`ConsoleClient.csproj`) |
| 출력 | 콘솔 실행 파일 (`OutputType`: Exe, 어셈블리 이름 `ConsoleClient`) |
| 대상 프레임워크 | .NET Framework 4.7.2 |
| 네임스페이스 | `ConsoleClient` |
| 어셈블리 버전 | 1.0.0.0 |
| 구성 | Debug \| Any CPU, Release \| Any CPU |

진입점은 `Program.Main` 하나이며, 비동기 API는 사용하지 않습니다. 연결, 송신, 수신은 모두 동기 `Socket` 호출입니다.

## 솔루션 구성

```
socket_client_console/
├── ConsoleClient.sln          # 솔루션 (프로젝트 1개)
├── ConsoleClient.csproj       # .NET Framework 4.7.2 콘솔 프로젝트
├── Program.cs                 # TCP 클라이언트 진입점
├── App.config                 # 지원 런타임 (.NET Framework 4.7.2)
├── Properties/
│   └── AssemblyInfo.cs        # 어셈블리 메타데이터
├── .gitignore
└── .gitattributes
```

빌드 산출물은 `bin\Debug\` 또는 `bin\Release\`에 생성됩니다. 외부 NuGet 패키지는 없으며, 참조는 프레임워크 기본 어셈블리만 사용합니다.

## 동작

`Program.Main`은 아래 순서로 동작합니다.

1. IPv4 TCP 스트림 소켓을 만듭니다. (`AddressFamily.InterNetwork`, `SocketType.Stream`, `ProtocolType.Tcp`)
2. `127.0.0.1:7000`에 `Connect` 합니다.
3. 한 줄씩 입력을 받아 `Q`가 아닐 때까지 반복합니다.
4. 입력 문자열을 UTF-8 바이트로 바꿔 `Send` 합니다.
5. 최대 8192바이트 버퍼로 `Receive` 한 뒤, 받은 길이만큼 UTF-8로 디코드해 출력합니다.
6. `Q` 입력 또는 예외 이후 `finally`에서 연결이 살아 있으면 `Shutdown(SocketShutdown.Both)`를 호출하고 `Close` 합니다.

서버 주소와 포트는 `Program.cs`에 상수로 고정되어 있습니다. 명령줄 인자(`args`)는 사용하지 않습니다.

```csharp
var ep = new IPEndPoint(IPAddress.Parse("127.0.0.1"), 7000);
sock.Connect(ep);
```

종료 조건은 대문자 `Q`와 정확히 같을 때입니다. `q`나 앞뒤 공백이 있으면 종료로 처리하지 않고 서버로 전송합니다. 빈 줄(`Enter`)도 빈 바이트 배열로 전송됩니다.

## 실행

이 클라이언트만으로는 응답이 오지 않습니다. `127.0.0.1`의 7000 포트에서 TCP로 대기하는 서버가 먼저 실행 중이어야 합니다. 서버가 없으면 `Connect`에서 `SocketException`이 발생하고 오류 코드와 메시지가 출력된 뒤 소켓을 닫습니다.

Visual Studio에서 `ConsoleClient.sln`을 열고 F5로 실행하거나, 개발자 명령 프롬프트에서 빌드할 수 있습니다.

```bat
msbuild ConsoleClient.sln /p:Configuration=Debug
bin\Debug\ConsoleClient.exe
```

연결에 성공하면 `Connected... Enter Q to exit`가 출력됩니다. 그 다음 입력한 문자열이 서버로 전달되고, 서버가 같은 연결로 보낸 응답이 한 줄로 출력됩니다.

```
Connected... Enter Q to exit
hello
hello
Q
소켓이 정상적으로 닫혔습니다.
```

위 예시는 서버가 수신 내용을 그대로 돌려주는 에코 서버일 때의 출력입니다. 이 클라이언트는 응답 형식을 해석하지 않고, 수신 바이트를 문자열로만 출력합니다.

## 예외와 종료

`SocketException`만 잡습니다. 연결 실패, 송신·수신 중 연결 끊김이 이 경로로 출력됩니다.

```
소켓 오류: {SocketErrorCode} - {Message}
```

`finally`는 예외 여부와 관계없이 실행됩니다.

- `sock.Connected`가 true이면 송수신 모두를 종료하도록 `Shutdown`을 호출합니다.
- 이어서 `Close`로 핸들을 해제합니다.
- `소켓이 정상적으로 닫혔습니다.`를 출력합니다.

`Shutdown`은 연결이 성립된 뒤에만 호출합니다. 연결 전에 실패한 경우에는 `Close`만 수행합니다.

## 소스 파일

### Program.cs

클라이언트 전체 로직이 들어 있는 유일한 구현 파일입니다.

- 수신 버퍼 크기: 8192바이트. 한 번의 `Receive`로 이 크기를 넘는 데이터는 잘립니다. 루프는 다음 수신을 기다리지 않고 사용자 입력으로 돌아갑니다.
- 인코딩: 송신·수신 모두 `Encoding.UTF8`.
- `Send` / `Receive` 반환값으로 부분 송수신을 재시도하지 않습니다. `Send`가 일부만 보낸 경우 나머지는 전송되지 않고, `Receive`는 호출 시점에 도착한 데이터만 출력합니다.

### App.config

시작 런타임을 .NET Framework 4.7.2로 지정합니다. 애플리케이션 설정 키는 없습니다.

### Properties/AssemblyInfo.cs

어셈블리 제목·제품명은 `ConsoleClient`, 버전은 `1.0.0.0`입니다. `ComVisible`은 false입니다.

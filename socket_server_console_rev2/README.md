# ConsoleServer

.NET Framework 4.7.2 콘솔 애플리케이션으로 만든 TCP 에코 서버입니다. 포트 `7000`에서 연결을 기다리고, 클라이언트가 보낸 바이트를 그대로 돌려줍니다. 클라이언트마다 백그라운드 스레드를 하나 띄워 동시에 여러 연결을 처리합니다.

## 요구 사항

- Windows
- .NET Framework 4.7.2 이상
- Visual Studio 2022 (솔루션 형식 17) 또는 MSBuild

## 솔루션 구성

솔루션 `ConsoleServer.sln`은 프로젝트 하나를 포함합니다.

| 항목 | 값 |
| --- | --- |
| 프로젝트 | `ConsoleServer.csproj` |
| 출력 형식 | 콘솔 실행 파일 (`Exe`) |
| 어셈블리 / 네임스페이스 | `ConsoleServer` |
| 대상 프레임워크 | .NET Framework 4.7.2 |
| 플랫폼 | Any CPU |
| 구성 | Debug, Release |
| 어셈블리 버전 | 1.0.0.0 |

외부 NuGet 패키지는 없습니다. BCL 참조(`System`, `System.Core`, `System.Net.Http` 등)만 사용하고, 소켓 API는 `System.Net.Sockets`입니다.

## 디렉터리

```
ConsoleServer.sln          솔루션
ConsoleServer.csproj       프로젝트 (레거시 csproj)
Program.cs                 서버 진입점과 클라이언트 처리
App.config                 런타임 .NET Framework 4.7.2
Properties/AssemblyInfo.cs 어셈블리 메타데이터
```

## 동작

`Program.Main`이 수신 소켓을 열고, `HandleClient`가 연결 하나를 담당합니다.

1. IPv4 TCP 스트림 소켓을 만듭니다.
2. `Bind` 전에 `ExclusiveAddressUse`를 끄고 `ReuseAddress`를 켭니다. 직전 프로세스가 포트를 놓은 뒤 바로 다시 바인드할 수 있습니다. 주소는 `IPAddress.Any`(`0.0.0.0`), 포트는 `7000`입니다.
3. 백로그 `10`으로 `Listen`을 시작합니다.
4. `Accept`로 연결을 받고, 클라이언트마다 `IsBackground = true`인 스레드에서 `HandleClient`를 실행합니다. 접속 직후 `RemoteEndPoint`를 저장해, 끊긴 뒤에는 엔드포인트를 다시 조회하지 않습니다.
5. 수신 버퍼는 `8192`바이트입니다. `Receive`가 `0`을 반환하면 클라이언트가 연결을 닫은 것으로 보고 루프를 종료합니다.
6. 받은 바이트를 UTF-8로 디코딩해 콘솔에 출력한 뒤, 같은 바이트를 돌려보냅니다. `Send`는 요청한 길이보다 적게 보낼 수 있으므로, 보낸 길이만큼 offset을 올리며 모두 전송하거나 `Send`가 `0`을 반환할 때까지 반복합니다.
7. 종료 시 `Shutdown(SocketShutdown.Both)` 후 `Close`합니다. 이미 끊긴 소켓에서 `Shutdown`이 던지는 `SocketException`과 `ObjectDisposedException`은 무시합니다. 그 밖의 `SocketException`은 오류 코드와 메시지를 출력합니다. Ctrl+C로 끊긴 경우의 `Interrupted`, `OperationAborted`, `Shutdown`은 오류로 찍지 않습니다.

Ctrl+C를 누르면 수신 소켓을 닫아 `Accept`를 풀어 주고, 접속 중인 클라이언트 소켓을 닫은 뒤 워커 스레드를 짧게 기다립니다. 끝나면 `서버 종료`를 출력합니다.

## 빌드

Visual Studio에서 `ConsoleServer.sln`을 열고 빌드하거나, 개발자 명령 프롬프트에서 실행합니다.

```bat
msbuild ConsoleServer.sln /p:Configuration=Debug
```

출력 파일은 `bin\Debug\ConsoleServer.exe`입니다. Release는 `bin\Release\ConsoleServer.exe`입니다.

## 실행

```bat
bin\Debug\ConsoleServer.exe
```

시작되면 `서버 시작... 대기 중`이 출력됩니다. 클라이언트가 접속하면 원격 엔드포인트와 수신 문자열이 콘솔에 표시됩니다. 서버를 끝내려면 Ctrl+C를 누릅니다. `서버 종료`가 출력된 뒤 프로세스가 끝납니다.

로컬에서 확인하려면 다른 터미널에서 포트 `7000`으로 접속합니다.

```powershell
$client = New-Object System.Net.Sockets.TcpClient("127.0.0.1", 7000)
$stream = $client.GetStream()
$bytes = [System.Text.Encoding]::UTF8.GetBytes("hello")
$stream.Write($bytes, 0, $bytes.Length)
$buf = New-Object byte[] 8192
$n = $stream.Read($buf, 0, $buf.Length)
[System.Text.Encoding]::UTF8.GetString($buf, 0, $n)
$client.Close()
```

서버 콘솔에는 `[수신] hello`가 찍히고, 클라이언트는 같은 문자열을 받습니다.

## 참고

- 포트 번호는 `Program.cs`의 `IPEndPoint`에 `7000`으로 고정되어 있습니다.
- 에코는 수신한 원본 바이트를 그대로 전송합니다. 콘솔 출력만 UTF-8 문자열로 해석합니다.
- 한 번의 `Receive`가 메시지 경계를 보장하지 않습니다. TCP 스트림이므로 한 메시지가 여러 수신으로 나뉘거나, 여러 메시지가 한 버퍼에 모일 수 있습니다.

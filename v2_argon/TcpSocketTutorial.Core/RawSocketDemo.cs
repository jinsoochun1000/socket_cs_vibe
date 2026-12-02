using System.Net;
using System.Net.Sockets;
using System.Text;

namespace TcpSocketTutorial.Core;

/// <summary>
/// [Step 1: 로우레벨 Socket 클래스 직접 다루기]
/// TcpListener / TcpClient 래퍼를 쓰지 않고 System.Net.Sockets.Socket 클래스를 직접 사용하여
/// Bind -> Listen -> Accept -> Receive -> Send -> Close 의 전체 수명주기를 명확히 보여주는 튜토리얼 클래스입니다.
/// </summary>
public static class RawSocketDemo
{
    public static async Task RunEchoDemoAsync(int port, Action<string> log, CancellationToken ct = default)
    {
        log($"=== [Step 1] Raw Socket API 생명주기 데모 시작 (Port: {port}) ===");

        // 1. 서버 리스닝 소켓 생성 (IPv4, 양방향 바이트 스트림, TCP 프로토콜)
        using var listenSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

        // 2. 엔드포인트 바인딩 (Bind) 및 연결 대기열 설정 (Listen)
        var localEndPoint = new IPEndPoint(IPAddress.Loopback, port);
        listenSocket.Bind(localEndPoint);
        listenSocket.Listen(backlog: 5);
        log($"[Server Socket] 1. Socket 생성 -> 2. Bind({localEndPoint}) -> 3. Listen(backlog: 5) 완료");

        // 서버 Accept 작업을 비동기로 대기 시작
        Task<Socket> acceptTask = listenSocket.AcceptAsync(ct).AsTask();

        // 3. 클라이언트 소켓 생성 및 연결 요청 (Connect)
        using var clientSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        log($"[Client Socket] ConnectAsync({localEndPoint}) 호출 (3-Way Handshake: SYN -> SYN+ACK -> ACK)...");
        await clientSocket.ConnectAsync(localEndPoint, ct);
        log($"[Client Socket] 연결 성공! LocalEndPoint: {clientSocket.LocalEndPoint}");

        // 4. 서버가 클라이언트 연결을 수락 (Accept) -> 통신 전용 새 Socket 반환
        using Socket serverClientSocket = await acceptTask;
        log($"[Server Socket] 4. AcceptAsync 완료! 클라이언트({serverClientSocket.RemoteEndPoint}) 전담 소켓 생성됨");

        // 5. 클라이언트가 데이터 전송 (Send)
        string testMessage = "안녕하세요! Raw Socket TCP/IP 테스트입니다.";
        byte[] sendBytes = Encoding.UTF8.GetBytes(testMessage);
        int sentCount = await clientSocket.SendAsync(sendBytes, SocketFlags.None, ct);
        log($"[Client Socket] 5. SendAsync 완료 ({sentCount} bytes): \"{testMessage}\"");
        log($"                HEX: {PacketFraming.ToHexViewerString(sendBytes)}");

        // 6. 서버가 데이터 수신 (Receive) 및 에코 응답 전송 (Send)
        byte[] receiveBuffer = new byte[1024];
        int receivedCount = await serverClientSocket.ReceiveAsync(receiveBuffer, SocketFlags.None, ct);
        string receivedText = Encoding.UTF8.GetString(receiveBuffer, 0, receivedCount);
        log($"[Server Socket] 6. ReceiveAsync 완료 ({receivedCount} bytes): \"{receivedText}\"");

        string echoReply = $"[ACK Echo] {receivedText}";
        byte[] echoBytes = Encoding.UTF8.GetBytes(echoReply);
        await serverClientSocket.SendAsync(echoBytes, SocketFlags.None, ct);
        log($"[Server Socket] 7. 에코 응답 SendAsync 완료 ({echoBytes.Length} bytes)");

        // 7. 클라이언트가 에코 응답 수신
        int echoReceivedCount = await clientSocket.ReceiveAsync(receiveBuffer, SocketFlags.None, ct);
        string echoReceivedText = Encoding.UTF8.GetString(receiveBuffer, 0, echoReceivedCount);
        log($"[Client Socket] 8. 에코 응답 ReceiveAsync 완료: \"{echoReceivedText}\"");

        // 8. 우아한 연결 종료 (Graceful Shutdown: FIN 패킷 교환)
        clientSocket.Shutdown(SocketShutdown.Both);
        serverClientSocket.Shutdown(SocketShutdown.Both);
        log($"[Both Sockets]  9. Shutdown(SocketShutdown.Both) & Close 완료 (4-Way Handshake 종료)");
        log($"=== [Step 1] Raw Socket 데모 완료 ===");
    }
}


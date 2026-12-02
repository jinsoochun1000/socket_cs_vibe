using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace TcpSocketTutorial.Core;

/// <summary>
/// 패킷 송수신 이벤트 데이터 (튜토리얼 UI 및 콘솔 로깅용)
/// </summary>
public record SocketPacketEventArgs(
    string Direction,       // "TX" (송신) 또는 "RX" (수신)
    string RemoteEndPoint,  // 대상 또는 발신자 IP:Port
    string Message,         // 디코딩된 문자열 메시지
    byte[] RawBytes,        // 실제 전송된 바이트 배열
    bool IsFramed           // 4바이트 길이 헤더 프레이밍 적용 여부
);

/// <summary>
/// [Step 2 & Step 3: 비동기 멀티 클라이언트 TCP 서버]
/// TcpListener와 async/await를 사용하여 동시에 여러 클라이언트의 접속을 처리하고,
/// 특정 클라이언트에게 1:1 전송 또는 전체 브로드캐스트(Broadcast)를 수행합니다.
/// </summary>
public sealed class TutorialTcpServer : IAsyncDisposable
{
    private TcpListener? _listener;
    private CancellationTokenSource? _cts;
    private readonly ConcurrentDictionary<string, TcpClient> _clients = new();

    public bool IsRunning { get; private set; }
    public bool UseLengthPrefixFraming { get; set; } = true;
    public bool AutoEcho { get; set; } = true;

    public event Action<string>? OnLog;
    public event Action<SocketPacketEventArgs>? OnPacketTransferred;
    public event Action<IReadOnlyCollection<string>>? OnClientListChanged;

    public IReadOnlyCollection<string> ConnectedClientIds => _clients.Keys.ToList();

    public void Start(IPAddress ipAddress, int port)
    {
        if (IsRunning)
            throw new InvalidOperationException("서버가 이미 실행 중입니다.");

        _cts = new CancellationTokenSource();
        _listener = new TcpListener(ipAddress, port);
        _listener.Start();
        IsRunning = true;

        Log($"[서버 시작] {ipAddress}:{port} 에서 클라이언트 연결 대기 중... (Framing={(UseLengthPrefixFraming ? "ON [4B Header]" : "OFF [Raw Stream]")})");

        // 백그라운드에서 클라이언트 접속 수락 루프 실행
        _ = AcceptClientsLoopAsync(_cts.Token);
    }

    public async Task StopAsync()
    {
        if (!IsRunning) return;

        IsRunning = false;
        _cts?.Cancel();

        try
        {
            _listener?.Stop();
        }
        catch { /* ignore on stop */ }

        foreach (var kvp in _clients)
        {
            try
            {
                kvp.Value.Close();
            }
            catch { /* ignore */ }
        }
        _clients.Clear();
        NotifyClientListChanged();

        Log("[서버 중지] 모든 클라이언트 연결을 닫고 리스너를 종료했습니다.");
        await Task.CompletedTask;
    }

    private async Task AcceptClientsLoopAsync(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested && _listener != null)
            {
                TcpClient client = await _listener.AcceptTcpClientAsync(ct);
                string clientId = client.Client.RemoteEndPoint?.ToString() ?? Guid.NewGuid().ToString();

                _clients[clientId] = client;
                Log($"[클라이언트 접속] {clientId} 연결됨 (현재 접속자: {_clients.Count}명)");
                NotifyClientListChanged();

                // 각 클라이언트별로 독립적인 비동기 수신 루프 실행
                _ = HandleClientAsync(clientId, client, ct);
            }
        }
        catch (OperationCanceledException)
        {
            // 정상 종료
        }
        catch (Exception ex)
        {
            if (IsRunning)
                Log($"[서버 Accept 오류] {ex.Message}");
        }
    }

    private async Task HandleClientAsync(string clientId, TcpClient client, CancellationToken ct)
    {
        using (client)
        {
            try
            {
                NetworkStream stream = client.GetStream();
                byte[] rawBuffer = new byte[4096];

                while (!ct.IsCancellationRequested && client.Connected)
                {
                    string? receivedMessage;
                    byte[]? rawPacket;
                    bool framedMode = UseLengthPrefixFraming;

                    if (framedMode)
                    {
                        (receivedMessage, rawPacket) = await PacketFraming.ReadFramedMessageAsync(stream, ct);
                        if (receivedMessage == null || rawPacket == null)
                            break; // 클라이언트 연결 정상 종료 (FIN)
                    }
                    else
                    {
                        int bytesRead = await stream.ReadAsync(rawBuffer, ct);
                        if (bytesRead == 0)
                            break; // 클라이언트 연결 정상 종료 (FIN)

                        rawPacket = rawBuffer.AsSpan(0, bytesRead).ToArray();
                        receivedMessage = Encoding.UTF8.GetString(rawPacket);
                    }

                    Log($"[서버 수신 <- {clientId}] ({rawPacket.Length}B): {receivedMessage}");
                    OnPacketTransferred?.Invoke(new SocketPacketEventArgs("RX", clientId, receivedMessage, rawPacket, framedMode));

                    if (AutoEcho)
                    {
                        string echoMsg = $"[Server Echo] {receivedMessage}";
                        await SendToClientAsync(clientId, echoMsg, ct);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // 서버 종료 시 정상 취소
            }
            catch (IOException)
            {
                Log($"[연결 끊김] {clientId} 호스트에 의해 연결이 강제 종료되었습니다.");
            }
            catch (Exception ex)
            {
                Log($"[클라이언트 처리 오류 ({clientId})] {ex.Message}");
            }
            finally
            {
                _clients.TryRemove(clientId, out _);
                Log($"[클라이언트 퇴장] {clientId} 연결 해제 (남은 접속자: {_clients.Count}명)");
                NotifyClientListChanged();
            }
        }
    }

    /// <summary>
    /// 특정 클라이언트에게 메시지를 전송합니다.
    /// </summary>
    public async Task SendToClientAsync(string clientId, string message, CancellationToken ct = default)
    {
        if (!_clients.TryGetValue(clientId, out TcpClient? client) || !client.Connected)
        {
            Log($"[전송 실패] 클라이언트({clientId})를 찾을 수 없거나 연결되어 있지 않습니다.");
            return;
        }

        bool framed = UseLengthPrefixFraming;
        byte[] packet = framed
            ? PacketFraming.EncodeMessage(message)
            : Encoding.UTF8.GetBytes(message);

        NetworkStream stream = client.GetStream();
        await stream.WriteAsync(packet, ct);
        await stream.FlushAsync(ct);

        Log($"[서버 송신 -> {clientId}] ({packet.Length}B): {message}");
        OnPacketTransferred?.Invoke(new SocketPacketEventArgs("TX", clientId, message, packet, framed));
    }

    /// <summary>
    /// 접속 중인 모든 클라이언트에게 메시지를 브로드캐스트합니다.
    /// </summary>
    public async Task BroadcastAsync(string message, CancellationToken ct = default)
    {
        if (_clients.IsEmpty)
        {
            Log("[브로드캐스트 알림] 현재 접속 중인 클라이언트가 없습니다.");
            return;
        }

        var tasks = _clients.Keys.Select(id => SendToClientAsync(id, message, ct));
        await Task.WhenAll(tasks);
    }

    private void Log(string msg) => OnLog?.Invoke($"[{DateTime.Now:HH:mm:ss.fff}] {msg}");

    private void NotifyClientListChanged() => OnClientListChanged?.Invoke(ConnectedClientIds);

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
        _cts?.Dispose();
    }
}


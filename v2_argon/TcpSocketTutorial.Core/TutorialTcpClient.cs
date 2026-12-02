using System.Net.Sockets;
using System.Text;

namespace TcpSocketTutorial.Core;

/// <summary>
/// [Step 2 & Step 4: 비동기 TCP 클라이언트]
/// TcpClient와 NetworkStream을 사용하여 서버에 접속하고 비동기로 데이터를 송수신합니다.
/// 4바이트 길이 접두사 프레이밍(Length-Prefixed Framing)과 Raw 스트림 모드를 모두 지원합니다.
/// </summary>
public sealed class TutorialTcpClient : IAsyncDisposable
{
    private TcpClient? _client;
    private CancellationTokenSource? _cts;

    public bool IsConnected => _client?.Connected ?? false;
    public bool UseLengthPrefixFraming { get; set; } = true;
    public string LocalEndPoint => _client?.Client.LocalEndPoint?.ToString() ?? "-";

    public event Action<string>? OnLog;
    public event Action<SocketPacketEventArgs>? OnPacketTransferred;
    public event Action<bool>? OnConnectionStateChanged;

    public async Task ConnectAsync(string host, int port, CancellationToken ct = default)
    {
        if (IsConnected)
            throw new InvalidOperationException("이미 서버에 연결되어 있습니다.");

        _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        _client = new TcpClient();

        Log($"[클라이언트] {host}:{port} 서버로 연결 시도 중...");
        await _client.ConnectAsync(host, port, _cts.Token);

        Log($"[클라이언트 연결 성공] Local: {LocalEndPoint} -> Remote: {host}:{port}");
        OnConnectionStateChanged?.Invoke(true);

        // 백그라운드 수신 루프 시작
        _ = ReceiveLoopAsync(_cts.Token);
    }

    public async Task DisconnectAsync()
    {
        if (_client == null) return;

        _cts?.Cancel();
        try
        {
            _client.Close();
        }
        catch { /* ignore */ }
        finally
        {
            _client = null;
            OnConnectionStateChanged?.Invoke(false);
            Log("[클라이언트] 연결을 종료했습니다.");
        }

        await Task.CompletedTask;
    }

    public async Task SendAsync(string message, CancellationToken ct = default)
    {
        if (_client == null || !_client.Connected)
            throw new InvalidOperationException("서버에 연결되어 있지 않습니다.");

        bool framed = UseLengthPrefixFraming;
        byte[] packet = framed
            ? PacketFraming.EncodeMessage(message)
            : Encoding.UTF8.GetBytes(message);

        NetworkStream stream = _client.GetStream();
        await stream.WriteAsync(packet, ct);
        await stream.FlushAsync(ct);

        string remote = _client.Client.RemoteEndPoint?.ToString() ?? "Server";
        Log($"[클라이언트 송신 -> {remote}] ({packet.Length}B): {message}");
        OnPacketTransferred?.Invoke(new SocketPacketEventArgs("TX", remote, message, packet, framed));
    }

    private async Task ReceiveLoopAsync(CancellationToken ct)
    {
        if (_client == null) return;

        string remote = _client.Client.RemoteEndPoint?.ToString() ?? "Server";
        try
        {
            NetworkStream stream = _client.GetStream();
            byte[] rawBuffer = new byte[4096];

            while (!ct.IsCancellationRequested && _client.Connected)
            {
                string? receivedMessage;
                byte[]? rawPacket;
                bool framedMode = UseLengthPrefixFraming;

                if (framedMode)
                {
                    (receivedMessage, rawPacket) = await PacketFraming.ReadFramedMessageAsync(stream, ct);
                    if (receivedMessage == null || rawPacket == null)
                        break;
                }
                else
                {
                    int bytesRead = await stream.ReadAsync(rawBuffer, ct);
                    if (bytesRead == 0)
                        break;

                    rawPacket = rawBuffer.AsSpan(0, bytesRead).ToArray();
                    receivedMessage = Encoding.UTF8.GetString(rawPacket);
                }

                Log($"[클라이언트 수신 <- {remote}] ({rawPacket.Length}B): {receivedMessage}");
                OnPacketTransferred?.Invoke(new SocketPacketEventArgs("RX", remote, receivedMessage, rawPacket, framedMode));
            }
        }
        catch (OperationCanceledException)
        {
            // 정상 종료
        }
        catch (IOException)
        {
            Log("[클라이언트 알림] 서버와의 연결이 끊어졌습니다.");
        }
        catch (Exception ex)
        {
            Log($"[클라이언트 수신 오류] {ex.Message}");
        }
        finally
        {
            if (_client != null)
            {
                try { _client.Close(); } catch { }
                _client = null;
                OnConnectionStateChanged?.Invoke(false);
                Log("[클라이언트] 서버 연결이 해제되었습니다.");
            }
        }
    }

    private void Log(string msg) => OnLog?.Invoke($"[{DateTime.Now:HH:mm:ss.fff}] {msg}");

    public async ValueTask DisposeAsync()
    {
        await DisconnectAsync();
        _cts?.Dispose();
    }
}


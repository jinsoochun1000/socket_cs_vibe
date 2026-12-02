using System.Buffers.Binary;
using System.Text;

namespace TcpSocketTutorial.Core;

/// <summary>
/// [Step 4: 메시지 프레이밍 (Message Framing)]
/// TCP는 '메시지 경계'가 없는 바이트 스트림(Byte Stream) 프로토콜입니다.
/// 따라서 한 번 Send() 했다고 상대방이 한 번의 Receive()로 정확히 그만큼만 받는다는 보장이 없습니다.
/// (패킷 분할 Fragmentation 또는 패킷 병합 Coalescing/Sticky Packet 발생 가능)
///
/// 이를 해결하는 대표적인 기법이 '길이 접두사 프레이밍(Length-Prefixed Framing)'입니다:
/// [4바이트 길이 헤더 (Big-Endian Int32)] + [N바이트 페이로드 (UTF-8 문자열 등)]
/// </summary>
public static class PacketFraming
{
    public const int HeaderSize = 4;
    public const int MaxPacketSize = 10 * 1024 * 1024; // 최대 10MB 제한 (비정상 패킷 방어)

    /// <summary>
    /// 문자열 메시지를 [4바이트 길이 헤더 + UTF-8 바이트 배열] 패킷으로 인코딩합니다.
    /// </summary>
    public static byte[] EncodeMessage(string message)
    {
        byte[] payload = Encoding.UTF8.GetBytes(message);
        byte[] packet = new byte[HeaderSize + payload.Length];

        // 네트워크 바이트 오더(Big-Endian)로 4바이트 길이를 기록합니다.
        BinaryPrimitives.WriteInt32BigEndian(packet.AsSpan(0, HeaderSize), payload.Length);
        Buffer.BlockCopy(payload, 0, packet, HeaderSize, payload.Length);

        return packet;
    }

    /// <summary>
    /// 스트림에서 정확히 requestedBytes 만큼의 바이트를 읽을 때까지 반복해서 읽습니다.
    /// 연결이 종료되면 null을 반환합니다.
    /// </summary>
    public static async Task<byte[]?> ReadExactlyAsync(Stream stream, int requestedBytes, CancellationToken ct = default)
    {
        byte[] buffer = new byte[requestedBytes];
        int totalRead = 0;

        while (totalRead < requestedBytes)
        {
            int bytesRead = await stream.ReadAsync(buffer.AsMemory(totalRead, requestedBytes - totalRead), ct);
            if (bytesRead == 0)
            {
                // 상대방이 연결을 정상 종료(FIN)함
                return null;
            }
            totalRead += bytesRead;
        }

        return buffer;
    }

    /// <summary>
    /// 스트림에서 길이 접두사(4바이트)를 먼저 읽고, 그 길이만큼 페이로드를 정확히 읽어 문자열로 반환합니다.
    /// </summary>
    public static async Task<(string? Message, byte[]? RawPacket)> ReadFramedMessageAsync(Stream stream, CancellationToken ct = default)
    {
        // 1단계: 4바이트 길이 헤더 읽기
        byte[]? headerBytes = await ReadExactlyAsync(stream, HeaderSize, ct);
        if (headerBytes == null)
            return (null, null);

        int payloadLength = BinaryPrimitives.ReadInt32BigEndian(headerBytes);
        if (payloadLength < 0 || payloadLength > MaxPacketSize)
            throw new InvalidDataException($"유효하지 않은 패킷 길이입니다: {payloadLength} bytes");

        if (payloadLength == 0)
            return (string.Empty, headerBytes);

        // 2단계: 헤더에 명시된 길이만큼 페이로드 읽기
        byte[]? payloadBytes = await ReadExactlyAsync(stream, payloadLength, ct);
        if (payloadBytes == null)
            return (null, null);

        byte[] fullPacket = new byte[HeaderSize + payloadLength];
        Buffer.BlockCopy(headerBytes, 0, fullPacket, 0, HeaderSize);
        Buffer.BlockCopy(payloadBytes, 0, fullPacket, HeaderSize, payloadLength);

        string message = Encoding.UTF8.GetString(payloadBytes);
        return (message, fullPacket);
    }

    /// <summary>
    /// 바이트 배열을 학습용 Hex + ASCII 덤프 문자열로 변환합니다. (예: "00 00 00 05 48 65 6C 6C 6F | ....Hello")
    /// </summary>
    public static string ToHexViewerString(byte[] data, int maxBytes = 64)
    {
        if (data == null || data.Length == 0)
            return "(empty)";

        int count = Math.Min(data.Length, maxBytes);
        var hexBuilder = new StringBuilder(count * 3);
        var asciiBuilder = new StringBuilder(count);

        for (int i = 0; i < count; i++)
        {
            byte b = data[i];
            hexBuilder.AppendFormat("{0:X2} ", b);
            asciiBuilder.Append(b >= 32 && b <= 126 ? (char)b : '.');
        }

        if (data.Length > maxBytes)
        {
            hexBuilder.Append("... ");
            asciiBuilder.Append("...");
        }

        return $"{hexBuilder.ToString().TrimEnd()} | {asciiBuilder}";
    }
}


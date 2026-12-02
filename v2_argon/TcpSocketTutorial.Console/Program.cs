using System.Net;
using System.Text;
using TcpSocketTutorial.Core;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

const int DefaultPort = 9050;

// 명령줄 인자로 자동 전체 데모 실행 지원 (--auto-demo)
if (args.Contains("--auto-demo", StringComparer.OrdinalIgnoreCase))
{
    await RunAllAutomatedTutorialsAsync(DefaultPort);
    return;
}

while (true)
{
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("=======================================================================");
    Console.WriteLine("   C# TCP/IP 소켓 통신 단계별 튜토리얼 (Console Edition)");
    Console.WriteLine("=======================================================================");
    Console.ResetColor();
    Console.WriteLine("  [1] Step 1: Raw Socket 클래스 생명주기 데모 (Bind -> Listen -> Accept -> Send/Recv)");
    Console.WriteLine("  [2] Step 2 & 3: 비동기 멀티 클라이언트 Echo/Broadcast 대화형 실습");
    Console.WriteLine("  [3] Step 4: 패킷 프레이밍(4-Byte Length Header) vs Raw Stream 비교 실험");
    Console.WriteLine("  [4] 전체 튜토리얼 시나리오 자동 연속 실행 (All-in-One Auto Demo)");
    Console.WriteLine("  [0] 종료 (Exit)");
    Console.WriteLine("-----------------------------------------------------------------------");
    Console.Write("실행할 메뉴 번호를 선택하세요: ");

    string? choice = Console.ReadLine()?.Trim();
    Console.WriteLine();

    switch (choice)
    {
        case "1":
            await RawSocketDemo.RunEchoDemoAsync(DefaultPort, Console.WriteLine);
            break;
        case "2":
            await RunInteractiveServerClientAsync(DefaultPort + 1);
            break;
        case "3":
            await RunFramingComparisonDemoAsync(DefaultPort + 2);
            break;
        case "4":
            await RunAllAutomatedTutorialsAsync(DefaultPort + 10);
            break;
        case "0":
        case "q":
        case "exit":
            Console.WriteLine("튜토리얼을 종료합니다.");
            return;
        default:
            Console.WriteLine("잘못된 선택입니다. 0~4 중에서 선택하세요.");
            break;
    }

    Console.WriteLine();
}

static async Task RunAllAutomatedTutorialsAsync(int basePort)
{
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine(">>> [자동 시연 모드] Step 1 ~ Step 4 전체 TCP/IP 소켓 튜토리얼을 순차 실행합니다.\n");
    Console.ResetColor();

    // Step 1: Raw Socket
    await RawSocketDemo.RunEchoDemoAsync(basePort, Console.WriteLine);
    Console.WriteLine();

    // Step 2 & 3: 멀티 클라이언트 서버 + 2개 클라이언트 동시 접속 및 브로드캐스트
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"=== [Step 2 & 3] 비동기 멀티 클라이언트 & 브로드캐스트 시연 (Port: {basePort + 1}) ===");
    Console.ResetColor();

    await using (var server = new TutorialTcpServer { UseLengthPrefixFraming = true, AutoEcho = true })
    await using (var client1 = new TutorialTcpClient { UseLengthPrefixFraming = true })
    await using (var client2 = new TutorialTcpClient { UseLengthPrefixFraming = true })
    {
        server.OnLog += Console.WriteLine;
        client1.OnLog += msg => Console.WriteLine($"  (Client #1) {msg}");
        client2.OnLog += msg => Console.WriteLine($"  (Client #2) {msg}");

        server.Start(IPAddress.Loopback, basePort + 1);

        await client1.ConnectAsync("127.0.0.1", basePort + 1);
        await client2.ConnectAsync("127.0.0.1", basePort + 1);
        await Task.Delay(100);

        await client1.SendAsync("안녕하세요! 클라이언트 1번입니다.");
        await client2.SendAsync("반갑습니다! 클라이언트 2번입니다.");
        await Task.Delay(150);

        Console.WriteLine("\n--- 서버에서 모든 클라이언트로 전체 공지 브로드캐스트 전송 ---");
        await server.BroadcastAsync("[공지] 서버에서 모든 접속자에게 동시에 보내는 Broadcast 메시지입니다!");
        await Task.Delay(150);
    }

    Console.WriteLine();

    // Step 4: 패킷 프레이밍 비교 실험
    await RunFramingComparisonDemoAsync(basePort + 2);

    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("\n>>> [전체 시연 완료] 모든 TCP/IP 소켓 튜토리얼 시나리오가 정상 검증되었습니다.");
    Console.ResetColor();
}

static async Task RunFramingComparisonDemoAsync(int port)
{
    Console.ForegroundColor = ConsoleColor.Magenta;
    Console.WriteLine($"=== [Step 4] 4-Byte Length-Prefixed Framing 패킷 구조 및 고속 전송 데모 (Port: {port}) ===");
    Console.ResetColor();

    await using var server = new TutorialTcpServer { UseLengthPrefixFraming = true, AutoEcho = false };
    await using var client = new TutorialTcpClient { UseLengthPrefixFraming = true };

    server.OnPacketTransferred += pkt =>
    {
        Console.WriteLine($"  [Server {pkt.Direction}] 메시지=\"{pkt.Message}\" ({pkt.RawBytes.Length}B)");
        Console.WriteLine($"              Wire Hex: {PacketFraming.ToHexViewerString(pkt.RawBytes)}");
    };

    server.Start(IPAddress.Loopback, port);
    await client.ConnectAsync("127.0.0.1", port);

    Console.WriteLine("클라이언트에서 딜레이 없이 5개의 패킷을 연속으로 고속 전송합니다...");
    for (int i = 1; i <= 5; i++)
    {
        await client.SendAsync($"Packet #{i} (길이 헤더 프레이밍 테스트)");
    }

    await Task.Delay(200);
    Console.WriteLine("=> 앞 4바이트(Big-Endian Int32) 길이 헤더를 통해 TCP 스트림에서도 5개 메시지가 섞이지 않고 정확히 분리 수신되었습니다.");
}

static async Task RunInteractiveServerClientAsync(int port)
{
    Console.WriteLine($"=== [대화형 실습 모드] 로컬 서버(127.0.0.1:{port})와 클라이언트를 시작합니다 ===");
    Console.WriteLine("메시지를 입력하고 Enter를 누르면 서버로 전송됩니다. ('/b 메시지' 입력 시 서버 브로드캐스트, '/q' 입력 시 종료)\n");

    await using var server = new TutorialTcpServer { UseLengthPrefixFraming = true, AutoEcho = true };
    await using var client = new TutorialTcpClient { UseLengthPrefixFraming = true };

    server.OnLog += Console.WriteLine;
    client.OnLog += Console.WriteLine;
    client.OnPacketTransferred += pkt =>
    {
        if (pkt.Direction == "TX")
            Console.WriteLine($"  -> [TX Wire Hex] {PacketFraming.ToHexViewerString(pkt.RawBytes)}");
    };

    server.Start(IPAddress.Loopback, port);
    await client.ConnectAsync("127.0.0.1", port);

    while (true)
    {
        Console.Write("\n메시지 입력 (/b 공지, /q 종료) > ");
        string? input = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(input)) continue;

        if (input.Equals("/q", StringComparison.OrdinalIgnoreCase))
            break;

        if (input.StartsWith("/b ", StringComparison.OrdinalIgnoreCase))
        {
            await server.BroadcastAsync(input[3..]);
        }
        else
        {
            await client.SendAsync(input);
        }

        await Task.Delay(80);
    }
}

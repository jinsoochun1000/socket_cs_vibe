using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace ConsoleClient
{
    internal class Program
    {
        static void Main(string[] args)
        {
            // (1) 소켓 객체 생성 (TCP 소켓)
            Socket sock = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

            try
            {
                // (2) 서버에 연결
                var ep = new IPEndPoint(IPAddress.Parse("127.0.0.1"), 7000);
                sock.Connect(ep);

                string cmd;
                byte[] receiverBuff = new byte[8192];

                Console.WriteLine("Connected... Enter Q to exit");

                // Q 를 누를 때까지 계속 Echo 실행
                // ReadLine은 Ctrl+Z(EOF)에서 null을 반환한다.
                while ((cmd = Console.ReadLine()) != null && cmd != "Q")
                {
                    byte[] buff = Encoding.UTF8.GetBytes(cmd);

                    // (3) 서버에 데이타 전송 (일부만 전송되면 나머지를 이어서 보낸다)
                    int offset = 0;
                    while (offset < buff.Length)
                    {
                        int sent = sock.Send(buff, offset, buff.Length - offset, SocketFlags.None);
                        if (sent == 0)
                        {
                            throw new SocketException((int)SocketError.ConnectionReset);
                        }

                        offset += sent;
                    }

                    // (4) 서버에서 데이타 수신
                    int n = sock.Receive(receiverBuff);
                    if (n == 0)
                    {
                        Console.WriteLine("서버가 연결을 종료했습니다.");
                        break;
                    }

                    string data = Encoding.UTF8.GetString(receiverBuff, 0, n);
                    Console.WriteLine(data);
                }
            }
            catch (SocketException ex)
            {
                Console.WriteLine($"소켓 오류: {ex.SocketErrorCode} - {ex.Message}");
            }
            finally
            {
                // (5) 소켓 닫기
                try
                {
                    if (sock.Connected)
                    {
                        sock.Shutdown(SocketShutdown.Both); // 송/수신 채널 모두 종료 통보
                    }
                }
                catch (SocketException)
                {
                    // 이미 끊긴 연결에서 Shutdown이 실패해도 Close는 수행한다.
                }

                sock.Close();   // 리소스 해제
                                // 또는 sock.Dispose(); 도 동일 효과 (Close 내부에서 Dispose 호출)
                Console.WriteLine("소켓이 정상적으로 닫혔습니다.");
            }
        }
    }
}

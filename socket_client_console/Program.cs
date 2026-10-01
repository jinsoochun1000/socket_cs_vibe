using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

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

                string cmd = string.Empty;
                byte[] receiverBuff = new byte[8192];

                Console.WriteLine("Connected... Enter Q to exit");

                // Q 를 누를 때까지 계속 Echo 실행
                while ((cmd = Console.ReadLine()) != "Q")
                {
                    byte[] buff = Encoding.UTF8.GetBytes(cmd);

                    // (3) 서버에 데이타 전송
                    sock.Send(buff, SocketFlags.None);

                    // (4) 서버에서 데이타 수신
                    int n = sock.Receive(receiverBuff);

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
                if (sock.Connected)
                {
                    sock.Shutdown(SocketShutdown.Both); // 송/수신 채널 모두 종료 통보
                }
                sock.Close();   // 리소스 해제
                                // 또는 sock.Dispose(); 도 동일 효과 (Close 내부에서 Dispose 호출)
                Console.WriteLine("소켓이 정상적으로 닫혔습니다.");
            }
        }
    }
}

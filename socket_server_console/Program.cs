using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ConsoleServer
{
    internal class Program
    {
        static void Main(string[] args)
        {
            // (1) 소켓 객체 생성 (TCP 소켓)
            Socket sock = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

            try
            {
                // (2) 포트에 바인드
                IPEndPoint ep = new IPEndPoint(IPAddress.Any, 7000);
                sock.Bind(ep);

                // (3) 포트 Listening 시작
                sock.Listen(10);
                Console.WriteLine("서버 시작... 대기 중");

                while (true)
                {
                    // (4) 연결 수락 (블로킹) — 클라이언트가 올 때마다 반복
                    Socket clientSock = sock.Accept();
                    Console.WriteLine($"클라이언트 접속: {clientSock.RemoteEndPoint}");
                    // 각 클라이언트를 별도 스레드에서 처리 (동시 접속 지원)
                    var thread = new Thread(() => HandleClient(clientSock));
                    thread.IsBackground = true;
                    thread.Start();
                }
            }
            finally
            {
                sock.Close();
            }
        }

        static void HandleClient(Socket clientSock)
        {
            byte[] buff = new byte[8192];
            try
            {
                while (true)
                {
                    // (5) 소켓 수신
                    int n = clientSock.Receive(buff);
                    if (n == 0)
                    {
                        // 클라이언트가 연결을 정상 종료
                        Console.WriteLine($"클라이언트 연결 종료: {clientSock.RemoteEndPoint}");
                        break;
                    }
                    string data = Encoding.UTF8.GetString(buff, 0, n);
                    Console.WriteLine($"[수신] {data}");
                    // (6) 소켓 송신 (echo)
                    clientSock.Send(buff, 0, n, SocketFlags.None);
                }
            }
            catch (SocketException ex)
            {
                Console.WriteLine($"소켓 오류: {ex.SocketErrorCode} - {ex.Message}");
            }
            finally
            {
                // (7) 소켓 닫기
                clientSock.Shutdown(SocketShutdown.Both);
                clientSock.Close();
            }
        }
    }
}

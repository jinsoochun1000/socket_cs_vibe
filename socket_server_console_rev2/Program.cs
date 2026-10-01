using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace ConsoleServer
{
    internal class Program
    {
        static readonly object _gate = new object();
        static readonly List<Socket> _clients = new List<Socket>();
        static readonly List<Thread> _workers = new List<Thread>();
        static volatile bool _running = true;

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            // (1) 소켓 객체 생성 (TCP 소켓)
            Socket sock = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

            Console.CancelKeyPress += (sender, e) =>
            {
                e.Cancel = true;
                _running = false;
                CloseSocket(sock);
            };

            try
            {
                // 직전 프로세스가 포트를 놓은 뒤 바로 다시 바인드할 수 있게 한다.
                sock.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ExclusiveAddressUse, false);
                sock.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);

                // (2) 포트에 바인드
                IPEndPoint ep = new IPEndPoint(IPAddress.Any, 7000);
                sock.Bind(ep);

                // (3) 포트 Listening 시작
                sock.Listen(10);
                Console.WriteLine("서버 시작... 대기 중");

                while (_running)
                {
                    try
                    {
                        // (4) 연결 수락 (블로킹) — 클라이언트가 올 때마다 반복
                        Socket clientSock = sock.Accept();
                        if (!_running)
                        {
                            CloseSocket(clientSock);
                            break;
                        }

                        EndPoint remote = clientSock.RemoteEndPoint;
                        Console.WriteLine($"클라이언트 접속: {remote}");

                        var thread = new Thread(() => HandleClient(clientSock, remote));
                        thread.IsBackground = true;
                        lock (_gate)
                        {
                            _clients.Add(clientSock);
                            _workers.Add(thread);
                        }
                        thread.Start();
                    }
                    catch (SocketException) when (!_running)
                    {
                        break;
                    }
                    catch (ObjectDisposedException) when (!_running)
                    {
                        break;
                    }
                }
            }
            finally
            {
                _running = false;
                CloseSocket(sock);
                CloseAllClients();

                Thread[] workers;
                lock (_gate)
                {
                    workers = _workers.ToArray();
                }
                foreach (Thread worker in workers)
                {
                    worker.Join(TimeSpan.FromSeconds(2));
                }

                Console.WriteLine("서버 종료");
            }
        }

        static void HandleClient(Socket clientSock, EndPoint remote)
        {
            byte[] buff = new byte[8192];
            try
            {
                while (_running)
                {
                    // (5) 소켓 수신
                    int n = clientSock.Receive(buff);
                    if (n == 0)
                    {
                        // 클라이언트가 연결을 정상 종료
                        Console.WriteLine($"클라이언트 연결 종료: {remote}");
                        break;
                    }
                    string data = Encoding.UTF8.GetString(buff, 0, n);
                    Console.WriteLine($"[수신] {data}");
                    // (6) 소켓 송신 (echo) — Send는 요청보다 적게 보낼 수 있다
                    SendAll(clientSock, buff, n);
                }
            }
            catch (SocketException ex) when (IsExpectedShutdown(ex))
            {
            }
            catch (ObjectDisposedException) when (!_running)
            {
            }
            catch (SocketException ex)
            {
                Console.WriteLine($"소켓 오류: {ex.SocketErrorCode} - {ex.Message}");
            }
            finally
            {
                lock (_gate)
                {
                    _clients.Remove(clientSock);
                }
                // (7) 소켓 닫기
                CloseSocket(clientSock);
            }
        }

        static void SendAll(Socket socket, byte[] buffer, int count)
        {
            int offset = 0;
            while (offset < count)
            {
                int sent = socket.Send(buffer, offset, count - offset, SocketFlags.None);
                if (sent == 0)
                    throw new SocketException((int)SocketError.ConnectionReset);
                offset += sent;
            }
        }

        static bool IsExpectedShutdown(SocketException ex)
        {
            if (!_running)
                return true;

            switch (ex.SocketErrorCode)
            {
                case SocketError.Interrupted:
                case SocketError.OperationAborted:
                case SocketError.Shutdown:
                    return true;
                default:
                    return false;
            }
        }

        static void CloseAllClients()
        {
            Socket[] snapshot;
            lock (_gate)
            {
                snapshot = _clients.ToArray();
            }
            foreach (Socket client in snapshot)
            {
                CloseSocket(client);
            }
        }

        static void CloseSocket(Socket socket)
        {
            if (socket == null)
                return;

            try
            {
                socket.Shutdown(SocketShutdown.Both);
            }
            catch (SocketException)
            {
            }
            catch (ObjectDisposedException)
            {
            }

            try
            {
                socket.Close();
            }
            catch (ObjectDisposedException)
            {
            }
        }
    }
}

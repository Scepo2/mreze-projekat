using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace StampacKlijent
{
    internal class Program
    {
        private const string ServerIp = "127.0.0.1";
        private const int ServerPort = 50001;

        private static string status = "Slobodan";

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            string id = args.Length > 0 ? args[0] : "1";

            Socket clientSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            try
            {
                if (args.Length == 3)
                    clientSocket.Bind(new IPEndPoint(IPAddress.Parse(args[1]), int.Parse(args[2])));

                clientSocket.Connect(new IPEndPoint(IPAddress.Parse(ServerIp), ServerPort));
                clientSocket.Send(Encoding.UTF8.GetBytes("Štampač " + id + " je uspješno povezan"));
                Console.WriteLine("Štampač " + id + " je povezan na server.");
            }
            catch (SocketException ex)
            {
                Console.WriteLine("Povezivanje nije uspjelo: " + ex.Message);
                Console.ReadLine();
                clientSocket.Close();
                return;
            }

            CekajPoruke(clientSocket, id);
            clientSocket.Close();
        }

        static void CekajPoruke(Socket clientSocket, string id)
        {
            byte[] buffer = new byte[1024];

            try
            {
                while (true)
                {
                    if (!clientSocket.Poll(1000 * 1000, SelectMode.SelectRead))
                        continue;

                    int brojBajtova = clientSocket.Receive(buffer);
                    if( brojBajtova == 0)
                    {
                        Console.WriteLine("Server je zatvorio vezu.");
                        break;
                    }

                    string poruka = Encoding.UTF8.GetString(buffer, 0, brojBajtova);
                    Console.WriteLine("Primljeno: " + poruka);

                    if(poruka == "Status")
                    {
                        string odgovor = "Stampac " + id + " - status: " + status;
                        clientSocket.Send(Encoding.UTF8.GetBytes(odgovor));
                        Console.WriteLine("Poslato: " + odgovor);
                    }
                }
            }
            catch (SocketException ex)
            {
                Console.WriteLine("Veza sa serverom je prekinuta: " + ex.SocketErrorCode);
            }
        }
    }
}

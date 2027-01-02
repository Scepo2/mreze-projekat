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
                Console.WriteLine("Štampač " + id + " je povezan na server. Enter za kraj.");
            }
            catch (SocketException ex)
            {
                Console.WriteLine("Povezivanje nije uspjelo: " + ex.Message);
            }

            Console.ReadLine();
            clientSocket.Close();
        }
    }
}

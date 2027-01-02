using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace RobotKlijent
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Console.Write("IP adresa robota: ");
            string ip = Console.ReadLine();
            Console.Write("Port robota: ");
            int port = int.Parse(Console.ReadLine());

            Socket robotSocket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            IPEndPoint robotEndPoint = new IPEndPoint(IPAddress.Parse(ip),port);
            robotSocket.Bind(robotEndPoint);
            Console.WriteLine("Robot ceka komande na {0}", robotEndPoint);

            byte[] buffer = new byte[1024];

            while(true)
            {
                EndPoint serverEndPoint = new IPEndPoint(IPAddress.Any, 0);

                try
                {
                    int brojBajtova = robotSocket.ReceiveFrom(buffer, ref serverEndPoint);
                    string komanda = Encoding.UTF8.GetString(buffer, 0, brojBajtova);
                    Console.WriteLine("Primljeno od {0}: {1}", serverEndPoint, komanda);

                    string odgovor = IzvrsiKomandu(komanda);

                    robotSocket.SendTo(Encoding.UTF8.GetBytes(odgovor), serverEndPoint);

                    Console.WriteLine("Poslato: {0}", odgovor);
                }
                catch (SocketException ex)
                {
                    Console.WriteLine("Greska: {0}", ex.SocketErrorCode);
                }
            }
        }

        static string IzvrsiKomandu(string komanda)
        {
            if(komanda == "Pokreni")
            {
                return "Robot je pokrenut";
            }
            else if (komanda == "Zaustavi")
            {
                return "Robot je zaustavljen";
            }
            else
            {
                return "Nepoznata komanda";
            }
        }
    }
}

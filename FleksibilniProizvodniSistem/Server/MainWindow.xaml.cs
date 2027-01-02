using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Windows;
using System.Windows.Threading;

namespace Server
{
    public partial class MainWindow : Window
    {
        private const string ROBOT_IP = "127.0.0.1";
        private const int ROBOT_PORT = 50010;

        private Socket udpSocket;
        private DispatcherTimer tajmer;

        public MainWindow()
        {
            InitializeComponent();

            udpSocket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            udpSocket.Bind(new IPEndPoint(IPAddress.Any, 0));
            udpSocket.Blocking = false;

            tajmer = new DispatcherTimer();
            tajmer.Interval = TimeSpan.FromMilliseconds(100);
            tajmer.Tick += Tajmer_Tick;
            tajmer.Start();
        }

        private void btnPokreniRobota_Click(object sender, RoutedEventArgs e)
        {
            PosaljiRobotu("Pokreni");
        }
        private void btnZaustaviRobota_Click(object sender, RoutedEventArgs e)
        {
            PosaljiRobotu("Zaustavi");
        }

        private void PosaljiRobotu(string komanda)
        {
            try
            {
                IPEndPoint robotEndPoint = new IPEndPoint(IPAddress.Parse(ROBOT_IP), ROBOT_PORT);
                udpSocket.SendTo(Encoding.UTF8.GetBytes(komanda), robotEndPoint);
                UpisiUDnevnik("Poslato robotu: " + komanda);
            }
            catch(SocketException ex)
            {
                UpisiUDnevnik("Greska pri slanju robotu: " + ex.SocketErrorCode);
            }
        }

        private void Tajmer_Tick(object sender, EventArgs e)
        {
            PrimiOdRobota();
        }

        private void PrimiOdRobota()
        {
            try
            {
                if(udpSocket.Poll(0,SelectMode.SelectRead))
                {
                    byte[] buffer = new byte[1024];
                    EndPoint robotEndPoint = new IPEndPoint(IPAddress.Any, 0);

                    int brojBajtova = udpSocket.ReceiveFrom(buffer, ref robotEndPoint);

                    string odgovor = Encoding.UTF8.GetString(buffer, 0, brojBajtova);
                    UpisiUDnevnik("Robot " + robotEndPoint + ": " + odgovor);
                }
            }
            catch (SocketException ex)
            {
                if(ex.SocketErrorCode == SocketError.ConnectionReset)
                {
                    UpisiUDnevnik("Robot nije dostupan. Da li je pokrenut?");
                }
                else
                {
                    UpisiUDnevnik("Greska pri prijemu od robota: " + ex.SocketErrorCode);
                }
            }
        }

        private void UpisiUDnevnik(string tekst)
        {
            lstDnevnik.Items.Add(DateTime.Now.ToString("HH:mm:ss") + " " + tekst);
        }
    }
}
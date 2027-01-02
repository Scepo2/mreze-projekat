using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Server
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private const int TcpPort = 50001;
        private Socket listenSocket;
        private readonly List<Socket> stampaci = new List<Socket>();

        private const string ROBOT_IP = "127.0.0.1";
        private const int ROBOT_PORT = 50010;

        private Socket udpSocket;
        private DispatcherTimer tajmer;

        public MainWindow()
        {
            InitializeComponent();
            btnPokreniSistem.Click += PokreniSistem;
            btnDodajStampac.Click += DodajStampac;

            udpSocket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            udpSocket.Bind(new IPEndPoint(IPAddress.Any, 0));
            udpSocket.Blocking = false;

            tajmer = new DispatcherTimer();
            tajmer.Interval = TimeSpan.FromMilliseconds(100);
            tajmer.Tick += Tajmer_Tick;
            tajmer.Start();
        }

        private void PokreniSistem(object sender, RoutedEventArgs e)
        {
            listenSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            try
            {
                listenSocket.Bind(new IPEndPoint(IPAddress.Any, TcpPort));
                listenSocket.Listen(10);
                listenSocket.Blocking = false;

                DispatcherTimer tajmer = new DispatcherTimer();
                tajmer.Interval = TimeSpan.FromMilliseconds(100);
                tajmer.Tick += ProvjeriUticnice;
                tajmer.Start();

                btnPokreniSistem.IsEnabled = false;
                lstDnevnik.Items.Insert(0, "Server sluša na TCP portu " + TcpPort);
            }
            catch (SocketException ex)
            {
                listenSocket.Close();
                lstDnevnik.Items.Insert(0, "Server nije pokrenut: " + ex.Message);
            }
        }

        private void DodajStampac(object sender, RoutedEventArgs e)
        {
            if (btnPokreniSistem.IsEnabled)
            {
                lstDnevnik.Items.Insert(0, "Prvo pokrenite sistem.");
                return;
            }

            if (!int.TryParse(txtStampacId.Text, out int id)
                || !IPAddress.TryParse(txtStampacIp.Text, out IPAddress ip)
                || !int.TryParse(txtStampacPort.Text, out int port) || port < 1 || port > 65535)
            {
                lstDnevnik.Items.Insert(0, "Neispravan ID, IP adresa ili port štampača.");
                return;
            }

            Process stampacProces = new Process();
            stampacProces.StartInfo.FileName = AppDomain.CurrentDomain.BaseDirectory
                + @"..\..\..\StampacKlijent\bin\Debug\StampacKlijent.exe";
            stampacProces.StartInfo.Arguments = $"{id} {ip} {port}";
            try
            {
                stampacProces.Start();
                lstDnevnik.Items.Insert(0, $"Pokrenut štampač {id} ({ip}:{port})");
            }
            catch (Win32Exception ex)
            {
                lstDnevnik.Items.Insert(0, "Štampač nije pokrenut: " + ex.Message);
            }
        }

        private void ProvjeriUticnice(object sender, EventArgs e)
        {
            try
            {
                if (listenSocket.Poll(0, SelectMode.SelectRead))
                {
                    Socket acceptedSocket = listenSocket.Accept();
                    acceptedSocket.Blocking = false;
                    stampaci.Add(acceptedSocket);
                    lstDnevnik.Items.Insert(0, "Štampač povezan: " + acceptedSocket.RemoteEndPoint);
                }
            }
            catch (SocketException ex)
            {
                lstDnevnik.Items.Insert(0, "Greška pri povezivanju: " + ex.Message);
            }

            foreach (Socket stampac in stampaci.ToList())
                PrimiPoruku(stampac);
        }

        private void PrimiPoruku(Socket stampac)
        {
            try
            {
                if (!stampac.Poll(0, SelectMode.SelectRead))
                    return;

                // shortcut: jedan Receive = jedna poruka, dužina ispred poruke dolazi sa serijalizacijom (Zad 5)
                byte[] buffer = new byte[1024];
                int bytesReceived = stampac.Receive(buffer);
                if (bytesReceived > 0)
                {
                    lstDnevnik.Items.Insert(0, stampac.RemoteEndPoint + ": " + Encoding.UTF8.GetString(buffer, 0, bytesReceived));
                    return;
                }
            }
            catch (SocketException ex)
            {
                lstDnevnik.Items.Insert(0, "Greška pri prijemu: " + ex.Message);
            }

            lstDnevnik.Items.Insert(0, "Štampač isključen: " + stampac.RemoteEndPoint);
            stampaci.Remove(stampac);
            stampac.Close();
        }

        private void btnProveriStatus_Click(object sender, RoutedEventArgs e)
        {
            if(stampaci.Count == 0)
            {
                UpisiUDnevnik("Nema povezanih stampaca.");
                return;
            }

            foreach (Socket stampac in stampaci)
            {
                try
                {
                    stampac.Send(Encoding.UTF8.GetBytes("Status"));
                    UpisiUDnevnik("Upit za status poslat: " + stampac.RemoteEndPoint);
                }
                catch (SocketException ex)
                {
                    UpisiUDnevnik("Greska pri slanju stampacu: " + ex.SocketErrorCode);
                }
            }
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
            catch (SocketException ex)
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
                if (udpSocket.Poll(0, SelectMode.SelectRead))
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
                if (ex.SocketErrorCode == SocketError.ConnectionReset)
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
            lstDnevnik.Items.Insert(0, DateTime.Now.ToString("HH:mm:ss") + "  " + tekst);
        }
    }
}

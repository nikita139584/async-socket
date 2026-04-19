using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using static System.Runtime.InteropServices.JavaScript.JSType;

class Server
{
    private const int DEFAULT_BUFLEN = 512;
    private const int DEFAULT_PORT = 27015;

    // черга тепер зберігає точну кількість отриманих байт !!!
    private static ConcurrentQueue<(Socket client, byte[] data, int length)> messageQueue = new ConcurrentQueue<(Socket, byte[], int)>();

    static async Task Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.Title = "SERVER SIDE";
        Console.WriteLine("Процес сервера запущено!");

        try
        {
            var ipAddress = IPAddress.Any;
            var localEndPoint = new IPEndPoint(ipAddress, DEFAULT_PORT);

            var listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            listener.Bind(localEndPoint);
            listener.Listen(10);
            Console.WriteLine("Починається прослуховування інформації від клієнта.\nБудь ласка, запустіть клієнтську програму!");

            var clientSocket = await listener.AcceptAsync();
            Console.WriteLine("Підключення з клієнтською програмою встановлено успішно!");

            listener.Close();

            // обробка повідомлень у окремому таску
            _ = ProcessMessages();

            var buffer = new byte[DEFAULT_BUFLEN];

            while (true)
            {
                int bytesReceived = await clientSocket.ReceiveAsync(buffer);
                if (bytesReceived > 0)
                {
                    // !!! копіюються тільки отримані байти
                    var messageBytes = new byte[bytesReceived];
                    Buffer.BlockCopy(buffer, 0, messageBytes, 0, bytesReceived);

                    messageQueue.Enqueue((clientSocket, messageBytes, bytesReceived));

                    var message = Encoding.UTF8.GetString(messageBytes);
                    //Console.WriteLine($"Додано повідомлення до черги: {message} ({bytesReceived} байт)");
                }
                else
                {
                    Console.WriteLine("Клієнт закрив з'єднання.");
                    break;
                }
            }

            clientSocket.Close();
            Console.WriteLine("Процес сервера завершує свою роботу!");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Сталася помилка: {ex.Message}");
        }
    }

    private static async Task ProcessMessages()
    {
        while (true)
        {
            if (messageQueue.TryDequeue(out var item))
            {
                var (clientSocket, data, length) = item;

                // !!! тут використовується точна довжина
                var message = Encoding.UTF8.GetString(data, 0, length);
                Console.WriteLine($"Процес клієнта надіслав повідомлення: {message}");
                var response = new string(message.Reverse().ToArray()); 
                var responseBytes = Encoding.UTF8.GetBytes(response);

                switch (message)
                {
                    case "Курс евро":
                        var euroexchangerate = ($"1 Евро = 51,92 ");
                        var euroexchangeratebytes = Encoding.UTF8.GetBytes(euroexchangerate);

                        await clientSocket.SendAsync(euroexchangeratebytes);
                        break;
                    case "Курс биткоина":
                        var bitcoinrate = ($"1 биткоин = 75 617,00 долларов" +
                            $"\n1 биткоин = 3 329 563,00 гривен");

                        var bitcoinratebytes = Encoding.UTF8.GetBytes(bitcoinrate);

                        await clientSocket.SendAsync(bitcoinratebytes);
                        break;
                    case "Текущая дата":
                        var Currentdate = DateTime.Now.Date.ToString("dd.MM.yyyy");

                        var Currentdatebytes = Encoding.UTF8.GetBytes(Currentdate);

                        await clientSocket.SendAsync(Currentdatebytes);
                        break;
                    default:
                        await clientSocket.SendAsync(responseBytes);
                        break;
                }
               

                //Console.WriteLine($"Процес сервера надсилає відповідь: {response}");
            }

            await Task.Delay(100); // трохи відпочиваємо перед перевіркою черги, бо інакше буде сильне навантаження на процесор
        }
    }
}

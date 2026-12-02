using System;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace RpslsClient
{
    class Program
    {
        static async Task Main()
        {
            Console.WriteLine("Камень-Ножницы-Бумага-Ящерица-Спок");
            Console.WriteLine("Фигуры: rock, paper, scissors, lizard, spock");
            Console.WriteLine("Команды: draw (ничья), surrender (сдаться)\n");

            var client = new TcpClient();
            await client.ConnectAsync("127.0.0.1", 8080);
            Console.WriteLine("Подключено!\n");

            var stream = client.GetStream();
            var reader = new StreamReader(stream);
            var writer = new StreamWriter(stream) { AutoFlush = true };

            // Читаем сообщения от сервера
            _ = Task.Run(async () =>
            {
                try
                {
                    while (true)
                    {
                        var msg = await reader.ReadLineAsync();
                        if (msg == null) break;
                        Console.WriteLine(msg);
                    }
                }
                catch { }
            });

            // Отправляем команду клиенту
            while (true)
            {
                var input = Console.ReadLine();
                if (input == null) break;
                await writer.WriteLineAsync(input);
            }

            client.Close();
        }
    }
}

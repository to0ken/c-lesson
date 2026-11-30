using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Messenger.Client;
using Messenger.Shared;

namespace Messenger.Client
{
    class Program
    {
        static async Task Main()
        {

            
            Console.Write("Введите ваше имя: ");
            string name = Console.ReadLine() ?? "User";

            Console.WriteLine("Выберите типы сообщений для подписки (через пробел):");
            Console.WriteLine("1. News (Новости)");
            Console.WriteLine("2. Tech (Технические)");
            Console.WriteLine("3. Sports (Спорт)");
            Console.Write("Ваш выбор (например: News Tech): ");
            
            var inputSubs = Console.ReadLine()?.Split(' ', StringSplitOptions.RemoveEmptyEntries) ?? Array.Empty<string>();
            var subs = new List<MessageType>();
            foreach (var s in inputSubs)
            {
                if (Enum.TryParse<MessageType>(s, true, out var type))
                    subs.Add(type);
            }

            var client = new ClientCore();

            client.OnMessageReceived += msg => Console.WriteLine($"\n[ВХОДЯЩЕЕ] {msg}");
            client.OnSystemMessage += msg => Console.WriteLine($"\n[СИСТЕМА] {msg}");
            client.OnDisconnected += () => Console.WriteLine("\n[СИСТЕМА] Соединение разорвано. Нажмите Enter для выхода.");

            Console.WriteLine("\nПодключение...");
            bool connected = await client.ConnectAsync("127.0.0.1", 8080, name, subs);

            if (connected)
            {
                Console.WriteLine("Вы подключены. Нажмите Enter для выхода.");
                Console.ReadLine();
            }

            client.Disconnect();
        }
    }
}

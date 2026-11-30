using System;
using System.Threading.Tasks;
using Messenger.Server;
using Messenger.Shared;
// 1 - 3
namespace Messenger.Server
{
    class Program
    {
        static async Task Main()
        {
            var server = new ServerCore();
            

            server.OnClientConnected += msg => Console.WriteLine($"[UI] {msg}");
            server.OnClientDisconnected += msg => Console.WriteLine($"[UI] {msg}");
            server.OnMessageSent += msg => Console.WriteLine($"[UI] {msg}");

            _ = server.StartAsync();


            Console.WriteLine("Формат отправки: [Тип] [Текст]");
            Console.WriteLine("Типы: News, Tech, Sports, Emergency");
            Console.WriteLine("Команда удаления: KICK [Имя_клиента]");
            Console.WriteLine("Пример: News Завтра собрание в 10:00");


            while (true)
            {
                var input = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(input)) continue;

                if (input.StartsWith("KICK ", StringComparison.OrdinalIgnoreCase))
                {
                    var name = input.Substring(5).Trim();
                    await server.KickClientAsync(name);
                }
                else
                {
                    var parts = input.Split(' ', 2);
                    if (parts.Length == 2 && Enum.TryParse<MessageType>(parts[0], true, out var type))
                    {
                        await server.BroadcastAsync(type, parts[1]);
                    }
                    else
                    {
                        Console.WriteLine("[UI] Ошибка формата. Используйте: [Тип] [Текст]");
                    }
                }
            }
        }
    }
}

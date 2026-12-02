using System;
using System.IO;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace app12
{
    class Program
    {
        static async Task Main()
        {

            Console.Write("Введите адрес сервера: ");
            string host = Console.ReadLine()?.Trim() ?? "127.0.0.1";
            
            try
            {
                using var client = new TcpClient();
                await client.ConnectAsync(host, 8080);
                using var reader = new StreamReader(client.GetStream());
                using var writer = new StreamWriter(client.GetStream()) { AutoFlush = true };

                while (true)
                {

                    string? serverMessage = await reader.ReadLineAsync();
                    if (serverMessage == null) break;
                    
                    Console.WriteLine(serverMessage);


                    if (serverMessage.Contains("Введите") 
                    {
                        Console.Write("> ");
                        string userInput = Console.ReadLine() ?? "";
                        
                        if (userInput.Trim().Equals("exit", StringComparison.OrdinalIgnoreCase))
                        {
                            await writer.WriteLineAsync("exit");
                            break;
                        }

                        await writer.WriteLineAsync(userInput);
                    }
                }
            }
            Console.ReadKey();
        }
    }
}

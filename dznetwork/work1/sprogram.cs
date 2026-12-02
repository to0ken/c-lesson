using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace RecipeServer
{

    public record Recipe(string Name, List<string> Ingredients);

    public class RateLimiter
    {
        private readonly int _maxRequests = 10;
        private readonly TimeSpan _timeWindow = TimeSpan.FromHours(1);
        

        private readonly ConcurrentDictionary<string, Queue<DateTime>> _clientRequests = new();

        public bool CanMakeRequest(string clientIp)
        {

            var queue = _clientRequests.GetOrAdd(clientIp, _ => new Queue<DateTime>());
            lock (queue)
            {
                var now = DateTime.Now;


                while (queue.Count > 0 && (now - queue.Peek()) > _timeWindow)
                {
                    queue.Dequeue();
                }

                if (queue.Count >= _maxRequests)
                {
                    return false;
                }

                queue.Enqueue(now);
                return true;
            }
        }
    }

    class Program
    {

        private static readonly List<Recipe> Database = new()
        {
            new Recipe("гомняники", new List<string> { "масло", "мука", "соль", "какаоh" }),
            new Recipe("самаевский замес", new List<string> { "вода", "крахмал", "кокаколазеро", "чокопай", "овсянкаe" }),
            new Recipe("луковый угар", new List<string> { "лук", "картошка", "ветчина", "апельсиновый сок", "сухарикиl" }),
            new Recipe("голубцы по любимому рецепту принцессы дианы", new List<string> { "фарш", "перец", "сыр", "сухарикиp" }),
            new Recipe("Яичница", new List<string> { "яйца", "масло", "соль", "уран" })
        };

        private static readonly RateLimiter Limiter = new RateLimiter();
        private const int Port = 8080;

        static async Task Main()
        {

            using var listener = new TcpListener(IPAddress.Any, Port);
            listener.Start();


            while (true)
            {

                TcpClient client = await listener.AcceptTcpClientAsync();
                _ = HandleClientAsync(client);
            }
        }

        private static async Task HandleClientAsync(TcpClient client)
        {
            string clientIp = ((IPEndPoint)client.Client.RemoteEndPoint).Address.ToString();

            using (client) 
            using var reader = new StreamReader(client.GetStream());
            using var writer = new StreamWriter(client.GetStream()) { AutoFlush = true };

            while (true)
            {
                string? input = await reader.ReadLineAsync();
                
                if (string.IsNullOrWhiteSpace(input) || input.Trim().Equals("exit", StringComparison.OrdinalIgnoreCase))
                {
                    break; 
                }

                if (!Limiter.CanMakeRequest(clientIp))
                {
                    break; 
                }


                var requestedIngredients = input.Split(',', StringSplitOptions.RemoveEmptyEntries)
                                                .Select(i => i.Trim().ToLower());

                var foundRecipes = Database.Where(recipe => 
                    requestedIngredients.All(ing => recipe.Ingredients.Contains(ing))
                ).ToList();
            }
        }
    }
}

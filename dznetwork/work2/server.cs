using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace RpslsServer
{
    enum Figure { Rock, Paper, Scissors, Lizard, Spock }

    class Program
    {
        static async Task Main()
        {
            var listener = new TcpListener(IPAddress.Any, 8080);
            listener.Start();


            var waitingPlayers = new List<TcpClient>();

            while (true)
            {
                var client = await listener.AcceptTcpClientAsync();
                _ = HandleClientAsync(client, waitingPlayers);
            }
        }

        static async Task HandleClientAsync(TcpClient client, List<TcpClient> waiting)
        {
            var stream = client.GetStream();
            var reader = new StreamReader(stream);
            var writer = new StreamWriter(stream) { AutoFlush = true };
            var mode = await reader.ReadLineAsync();
            var matchSize = int.Parse(await reader.ReadLineAsync());

            if (mode == "1")
            {
                await PlayHumanVsComputer(writer, reader, matchSize);
            }
            else if (mode == "2")
            {
                await PlayComputerVsComputer(writer, matchSize);
            }
            else if (mode == "3")
            {
                waiting.Add(client);


                while (waiting.Count < 2)
                    await Task.Delay(100);

                var opponent = waiting.First(c => c != client);
                waiting.Remove(client);
                waiting.Remove(opponent);

                var oppStream = opponent.GetStream();
                var oppReader = new StreamReader(oppStream);
                var oppWriter = new StreamWriter(oppStream) { AutoFlush = true };

                await PlayHumanVsHuman(writer, reader, oppWriter, oppReader, matchSize);
            }

            client.Close();
        }

        static async Task PlayHumanVsComputer(StreamWriter writer, StreamReader reader, int matchSize)
        {
            await writer.WriteLineAsync("Игра: Человек vs Компьютер");

            int matchP1 = 0, matchP2 = 0;
            var allFigures = new Dictionary<Figure, int>();

            for (int game = 1; game <= matchSize; game++)
            {
                await writer.WriteLineAsync($" Игра {game}/{matchSize}");
                int p1Score = 0, p2Score = 0;
                var gameStart = DateTime.Now;
                var rounds = new List<string>();

                for (int round = 1; round <= 5; round++)
                {
                    await writer.WriteLineAsync($"Раунд {round}/5. Счёт: {p1Score}-{p2Score}");
                    await writer.WriteLineAsync("Ваш ход (rock/paper/scissors/lizard/spock/draw/surrender):");

                    var input = (await reader.ReadLineAsync()).ToLower();

                    if (input == "surrender")
                    {
                        await writer.WriteLineAsync("Вы сдались. Игра окончена.");
                        p2Score = 5;
                        break;
                    }
                    if (input == "draw")
                    {
                        await writer.WriteLineAsync("Ничья принята. Игра окончена.");
                        break;
                    }

                    if (!Enum.TryParse<Figure>(input, true, out var p1Move))
                    {
                        await writer.WriteLineAsync("Неверный ход, пропускаем");
                        continue;
                    }

                    var p2Move = (Figure)Random.Shared.Next(5);
                    var result = Judge(p1Move, p2Move);

                    if (result == 1) p1Score++;
                    else if (result == 2) p2Score++;

                    rounds.Add($"Раунд {round}: {p1Move} vs {p2Move} = {(result == 0 ? "ничья" : result == 1 ? "победа P1" : "победа P2")}");
                    allFigures[p1Move] = allFigures.GetValueOrDefault(p1Move) + 1;
                    allFigures[p2Move] = allFigures.GetValueOrDefault(p2Move) + 1;

                    await writer.WriteLineAsync($"{p1Move} vs {p2Move} → {(result == 0 ? "ничья" : result == 1 ? "вы выиграли" : "компьютер выиграл")}");
                }

                var duration = (DateTime.Now - gameStart).TotalSeconds;
                await writer.WriteLineAsync($"\nИгра окончена: {p1Score}-{p2Score}");
                await writer.WriteLineAsync($"Длительность: {duration:F1} сек");
                foreach (var r in rounds)
                    await writer.WriteLineAsync(r);

                if (p1Score > p2Score) matchP1++;
                else if (p2Score > p1Score) matchP2++;
            }

            await writer.WriteLineAsync($"\n=== Матч окончен ===");
            await writer.WriteLineAsync($"Результат: {matchP1}-{matchP2}");
            await writer.WriteLineAsync(matchP1 > matchP2 ? "Вы победили!" : matchP2 > matchP1 ? "Компьютер победил!" : "Ничья в матче");

            if (allFigures.Count > 0)
            {
                var most = allFigures.MaxBy(x => x.Value);
                var least = allFigures.MinBy(x => x.Value);
                await writer.WriteLineAsync($"Популярная: {most.Key} ({most.Value})");
                await writer.WriteLineAsync($"Непопулярная: {least.Key} ({least.Value})");
            }
        }

        static async Task PlayComputerVsComputer(StreamWriter writer, int matchSize)
        {
            await writer.WriteLineAsync("Игра: Компьютер vs Компьютер (наблюдение)");

            int matchP1 = 0, matchP2 = 0;
            var allFigures = new Dictionary<Figure, int>();

            for (int game = 1; game <= matchSize; game++)
            {
                await writer.WriteLineAsync($"\n=== Игра {game}/{matchSize} ===");
                int p1Score = 0, p2Score = 0;
                var gameStart = DateTime.Now;
                var rounds = new List<string>();

                for (int round = 1; round <= 5; round++)
                {
                    await Task.Delay(500);

                    var p1Move = (Figure)Random.Shared.Next(5);
                    var p2Move = (Figure)Random.Shared.Next(5);
                    var result = Judge(p1Move, p2Move);

                    if (result == 1) p1Score++;
                    else if (result == 2) p2Score++;

                    rounds.Add($"Раунд {round}: {p1Move} vs {p2Move} = {(result == 0 ? "ничья" : result == 1 ? "победа P1" : "победа P2")}");
                    allFigures[p1Move] = allFigures.GetValueOrDefault(p1Move) + 1;
                    allFigures[p2Move] = allFigures.GetValueOrDefault(p2Move) + 1;

                    await writer.WriteLineAsync($"Раунд {round}: {p1Move} vs {p2Move} → {(result == 0 ? "ничья" : result == 1 ? "P1" : "P2")} | Счёт: {p1Score}-{p2Score}");
                }

                var duration = (DateTime.Now - gameStart).TotalSeconds;
                await writer.WriteLineAsync($"\nИгра окончена: {p1Score}-{p2Score}");
                await writer.WriteLineAsync($"Длительность: {duration:F1} сек");
                foreach (var r in rounds)
                    await writer.WriteLineAsync(r);

                if (p1Score > p2Score) matchP1++;
                else if (p2Score > p1Score) matchP2++;
            }

            await writer.WriteLineAsync($"\n=== Матч окончен ===");
            await writer.WriteLineAsync($"Результат: {matchP1}-{matchP2}");
            await writer.WriteLineAsync(matchP1 > matchP2 ? "P1 победил!" : matchP2 > matchP1 ? "P2 победил!" : "Ничья в матче");

            if (allFigures.Count > 0)
            {
                var most = allFigures.MaxBy(x => x.Value);
                var least = allFigures.MinBy(x => x.Value);
                await writer.WriteLineAsync($"Популярная: {most.Key} ({most.Value})");
                await writer.WriteLineAsync($"Непопулярная: {least.Key} ({least.Value})");
            }
        }

        static async Task PlayHumanVsHuman(StreamWriter w1, StreamReader r1, StreamWriter w2, StreamReader r2, int matchSize)
        {
            await w1.WriteLineAsync("Игра: Человек vs Человек");
            await w2.WriteLineAsync("Игра: Человек vs Человек");

            int matchP1 = 0, matchP2 = 0;
            var allFigures = new Dictionary<Figure, int>();

            for (int game = 1; game <= matchSize; game++)
            {
                await w1.WriteLineAsync($"\n=== Игра {game}/{matchSize} ===");
                await w2.WriteLineAsync($"\n=== Игра {game}/{matchSize} ===");

                int p1Score = 0, p2Score = 0;
                var gameStart = DateTime.Now;
                var rounds = new List<string>();

                for (int round = 1; round <= 5; round++)
                {
                    await w1.WriteLineAsync($"Раунд {round}/5. Счёт: {p1Score}-{p2Score}");
                    await w2.WriteLineAsync($"Раунд {round}/5. Счёт: {p2Score}-{p1Score}");
                    await w1.WriteLineAsync("Ваш ход:");
                    await w2.WriteLineAsync("Ваш ход:");

                    var input1 = (await r1.ReadLineAsync()).ToLower();
                    var input2 = (await r2.ReadLineAsync()).ToLower();

                    if (input1 == "surrender" || input2 == "surrender")
                    {
                        await w1.WriteLineAsync(input1 == "surrender" ? "Вы сдались" : "Противник сдался");
                        await w2.WriteLineAsync(input2 == "surrender" ? "Вы сдались" : "Противник сдался");
                        if (input1 == "surrender") p2Score = 5; else p1Score = 5;
                        break;
                    }
                    if (input1 == "draw" && input2 == "draw")
                    {
                        await w1.WriteLineAsync("Оба согласились на ничью");
                        await w2.WriteLineAsync("Оба согласились на ничью");
                        break;
                    }
                    if (input1 == "draw" || input2 == "draw")
                    {
                        await w1.WriteLineAsync("Противник не согласился на ничью");
                        await w2.WriteLineAsync("Противник не согласился на ничью");
                        continue;
                    }

                    if (!Enum.TryParse<Figure>(input1, true, out var p1Move) ||
                        !Enum.TryParse<Figure>(input2, true, out var p2Move))
                    {
                        await w1.WriteLineAsync("Неверный ход у одного из игроков");
                        await w2.WriteLineAsync("Неверный ход у одного из игроков");
                        continue;
                    }

                    var result = Judge(p1Move, p2Move);
                    if (result == 1) p1Score++;
                    else if (result == 2) p2Score++;

                    rounds.Add($"Раунд {round}: {p1Move} vs {p2Move} = {(result == 0 ? "ничья" : result == 1 ? "победа P1" : "победа P2")}");
                    allFigures[p1Move] = allFigures.GetValueOrDefault(p1Move) + 1;
                    allFigures[p2Move] = allFigures.GetValueOrDefault(p2Move) + 1;

                    await w1.WriteLineAsync($"{p1Move} vs {p2Move} → {(result == 0 ? "ничья" : result == 1 ? "вы выиграли" : "противник выиграл")}");
                    await w2.WriteLineAsync($"{p2Move} vs {p1Move} → {(result == 0 ? "ничья" : result == 2 ? "вы выиграли" : "противник выиграл")}");
                }

                var duration = (DateTime.Now - gameStart).TotalSeconds;
                await w1.WriteLineAsync($"\nИгра окончена: {p1Score}-{p2Score}");
                await w2.WriteLineAsync($"\nИгра окончена: {p2Score}-{p1Score}");
                await w1.WriteLineAsync($"Длительность: {duration:F1} сек");
                await w2.WriteLineAsync($"Длительность: {duration:F1} сек");
                foreach (var r in rounds)
                {
                    await w1.WriteLineAsync(r);
                    await w2.WriteLineAsync(r);
                }

                if (p1Score > p2Score) matchP1++;
                else if (p2Score > p1Score) matchP2++;
            }

            await w1.WriteLineAsync($"\n=== Матч окончен ===");
            await w2.WriteLineAsync($"\n=== Матч окончен ===");
            await w1.WriteLineAsync($"Результат: {matchP1}-{matchP2}");
            await w2.WriteLineAsync($"Результат: {matchP2}-{matchP1}");
            await w1.WriteLineAsync(matchP1 > matchP2 ? "Вы победили!" : matchP2 > matchP1 ? "Противник победил!" : "Ничья");
            await w2.WriteLineAsync(matchP2 > matchP1 ? "Вы победили!" : matchP1 > matchP2 ? "Противник победил!" : "Ничья");

            if (allFigures.Count > 0)
            {
                var most = allFigures.MaxBy(x => x.Value);
                var least = allFigures.MinBy(x => x.Value);
                await w1.WriteLineAsync($"Популярная: {most.Key} ({most.Value})");
                await w2.WriteLineAsync($"Популярная: {most.Key} ({most.Value})");
                await w1.WriteLineAsync($"Непопулярная: {least.Key} ({least.Value})");
                await w2.WriteLineAsync($"Непопулярная: {least.Key} ({least.Value})");
            }
        }

        static int Judge(Figure p1, Figure p2)
        {
            if (p1 == p2) return 0;

            var wins = new Dictionary<Figure, Figure[]>
            {
                { Figure.Scissors, new[] { Figure.Paper, Figure.Lizard } },
                { Figure.Paper, new[] { Figure.Rock, Figure.Spock } },
                { Figure.Rock, new[] { Figure.Scissors, Figure.Lizard } },
                { Figure.Lizard, new[] { Figure.Spock, Figure.Paper } },
                { Figure.Spock, new[] { Figure.Rock, Figure.Scissors } }
            };

            return wins[p1].Contains(p2) ? 1 : 2;
        }
    }
}

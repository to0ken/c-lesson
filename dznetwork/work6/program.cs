using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;

class Program
{
    private const string BingApiKey = "65";
    private const string GoogleApiKey = "66";
    private const string GoogleCx = "67"; 

    private static readonly HttpClient http = new HttpClient();

    static async Task Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        while (true)
        {

            Console.WriteLine("1. Задание 1: Поиск текста (Bing)");
            Console.WriteLine("2. Задание 2: Поиск текста (Bing + Google одновременно)");
            Console.WriteLine("3. Задание 3: Поиск картинок (Bing)");
            Console.WriteLine("4. Задание 4: Поиск картинок (Bing + Google одновременно)");
            Console.WriteLine("0. Выход");
            Console.Write("\nВыберите задание: ");

            string choice = Console.ReadLine();

            switch (choice)
            {
                case "1":
                    await Task1_TextSearch();
                    break;
                case "2":
                    await Task2_MultiTextSearch();
                    break;
                case "3":
                    await Task3_ImageSearch();
                    break;
                case "4":
                    await Task4_MultiImageSearch();
                    break;
                case "0":
                    return;
            }
        }
    }


    static async Task Task1_TextSearch()
    {
        Console.Write("Введите запрос: ");
        string query = Console.ReadLine();

        var results = await BingTextSearch(query);
        DisplayTextResults("Bing", results);
    }

    static async Task Task2_MultiTextSearch()
    {
        Console.Write("Введите запрос: ");
        string query = Console.ReadLine();


        var bingTask = BingTextSearch(query);
        var googleTask = GoogleTextSearch(query);
        await Task.WhenAll(bingTask, googleTask);
        var bingResults = await bingTask;
        var googleResults = await googleTask;

        DisplayTextResults("Bing", bingResults);
        DisplayTextResults("Google", googleResults);
    }


    static async Task Task3_ImageSearch()
    {
        Console.Write("Введите запрос для картинок: ");
        string query = Console.ReadLine();

        var images = await BingImageSearch(query);
        await DisplayAndSaveImages("Bing", images);
    }


    static async Task Task4_MultiImageSearch()
    {
        Console.Write("Введите запрос для картинок: ");
        string query = Console.ReadLine();

        var bingTask = BingImageSearch(query);
        var googleTask = GoogleImageSearch(query);

        await Task.WhenAll(bingTask, googleTask);

        var bingImages = await bingTask;
        var googleImages = await googleTask;

        await DisplayAndSaveImages("Bing", bingImages);
        await DisplayAndSaveImages("Google", googleImages);
    }


    static async Task<List<(string Title, string Url, string Snippet)>> BingTextSearch(string query)
    {
        var results = new List<(string, string, string)>();

        try
        {
            string url = $"https://api.bing.microsoft.com/v7.0/search?q={Uri.EscapeDataString(query)}&count=10";
            var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add("Ocp-Apim-Subscription-Key", BingApiKey);

            var response = await http.SendAsync(request);
            response.EnsureSuccessStatusCode();

            string json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);

            if (doc.RootElement.TryGetProperty("webPages", out var webPages) &&
                webPages.TryGetProperty("value", out var values))
            {
                foreach (var item in values.EnumerateArray())
                {
                    string title = item.GetProperty("name").GetString();
                    string url2 = item.GetProperty("url").GetString();
                    string snippet = item.GetProperty("snippet").GetString();
                    results.Add((title, url2, snippet));
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка Bing: {ex.Message}");
        }

        return results;
    }

    


    static async Task<List<(string Thumbnail, string FullSize)>> BingImageSearch(string query)
    {
        var images = new List<(string, string)>();

        try
        {
            string url = $"https://api.bing.microsoft.com/v7.0/images/search?q={Uri.EscapeDataString(query)}&count=10";
            var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add("Ocp-Apim-Subscription-Key", BingApiKey);

            var response = await http.SendAsync(request);
            response.EnsureSuccessStatusCode();

            string json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);

            if (doc.RootElement.TryGetProperty("value", out var values))
            {
                foreach (var item in values.EnumerateArray())
                {
                    string thumbnail = item.GetProperty("thumbnailUrl").GetString();
                    string fullSize = item.GetProperty("contentUrl").GetString();
                    images.Add((thumbnail, fullSize));
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка Bing Images: {ex.Message}");
        }

        return images;
    }

    static async Task<List<(string Thumbnail, string FullSize)>> GoogleImageSearch(string query)
    {
        var images = new List<(string, string)>();

        try
        {
            string url = $"https://www.googleapis.com/customsearch/v1?key={GoogleApiKey}&cx={GoogleCx}&q={Uri.EscapeDataString(query)}&searchType=image&num=10";
            var response = await http.GetAsync(url);
            response.EnsureSuccessStatusCode();

            string json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);

            if (doc.RootElement.TryGetProperty("items", out var items))
            {
                foreach (var item in items.EnumerateArray())
                {
                    string fullSize = item.GetProperty("link").GetString();
                    string thumbnail = item.TryGetProperty("image", out var img) &&
                                       img.TryGetProperty("thumbnailLink", out var thumb)
                                       ? thumb.GetString() : fullSize;
                    images.Add((thumbnail, fullSize));
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка Google Images: {ex.Message}");
        }

        return images;
    }

    // ===== ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ =====
    static void DisplayTextResults(string engine, List<(string Title, string Url, string Snippet)> results)
    {
        Console.WriteLine($"\n=== Результаты {engine} ===");
        if (results.Count == 0)
        {
            Console.WriteLine("Ничего не найдено");
            return;
        }

        foreach (var (title, url, snippet) in results)
        {
            Console.WriteLine($"\n{title}");
            Console.WriteLine($"URL: {url}");
            Console.WriteLine($"Описание: {snippet}");
        }
    }

    static async Task DisplayAndSaveImages(string engine, List<(string Thumbnail, string FullSize)> images)
    {

        if (images.Count == 0)
        {

            return;
        }

        string folder = $"images_{engine}_{DateTime.Now:yyyyMMdd_HHmmss}";
        Directory.CreateDirectory(folder);

        int count = 0;
      
    }
}

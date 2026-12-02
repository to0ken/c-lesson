using System;
using System.IO;
using System.Net.Http;
using System.Net.Mail;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Linq;

namespace NetworkApps
{

    static class Config
    {
        public const string OpenWeatherApiKey = "opnfey67";
        
        
        public const string OmdbApiKey = "opnfey68";


        public const string SmtpServer = "smtp.gmail.com";
        public const int SmtpPort = 587;
        public const string SenderEmail = "supermen@gmail.com";
        public const string SenderPassword = "1234567"; 
    }

    class Program
    {

        private static readonly HttpClient httpClient = new HttpClient();

        static async Task Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            bool exit = false;

            while (!exit)
            {

                Console.WriteLine("1. Узнать текущую погоду (Задание 1)");
                Console.WriteLine("2. Узнать прогноз погоды на ближайшие дни (Задание 2)");
                Console.WriteLine("3. Найти информацию о фильме (Задание 3)");
                Console.WriteLine("4. Найти фильм и отправить отчет по почте (Задание 4)");
                Console.WriteLine("0. Выход");
                Console.Write("\nВыберите действие: ");

                string choice = Console.ReadLine();

                switch (choice)
                {
                    case "1":
                        await GetWeatherAsync();
                        break;
                    case "2":
                        await GetForecastAsync();
                        break;
                    case "3":
                        await GetMovieInfoAsync(false);
                        break;
                    case "4":
                        await GetMovieInfoAsync(true);
                        break;
                    case "0":
                        exit = true;
                        break;
                    default:
                        Console.WriteLine("Неверный выбор. Нажмите Enter...");
                        Console.ReadLine();
                        break;
                }
            }
        }


        static async Task GetWeatherAsync()
        {
            Console.Write("Введите название города: ");
            string city = Console.ReadLine();

            try
            {
                string url = $"https://api.openweathermap.org/data/2.5/weather?q={city}&appid={Config.OpenWeatherApiKey}&units=metric&lang=ru";
                HttpResponseMessage response = await httpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();
                
                string json = await response.Content.ReadAsStringAsync();
                using JsonDocument doc = JsonDocument.Parse(json);
                JsonElement root = doc.RootElement;

                string temp = root.GetProperty("main").GetProperty("temp").GetString();
                string desc = root.GetProperty("weather")[0].GetProperty("description").GetString();
                string name = root.GetProperty("name").GetString();

                Console.WriteLine($"Погода в городе");
                Console.WriteLine($"Температура: {temp}°C");
                Console.WriteLine($"Описание: {desc}");
            }
            catch (Exception ex)
            {

                Console.WriteLine("Проверьте название города и API ключ.");
            }
            Console.WriteLine("\nНажмите Enter для продолжения...");
            Console.ReadLine();
        }

        static async Task GetForecastAsync()
        {
            Console.Write("Введите название города для прогноза: ");
            string city = Console.ReadLine();

            try
            {

                string url = $"https://api.openweathermap.org/data/2.5/forecast?q={city}&appid={Config.OpenWeatherApiKey}&units=metric&lang=ru";
                HttpResponseMessage response = await httpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();
                
                string json = await response.Content.ReadAsStringAsync();
                using JsonDocument doc = JsonDocument.Parse(json);
                JsonElement list = doc.RootElement.GetProperty("list");

                Console.WriteLine($"\n--- Прогноз на ближайшие 5 дней (город: {city}) ---");
                

                var dailyForecast = list.EnumerateArray()
                    .Where(item => item.GetProperty("dt_txt").GetString().Contains("12:00:00"))
                    .ToList();

              
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\nОшибка получения данных: {ex.Message}");
            }
            Console.WriteLine("\nНажмите Enter для продолжения...");
            Console.ReadLine();
        }

      // филмы

        static async Task GetMovieInfoAsync(bool sendEmail)
        {
            Console.Write("Введите название фильма : ");
            string title = Console.ReadLine();

            try
            {
                string url = $"http://www.omdbapi.com/?t={title}&apikey={Config.OmdbApiKey}";
                HttpResponseMessage response = await httpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();
                
                string json = await response.Content.ReadAsStringAsync();
                using JsonDocument doc = JsonDocument.Parse(json);
                JsonElement root = doc.RootElement;

                if (root.GetProperty("Response").GetString() == "False")
                {
                    Console.WriteLine("\nФильм не найден. Проверьте название (лучше на английском).");
                }
                else
                {
                    string movieTitle = root.GetProperty("Title").GetString();
                    string year = root.GetProperty("Year").GetString();
                    string genre = root.GetProperty("Genre").GetString();
                    string plot = root.GetProperty("Plot").GetString();
                    string rating = root.GetProperty("imdbRating").GetString();

                    string resultText = $"ФИЛЬМ: {movieTitle}\n" +
                                        $"ГОД: {year}\n" +
                                        $"ЖАНР: {genre}\n" +
                                        $"РЕЙТИНГ IMDB: {rating}\n" +
                                        $"СЮЖЕТ: {plot}\n";

                    Console.WriteLine("\n" + resultText);

                    if (sendEmail)
                    {

                        string filePath = "movie_info.txt";
                        await File.WriteAllTextAsync(filePath, resultText);
                        Console.WriteLine($"Информация сохранена в файл: {Path.GetFullPath(filePath)}");

                        Console.Write("\nВведите email получателя: ");
                        string toEmail = Console.ReadLine();

      
                        await SendEmailAsync(toEmail, $"Информация о фильме: {movieTitle}", filePath);
                        

                        if (File.Exists(filePath)) File.Delete(filePath);
                    }
                }
            }
        
            Console.ReadLine();
        }

        static async Task SendEmailAsync(string to, string subject, string body, string attachmentPath)
        {
            try
            {
                using MailMessage mail = new MailMessage();
                mail.From = new MailAddress(Config.SenderEmail);
                mail.To.Add(to);
                mail.Subject = subject;
                mail.Body = body;
                mail.IsBodyHtml = false;


                mail.Attachments.Add(new Attachment(attachmentPath));

                using SmtpClient smtp = new SmtpClient(Config.SmtpServer, Config.SmtpPort);
                smtp.Credentials = new System.Net.NetworkCredential(Config.SenderEmail, Config.SenderPassword);
                smtp.EnableSsl = true; 

                await smtp.SendMailAsync(mail);

            }
    
        }
    }
}

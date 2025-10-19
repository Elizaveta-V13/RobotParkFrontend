using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Net.Http;
using Microsoft.Extensions.Configuration;

namespace Frontend
{
    class Program
    {
        static void Main(string[] args)
        {
            RunAsync().GetAwaiter().GetResult();
            Console.ReadLine();
        }

        static async Task RunAsync()
        {
            var config = new ConfigurationBuilder()
                .AddJsonFile("appsettings.json", optional: true)
                .AddEnvironmentVariables()
                .Build();

            var baseUrl = config["Api:BaseUrl"] ?? config["BASEURL"];
            if (string.IsNullOrEmpty(baseUrl))
            {
                Console.WriteLine("BaseUrl не указан. Укажите в appsettings.json или переменной окружения Api__BaseUrl.");
                return;
            }

            using (var http = new HttpClient { BaseAddress = new Uri(baseUrl) })
            {
                Console.WriteLine("HTTP клиент запущен.");
                Console.WriteLine("BaseUrl = " + baseUrl);
                Console.WriteLine("Введите запрос в формате: METHOD /endpoint");
                Console.WriteLine("Пример: GET /robots");
                Console.WriteLine("Для выхода оставьте строку пустой и нажмите Enter.\n");

                while (true)
                {
                    Console.Write("> ");
                    var line = Console.ReadLine();
                    if (string.IsNullOrWhiteSpace(line))
                        break;

                    var parts = line.Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length < 2)
                    {
                        Console.WriteLine("Неверный формат. Пример: GET /robots");
                        continue;
                    }

                    var method = parts[0].Trim().ToUpperInvariant();
                    var endpoint = parts[1].Trim();

                    if (endpoint.StartsWith("/"))
                    {
                        // Отделяем возможную часть запроса (?...)
                        var questionIndex = endpoint.IndexOf('?');
                        string pathPart = questionIndex >= 0 ? endpoint.Substring(0, questionIndex) : endpoint;
                        string queryPart = questionIndex >= 0 ? endpoint.Substring(questionIndex) : "";

                        // Если в pathPart нет второго '/', добавляем '/'
                        int slashCount = pathPart.Split('/').Length - 1;
                        if (slashCount == 1 && !pathPart.EndsWith("/"))
                            pathPart += "/";

                        endpoint = pathPart + queryPart;
                    }

                    StringContent content = null;

                    if (method == "POST" || method == "PATCH" || method == "PUT")
                    {
                        Console.WriteLine("Введите тело запроса (JSON).");
                        Console.WriteLine("Завершите ввод пустой строкой.\n");

                        var sb = new StringBuilder();
                        string bodyLine;
                        while (!string.IsNullOrEmpty(bodyLine = Console.ReadLine()))
                        {
                            sb.AppendLine(bodyLine);
                        }

                        content = new StringContent(sb.ToString(), Encoding.UTF8, "application/json");
                    }

                    try
                    {
                        var request = new HttpRequestMessage(new HttpMethod(method), endpoint);
                        if (content != null)
                            request.Content = content;

                        var response = await http.SendAsync(request);
                        var body = await response.Content.ReadAsStringAsync();

                        Console.WriteLine();
                        Console.WriteLine("=== Ответ ===");
                        Console.WriteLine("Status: " + (int)response.StatusCode + " " + response.ReasonPhrase);
                        Console.WriteLine(body);
                        Console.WriteLine("=============\n");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine("Ошибка: " + ex.Message);
                    }
                }
                Console.WriteLine("Завершено.");
            }
        }
    }
}

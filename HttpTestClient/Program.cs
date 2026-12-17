using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace HttpTestClient
{
    public record UserDto(int Id, string UserName);
    public record LoginResponse(string Token, UserDto User);
    public record ErrorResponse(string Error);

    class Program
    {
        // Один экземпляр HttpClient на всё приложение
        private static readonly HttpClient Client = new()
        {
            BaseAddress = new Uri("http://localhost:5000/")
        };

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        static async Task Main()
        {
            while (true)
            {
                Console.WriteLine("\nКлиентик");
                Console.WriteLine("1 — Регистрация");
                Console.WriteLine("2 — Вход");
                Console.WriteLine("3 — Список пользователей");
                Console.WriteLine("4 — Поиск пользователей (?search=)");
                Console.WriteLine("5 — Получить пользователя по ID");
                Console.WriteLine("6 — Удалить пользователя по ID");
                Console.WriteLine("0 — Выход");
                Console.Write("Выберите действие: ");

                string? choice = Console.ReadLine();
                Console.WriteLine();

                try
                {
                    switch (choice)
                    {
                        case "1":
                            await RegisterAsync();
                            break;
                        case "2":
                            await LoginAsync();
                            break;
                        case "3":
                            await GetUsersAsync();
                            break;
                        case "4":
                            await SearchUsersAsync();
                            break;
                        case "5":
                            await GetUserByIdAsync();
                            break;
                        case "6":
                            await DeleteUserAsync();
                            break;
                        case "0":
                            return;
                        default:
                            Console.WriteLine("Неизвестная команда.");
                            break;
                    }
                }
                catch (HttpRequestException)
                {
                    Console.WriteLine("[Ошибка сети] Не удалось подключиться к серверу. Убедитесь, что сервер запущен.");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Непредвиденная ошибка] {ex.Message}");
                }
            }
        }

        private static async Task RegisterAsync()
        {
            Console.Write("Введите логин: ");
            string? userName = Console.ReadLine();
            Console.Write("Введите пароль: ");
            string? password = Console.ReadLine();

            var response = await Client.PostAsJsonAsync("api/auth/register", new { userName, password });
            if (response.IsSuccessStatusCode)
            {
                var user = await response.Content.ReadFromJsonAsync<UserDto>(JsonOptions);
                Console.WriteLine($"Успешно зарегистрирован! ID: {user?.Id}, Логин: {user?.UserName}");
            }
            else
            {
                await PrintServerErrorAsync(response);
            }
        }

        private static async Task LoginAsync()
        {
            Console.Write("Введите логин: ");
            string? userName = Console.ReadLine();
            Console.Write("Введите пароль: ");
            string? password = Console.ReadLine();

            var response = await Client.PostAsJsonAsync("api/auth/login", new { userName, password });
            if (response.IsSuccessStatusCode)
            {
                var data = await response.Content.ReadFromJsonAsync<LoginResponse>(JsonOptions);
                if (data != null)
                {
                    Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", data.Token);
                    Console.WriteLine($"Вход выполнен! Привет, {data.User.UserName} (ID: {data.User.Id}).");
                }
            }
            else
            {
                await PrintServerErrorAsync(response);
            }
        }

        private static async Task GetUsersAsync(string query = "")
        {
            var response = await Client.GetAsync($"api/users{query}");
            if (response.IsSuccessStatusCode)
            {
                var users = await response.Content.ReadFromJsonAsync<List<UserDto>>(JsonOptions);
                Console.WriteLine("--- Пользователи ---");
                if (users == null || users.Count == 0)
                    Console.WriteLine("Список пуст.");
                else
                    users.ForEach(u => Console.WriteLine($"ID: {u.Id} | Логин: {u.UserName}"));
            }
            else
            {
                await PrintServerErrorAsync(response);
            }
        }

        private static async Task SearchUsersAsync()
        {
            Console.Write("Введите строку для поиска: ");
            string? search = Console.ReadLine();
            string query = string.IsNullOrWhiteSpace(search) ? "" : $"?search={Uri.EscapeDataString(search)}";
            await GetUsersAsync(query);
        }

        private static async Task GetUserByIdAsync()
        {
            Console.Write("Введите ID пользователя: ");
            string? id = Console.ReadLine();
            var response = await Client.GetAsync($"api/users/{id}");
            if (response.IsSuccessStatusCode)
            {
                var user = await response.Content.ReadFromJsonAsync<UserDto>(JsonOptions);
                Console.WriteLine($"Найден: ID: {user?.Id} | Логин: {user?.UserName}");
            }
            else
            {
                await PrintServerErrorAsync(response);
            }
        }

        private static async Task DeleteUserAsync()
        {
            Console.Write("Введите ID для удаления: ");
            string? id = Console.ReadLine();
            var response = await Client.DeleteAsync($"api/users/{id}");
            if (response.IsSuccessStatusCode)
            {
                Console.WriteLine("Аккаунт успешно удален.");
                Client.DefaultRequestHeaders.Authorization = null;
            }
            else
            {
                await PrintServerErrorAsync(response);
            }
        }

        private static async Task PrintServerErrorAsync(HttpResponseMessage response)
        {
            string raw = await response.Content.ReadAsStringAsync();
            try
            {
                var errObj = JsonSerializer.Deserialize<ErrorResponse>(raw, JsonOptions);
                Console.WriteLine($"Ошибка ({(int)response.StatusCode}): {errObj?.Error ?? raw}");
            }
            catch
            {
                Console.WriteLine($"Ошибка ({(int)response.StatusCode}): {raw}");
            }
        }
    }
}

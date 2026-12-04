using Bank.Models;
using Bank.Services;

namespace Bank.UI;

/// <summary>Main menu: login (admin or client) and registration (the new client is logged in automatically).</summary>
public class MainMenu
{
    private static readonly string[] Options = { "შესვლა", "რეგისტრაცია" };

    private readonly ClientService clientService;
    private readonly LoanService loanService;
    private readonly AdminService adminService;

    public MainMenu(ClientService clientService, LoanService loanService, AdminService adminService)
    {
        this.clientService = clientService;
        this.loanService = loanService;
        this.adminService = adminService;
    }

    /// <summary>Main loop until the user exits the program.</summary>
    public void Run()
    {
        while (true)
        {
            int choice = ConsoleInput.ShowMenu("ბანკი - მთავარი მენიუ", Options, "პროგრამიდან გასვლა");
            switch (choice)
            {
                case 1: RunSafe(Login); break;
                case 2: RunSafe(Register); break;
                case 0: return;
            }
        }
    }

    /// <summary>Runs an action; Enter (back) and invalid data are handled here.</summary>
    private static void RunSafe(Action action)
    {
        try
        {
            action();
        }
        catch (BackException)
        {
            // Enter - ვბრუნდებით მთავარ მენიუში
        }
        catch (ArgumentException ex)
        {
            ConsoleStyle.Error($"არასწორი მონაცემი: {ex.Message}");
            ConsoleInput.Pause();
        }
    }

    private void Login()
    {
        Console.Clear();
        string username = ConsoleInput.ReadText("მომხმარებლის სახელი");
        string password = ConsoleInput.ReadText("პაროლი");

        // ჯერ ვამოწმებთ, ხომ არ არის ადმინი
        if (adminService.Login(username, password) is not null)
        {
            new AdminMenu(adminService, loanService).Run();
            return;
        }

        Client? client = clientService.Login(username, password);
        if (client is null)
        {
            ConsoleStyle.Error("სახელი ან პაროლი არასწორია.");
            ConsoleInput.Pause();
            return;
        }

        new ClientMenu(clientService, loanService, client).Run();
    }

    private void Register()
    {
        Console.Clear();

        // ყოველ ველს ვამოწმებთ მაშინვე, რომ არასწორზე მხოლოდ ის ველი გასწორდეს
        string name = ConsoleInput.ReadValid(() => ConsoleInput.ReadText("სახელი"), Client.ValidateName);
        string lastName = ConsoleInput.ReadValid(() => ConsoleInput.ReadText("გვარი"), Client.ValidateName);

        string personalNumber = ConsoleInput.ReadValid(
            () => ConsoleInput.ReadText("პირადი ნომერი (11 ციფრი)"),
            value =>
            {
                Client.ValidatePersonalNumber(value);
                if (clientService.IsPersonalNumberTaken(value))
                {
                    throw new ArgumentException("ამ პირადი ნომრით მომხმარებელი უკვე არსებობს.");
                }
            });

        // ტელეფონში ინტერვალებს ვშლით, მაგ. "599 12 34 56" -> "599123456"
        string phone = ConsoleInput.ReadValid(
            () => ConsoleInput.ReadText("ტელეფონი (მაგ. 599123456)").Replace(" ", ""),
            Client.ValidatePhone);

        string email = ConsoleInput.ReadValid(() => ConsoleInput.ReadText("ელფოსტა"), Client.ValidateEmail);

        string username = ConsoleInput.ReadValid(
            () => ConsoleInput.ReadText("მომხმარებლის სახელი (3-20 სიმბოლო)"),
            value =>
            {
                Client.ValidateUsername(value);
                if (clientService.IsUsernameTaken(value))
                {
                    throw new ArgumentException("ეს მომხმარებლის სახელი დაკავებულია.");
                }
            });

        string password = ConsoleInput.ReadValid(
            () => ConsoleInput.ReadText("პაროლი (მინიმუმ 4 სიმბოლო)"),
            ClientService.ValidatePassword);

        Client client = clientService.Register(name, lastName, personalNumber, phone, email, username, password);

        // რეგისტრაციის შემდეგ ავტომატურად შედის სისტემაში
        ConsoleStyle.Success("\nრეგისტრაცია წარმატებულია! ბარათი გახსენი მენიუდან.");
        ConsoleInput.Pause();
        new ClientMenu(clientService, loanService, client).Run();
    }
}
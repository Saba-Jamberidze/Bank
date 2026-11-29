using Bank.Models;
using Bank.Services;

namespace Bank.UI;

/// <summary>Main menu: login and registration (the new client is logged in automatically).</summary>
public class MainMenu
{
    private static readonly string[] Options = { "შესვლა", "რეგისტრაცია" };
    private static readonly string[] AccountTypes = { "სადებეტო (Debit)", "საკრედიტო (Credit)" };

    private readonly AccountService accountService;

    public MainMenu(AccountService accountService)
    {
        this.accountService = accountService;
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
            Console.WriteLine($"არასწორი მონაცემი: {ex.Message}");
            ConsoleInput.Pause();
        }
    }

    private void Login()
    {
        Console.Clear();
        string username = ConsoleInput.ReadText("მომხმარებლის სახელი");
        string password = ConsoleInput.ReadText("პაროლი");

        BankAccount? account = accountService.Login(username, password);
        if (account is null)
        {
            Console.WriteLine("სახელი ან პაროლი არასწორია.");
            ConsoleInput.Pause();
            return;
        }

        new AccountMenu(accountService, account).Run();
    }

    private void Register()
    {
        Console.Clear();

        // ყოველ ველს ვამოწმებთ მაშინვე, რომ არასწორზე მხოლოდ ის ველი გასწორდეს
        string username = ConsoleInput.ReadValid(
            () => ConsoleInput.ReadText("მომხმარებლის სახელი (3-20 სიმბოლო)"),
            value =>
            {
                BankAccount.ValidateUsername(value);
                if (accountService.IsUsernameTaken(value))
                {
                    throw new ArgumentException("ეს მომხმარებლის სახელი დაკავებულია.");
                }
            });

        string password = ConsoleInput.ReadValid(
            () => ConsoleInput.ReadText("პაროლი (მინიმუმ 4 სიმბოლო)"),
            AccountService.ValidatePassword);

        Console.WriteLine("\nანგარიშის ტიპი:");
        for (int i = 0; i < AccountTypes.Length; i++)
        {
            Console.WriteLine($"  {i + 1}. {AccountTypes[i]}");
        }

        int typeChoice = ConsoleInput.ReadValid(
            () => int.TryParse(ConsoleInput.ReadText("არჩევანი (1 ან 2)"), out int n) ? n : 0,
            n =>
            {
                if (n < 1 || n > AccountTypes.Length)
                {
                    throw new ArgumentException("აირჩიე 1 ან 2.");
                }
            });

        AccountKind kind = typeChoice == 1 ? AccountKind.Debit : AccountKind.Credit;
        BankAccount account = accountService.Register(username, password, kind);

        // რეგისტრაციის შემდეგ ავტომატურად შედის სისტემაში
        Console.WriteLine("\nანგარიში შეიქმნა!");
        ConsoleInput.Pause();
        new AccountMenu(accountService, account).Run();
    }
}

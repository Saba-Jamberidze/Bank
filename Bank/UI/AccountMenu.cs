using Bank.Models;
using Bank.Services;

namespace Bank.UI;

/// <summary>Menu of a logged-in client: balance, deposit, withdrawal, account info, delete account.</summary>
public class AccountMenu
{
    private static readonly string[] Options =
    {
        "ბალანსის ნახვა",
        "თანხის შეტანა",
        "თანხის გამოტანა",
        "ანგარიშის ინფორმაცია",
        "ანგარიშის წაშლა"
    };

    private readonly AccountService accountService;
    private readonly BankAccount account;

    // ანგარიშის წაშლის შემდეგ მენიუდან გამოსასვლელად
    private bool deleted;

    public AccountMenu(AccountService accountService, BankAccount account)
    {
        this.accountService = accountService;
        this.account = account;
    }

    /// <summary>Menu loop until the client logs out or deletes the account.</summary>
    public void Run()
    {
        while (!deleted)
        {
            int choice = ConsoleInput.ShowMenu($"გამარჯობა, {account.Username}", Options, "გასვლა (logout)");
            switch (choice)
            {
                case 1: ConsoleInput.Execute(ShowBalance); break;
                case 2: ConsoleInput.Execute(Deposit); break;
                case 3: ConsoleInput.Execute(Withdraw); break;
                case 4: ConsoleInput.Execute(ShowInfo); break;
                case 5: ConsoleInput.Execute(DeleteAccount); break;
                case 0: return;
            }
        }
    }

    private void ShowBalance() =>
        Console.WriteLine($"\nმიმდინარე ბალანსი: {account.Balance:F2} GEL");

    private void Deposit()
    {
        decimal amount = ConsoleInput.ReadValid(
            () => ConsoleInput.ReadAmount("შესატანი თანხა"),
            value => accountService.Deposit(account, value));

        Console.WriteLine($"თანხა შეტანილია. ახალი ბალანსი: {account.Balance:F2} GEL");
    }

    private void Withdraw()
    {
        Console.WriteLine($"წესები: {account.RulesInfo}");

        decimal amount = ConsoleInput.ReadAmount("გამოსატანი თანხა");
        if (accountService.Withdraw(account, amount))
        {
            Console.WriteLine($"თანხა გამოტანილია. ახალი ბალანსი: {account.Balance:F2} GEL");
        }
        else
        {
            Console.WriteLine("გამოტანა ვერ მოხერხდა (არასაკმარისი ბალანსი ან ლიმიტი).");
        }
    }

    private void ShowInfo()
    {
        Console.WriteLine($"\n{account.GetInfo()}");
        Console.WriteLine($"წესები: {account.RulesInfo}");
    }

    private void DeleteAccount()
    {
        Console.WriteLine("ყურადღება: ანგარიში სამუდამოდ წაიშლება.");
        string answer = ConsoleInput.ReadText("დასადასტურებლად დაწერე: დიახ");

        if (answer.Equals("დიახ", StringComparison.OrdinalIgnoreCase) && accountService.DeleteAccount(account))
        {
            deleted = true;
            Console.WriteLine("ანგარიში წაიშალა.");
        }
        else
        {
            Console.WriteLine("წაშლა გაუქმდა.");
        }
    }
}

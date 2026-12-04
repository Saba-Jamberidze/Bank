using Bank.Models;
using Bank.Services;

namespace Bank.UI;

/// <summary>Admin menu: clients, blocking, loan decisions, loans overview, latest transactions.</summary>
public class AdminMenu
{
    private static readonly string[] Options =
    {
        "კლიენტების სია",
        "კლიენტის დაბლოკვა / განბლოკვა",
        "სესხის მოთხოვნები (დადასტურება / უარყოფა)",
        "ყველა სესხი",
        "ბოლო ტრანზაქციები",
        "სტატისტიკა"
    };

    private readonly AdminService adminService;
    private readonly LoanService loanService;

    public AdminMenu(AdminService adminService, LoanService loanService)
    {
        this.adminService = adminService;
        this.loanService = loanService;
    }

    /// <summary>Menu loop until the admin logs out.</summary>
    public async Task RunAsync()
    {
        while (true)
        {
            int choice = ConsoleInput.ShowMenu("ადმინისტრატორის მენიუ", Options, "გასვლა (logout)");
            switch (choice)
            {
                case 1: ConsoleInput.Execute(ShowClients); break;
                case 2: await ConsoleInput.ExecuteAsync(ToggleBlockAsync); break;
                case 3: await ConsoleInput.ExecuteAsync(DecideLoansAsync); break;
                case 4: ConsoleInput.Execute(ShowAllLoans); break;
                case 5: ConsoleInput.Execute(ShowTransactions); break;
                case 6: ConsoleInput.Execute(ShowStatistics); break;
                case 0: return;
            }
        }
    }

    private void ShowStatistics()
    {
        BankStats s = adminService.GetBankStats();

        Console.WriteLine();
        ConsoleStyle.Header("ბანკის სტატისტიკა");
        Console.WriteLine($"კლიენტები: {s.Clients} (დაბლოკილი: {s.BlockedClients})");
        Console.WriteLine($"ბარათები: სადებეტო {s.DebitCards}, საკრედიტო {s.CreditCards}");
        Console.WriteLine($"ჯამური ბალანსი ბარათებზე: {s.TotalBalance:F2} GEL");
        Console.WriteLine($"საკრედიტო ვალი ჯამში: {s.TotalDebt:F2} GEL");
        Console.WriteLine($"სესხები: განხილვაში {s.PendingLoans}, აქტიური {s.ActiveLoans}");
        Console.WriteLine($"გაცემული სესხები ჯამში: {s.IssuedLoans:F2} GEL");
        Console.WriteLine($"სესხებზე დარჩენილი გადასახდელი: {s.LoansLeftToPay:F2} GEL");
        Console.WriteLine($"ტრანზაქციები: {s.TransactionCount}, შეტანილი თანხა ჯამში: {s.TotalDeposited:F2} GEL");
    }

    /// <summary>One-line description of a client for the admin.</summary>
    private static string ClientLabel(Client client) =>
        $"{client.FullName} | @{client.Username} | ბარათები: {client.Cards.Count} | " +
        $"ბალანსი: {client.TotalBalance:F2} | {(client.IsBlocked ? "დაბლოკილია" : "აქტიური")}";

    private string ClientName(Loan loan) =>
        adminService.GetClient(loan.ClientId)?.FullName ?? "?";

    private void ShowClients()
    {
        if (adminService.GetClients().Count == 0)
        {
            Console.WriteLine("კლიენტები ჯერ არ არის.");
            return;
        }

        Console.WriteLine();
        foreach (Client client in adminService.GetClients())
        {
            Console.WriteLine(ClientLabel(client));
        }
    }

    private async Task ToggleBlockAsync()
    {
        int index = ConsoleInput.ChooseIndex("აირჩიე კლიენტი:", adminService.GetClients(), ClientLabel);
        Client client = adminService.GetClients()[index];

        await adminService.SetBlockedAsync(client, !client.IsBlocked);
        if (client.IsBlocked)
        {
            ConsoleStyle.Info("კლიენტი დაიბლოკა.");
        }
        else
        {
            ConsoleStyle.Success("კლიენტი განიბლოკა.");
        }
    }

    private async Task DecideLoansAsync()
    {
        List<Loan> pending = loanService.GetPending();
        int index = ConsoleInput.ChooseIndex("განსახილველი სესხები:", pending,
            loan => $"{ClientName(loan)} | {Display.LoanLabel(loan)}");
        Loan loan = pending[index];

        Console.WriteLine($"\nკლიენტი: {ClientName(loan)}");
        Console.WriteLine($"თანხა: {loan.Principal:F2} GEL, ვადა: {loan.Months} თვე, პროცენტი: {loan.AnnualRatePercent}%");
        Console.WriteLine($"თვიური გადასახადი: {loan.MonthlyPayment:F2}, ჯამში დასაბრუნებელი: {loan.TotalToPay:F2}");
        Console.WriteLine("1. დადასტურება\n2. უარყოფა");

        int decision = ConsoleInput.ReadValid(
            () => int.TryParse(ConsoleInput.ReadText("არჩევანი (1 ან 2)"), out int n) ? n : 0,
            n =>
            {
                if (n != 1 && n != 2)
                {
                    throw new ArgumentException("აირჩიე 1 ან 2.");
                }
            });

        if (decision == 1)
        {
            await loanService.ApproveAsync(loan);
            ConsoleStyle.Success("სესხი დადასტურდა და თანხა ბარათზე ჩაირიცხა.");
        }
        else
        {
            await loanService.RejectAsync(loan);
            ConsoleStyle.Error("სესხი უარყოფილია.");
        }
    }

    private void ShowAllLoans()
    {
        List<Loan> loans = loanService.GetAll();
        if (loans.Count == 0)
        {
            Console.WriteLine("სესხები ჯერ არ არის.");
            return;
        }

        Console.WriteLine();
        foreach (Loan loan in loans)
        {
            Console.WriteLine($"{ClientName(loan)} | {Display.LoanLabel(loan)}");
        }
    }

    private void ShowTransactions()
    {
        List<Transaction> items = adminService.GetRecentTransactions(30);
        if (items.Count == 0)
        {
            Console.WriteLine("ტრანზაქციები ჯერ არ არის.");
            return;
        }

        Console.WriteLine("\nბოლო 30 ტრანზაქცია:");
        foreach (Transaction t in items)
        {
            string sign = t.IsIncome ? "+" : "-";
            Console.WriteLine($"{t.Date:yyyy-MM-dd HH:mm} | **** {t.CardNumber[^4..]} | {sign}{t.Amount:F2} | {t.Description}");
        }
    }
}
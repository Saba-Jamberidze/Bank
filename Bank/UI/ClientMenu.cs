using Bank.Models;
using Bank.Services;

namespace Bank.UI;

/// <summary>Menu of a logged-in client: cards, deposit, withdrawal, profile, delete account.</summary>
public class ClientMenu
{
    private static readonly string[] Options =
    {
        "ჩემი ბარათები",
        "ახალი ბარათის გახსნა",
        "თანხის შეტანა ბარათზე",
        "თანხის გამოტანა ბარათიდან",
        "გადარიცხვა სხვა ბარათზე",
        "ტრანზაქციების ისტორია",
        "ჩემი სტატისტიკა",
        "სესხის მოთხოვნა",
        "ჩემი სესხები და გადახდა",
        "ბარათის დახურვა",
        "ჩემი პროფილი",
        "მომხმარებლის წაშლა"
    };

    private static readonly string[] CardTypes = { "სადებეტო (Debit)", "საკრედიტო (Credit)" };

    private readonly ClientService clientService;
    private readonly LoanService loanService;
    private readonly Client client;

    // მომხმარებლის წაშლის შემდეგ მენიუდან გამოსასვლელად
    private bool deleted;

    public ClientMenu(ClientService clientService, LoanService loanService, Client client)
    {
        this.clientService = clientService;
        this.loanService = loanService;
        this.client = client;
    }

    /// <summary>Menu loop until the client logs out or deletes the account.</summary>
    public async Task RunAsync()
    {
        while (!deleted)
        {
            int choice = ConsoleInput.ShowMenu($"გამარჯობა, {client.Name}", Options, "გასვლა (logout)");
            switch (choice)
            {
                case 1: ConsoleInput.Execute(ShowCards); break;
                case 2: await ConsoleInput.ExecuteAsync(OpenCardAsync); break;
                case 3: await ConsoleInput.ExecuteAsync(DepositAsync); break;
                case 4: await ConsoleInput.ExecuteAsync(WithdrawAsync); break;
                case 5: await ConsoleInput.ExecuteAsync(TransferAsync); break;
                case 6: ConsoleInput.Execute(ShowHistory); break;
                case 7: ConsoleInput.Execute(ShowStatistics); break;
                case 8: await ConsoleInput.ExecuteAsync(RequestLoanAsync); break;
                case 9: await ConsoleInput.ExecuteAsync(ShowLoansAsync); break;
                case 10: await ConsoleInput.ExecuteAsync(CloseCardAsync); break;
                case 11: ConsoleInput.Execute(ShowProfile); break;
                case 12: await ConsoleInput.ExecuteAsync(DeleteClientAsync); break;
                case 0: return;
            }
        }
    }

    private void ShowStatistics()
    {
        ClientStats s = clientService.GetClientStats(client);

        Console.WriteLine();
        ConsoleStyle.Header("ჩემი სტატისტიკა");
        Console.WriteLine($"ჯამური ბალანსი ყველა ბარათზე: {client.TotalBalance:F2} GEL");

        Console.WriteLine($"ტრანზაქციები: {s.TransactionCount}");
        Console.WriteLine($"შემოსავალი: +{s.Income:F2} | ხარჯი: -{s.Expense:F2}");
        Console.WriteLine($"საშუალო ხარჯი: {s.AverageExpense:F2} | უდიდესი ხარჯი: {s.LargestExpense:F2}");

        // მარტივი სვეტოვანი დიაგრამა ტექსტით: უდიდესი თვე = 20 სიმბოლო
        Console.WriteLine("\nხარჯი ბოლო 6 თვეში:");
        decimal max = s.Months.Max(m => m.Amount);
        foreach (MonthlyExpense m in s.Months)
        {
            int bar = max > 0 ? (int)(m.Amount / max * 20) : 0;
            Console.WriteLine($"{m.Month} | {new string('█', bar),-20} {m.Amount:F2}");
        }
    }

    /// <summary>Lets the client pick one of own cards.</summary>
    private Card ChooseCard(string title)
    {
        int index = ConsoleInput.ChooseIndex(title, client.Cards, card => card.GetInfo());
        return client.Cards[index];
    }

    private void ShowCards()
    {
        if (client.Cards.Count == 0)
        {
            Console.WriteLine("ბარათები ჯერ არ გაქვს.");
            return;
        }

        Console.WriteLine();
        foreach (Card card in client.Cards)
        {
            Console.WriteLine(card.GetInfo());
        }

        Console.WriteLine($"\nჯამური ბალანსი ყველა ბარათზე: {client.TotalBalance:F2} GEL");
    }

    private async Task OpenCardAsync()
    {
        Console.WriteLine("\nბარათის ტიპი:");
        for (int i = 0; i < CardTypes.Length; i++)
        {
            Console.WriteLine($"  {i + 1}. {CardTypes[i]}");
        }

        int choice = ConsoleInput.ReadValid(
            () => int.TryParse(ConsoleInput.ReadText("არჩევანი (1 ან 2)"), out int n) ? n : 0,
            n =>
            {
                if (n < 1 || n > CardTypes.Length)
                {
                    throw new ArgumentException("აირჩიე 1 ან 2.");
                }
            });

        CardKind kind = choice == 1 ? CardKind.Debit : CardKind.Credit;
        Card card = await clientService.OpenCardAsync(client, kind);

        Console.WriteLine($"\nბარათი გაიხსნა: {card.FormattedNumber}");
        Console.WriteLine($"წესები: {card.RulesInfo}");
    }

    private async Task DepositAsync()
    {
        Card card = ChooseCard("აირჩიე ბარათი:");

        // ვალიდაციად ვიყენებთ თვითონ შეტანას: არასწორ თანხაზე იგივე ველს ისევ ვკითხულობთ
        await ConsoleInput.ReadValidAsync(
            () => ConsoleInput.ReadAmount("შესატანი თანხა"),
            value => clientService.DepositAsync(card, value));

        ConsoleStyle.Success($"თანხა შეტანილია. ახალი ბალანსი: {card.Balance:F2} GEL");
    }

    private async Task WithdrawAsync()
    {
        Card card = ChooseCard("აირჩიე ბარათი:");
        Console.WriteLine($"წესები: {card.RulesInfo}");

        decimal amount = ConsoleInput.ReadAmount("გამოსატანი თანხა");
        if (await clientService.WithdrawAsync(card, amount))
        {
            ConsoleStyle.Success($"თანხა გამოტანილია. ახალი ბალანსი: {card.Balance:F2} GEL");
        }
        else
        {
            ConsoleStyle.Error("გამოტანა ვერ მოხერხდა (არასაკმარისი ბალანსი ან ლიმიტი).");
        }
    }

    private async Task CloseCardAsync()
    {
        Card card = ChooseCard("რომელი ბარათი დავხუროთ:");

        if (loanService.IsCardUsedByOpenLoan(card.Number))
        {
            throw new ArgumentException("ამ ბარათზე გაქვს განხილვაში მყოფი ან გადასახდელი სესხი.");
        }

        await clientService.CloseCardAsync(client, card);
        Console.WriteLine("ბარათი დაიხურა.");
    }

    private void ShowProfile() => Console.WriteLine($"\n{client.GetInfo()}");

    private async Task DeleteClientAsync()
    {
        // წაშლით სესხის დავალიანება არ უნდა გაქრეს
        if (loanService.HasOpenLoan(client))
        {
            throw new ArgumentException("მომხმარებლის წაშლამდე სესხი უნდა დაიფაროს ან დასრულდეს განხილვა.");
        }

        Console.WriteLine("ყურადღება: მომხმარებელი და ყველა ბარათი სამუდამოდ წაიშლება.");
        string answer = ConsoleInput.ReadText("დასადასტურებლად დაწერე: დიახ");

        if (answer.Equals("დიახ", StringComparison.OrdinalIgnoreCase) && await clientService.DeleteClientAsync(client))
        {
            deleted = true;
            Console.WriteLine("მომხმარებელი წაიშალა.");
        }
        else
        {
            Console.WriteLine("წაშლა გაუქმდა.");
        }
    }

    private async Task TransferAsync()
    {
        Card from = ChooseCard("საიდან გადარიცხო:");
        Console.WriteLine($"წესები: {from.RulesInfo}");

        // ნომერს ვამოწმებთ მაშინვე: ფორმატი, არსებობა, იგივე ბარათი
        string toNumber = ConsoleInput.ReadValid(
            () => ConsoleInput.ReadText("მიმღების ბარათის ნომერი (16 ციფრი)").Replace(" ", ""),
            value => clientService.ValidateTransferTarget(from, value));

        Client receiver = clientService.FindCard(toNumber)!.Value.Owner;
        Console.WriteLine($"მიმღები: {receiver.FullName}");

        decimal amount = ConsoleInput.ReadAmount("გადასარიცხი თანხა");

        string answer = ConsoleInput.ReadText("დასადასტურებლად დაწერე: დიახ");
        if (!answer.Equals("დიახ", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("გადარიცხვა გაუქმდა.");
            return;
        }

        if (await clientService.TransferAsync(client, from, toNumber, amount))
        {
            ConsoleStyle.Success($"გადარიცხვა შესრულდა. ახალი ბალანსი: {from.Balance:F2} GEL");
        }
        else
        {
            ConsoleStyle.Error("გადარიცხვა ვერ მოხერხდა (არასაკმარისი ბალანსი ან ლიმიტი).");
        }
    }

    private void ShowHistory()
    {
        List<Transaction> items = clientService.GetTransactions(client);
        if (items.Count == 0)
        {
            Console.WriteLine("ტრანზაქციები ჯერ არ არის.");
            return;
        }

        Console.WriteLine();
        foreach (Transaction t in items)
        {
            string sign = t.IsIncome ? "+" : "-";
            ConsoleStyle.Line($"{t.Date:yyyy-MM-dd HH:mm} | **** {t.CardNumber[^4..]} | " +
                  $"{TypeLabel(t.Type)} | {sign}{t.Amount:F2} | {t.Description}",
                  t.IsIncome ? ConsoleColor.Green : ConsoleColor.Red);
        }
    }

    /// <summary>Georgian label of a transaction type.</summary>
    private static string TypeLabel(TransactionType type) => type switch
    {
        TransactionType.Deposit => "შეტანა",
        TransactionType.Withdrawal => "გამოტანა",
        TransactionType.TransferOut => "გადარიცხვა (გასული)",
        TransactionType.TransferIn => "გადარიცხვა (შემოსული)",
        TransactionType.LoanPayout => "სესხის ჩარიცხვა",
        TransactionType.LoanRepayment => "სესხის გადახდა",
        _ => "?"
    };

    private async Task RequestLoanAsync()
    {
        Card card = ChooseCard("რომელ ბარათზე ჩაირიცხოს სესხი:");
        Console.WriteLine($"პირობები: თანხა {LoanService.MinAmount:F0}-{LoanService.MaxAmount:F0} GEL, " +
                          $"ვადა {LoanService.MinMonths}-{LoanService.MaxMonths} თვე, " +
                          $"წლიური პროცენტი {LoanService.AnnualRatePercent}%.");

        decimal amount = ConsoleInput.ReadValid(
            () => ConsoleInput.ReadAmount("სესხის თანხა"),
            LoanService.ValidateAmount);

        int months = ConsoleInput.ReadValid(
            () => int.TryParse(ConsoleInput.ReadText("ვადა თვეებში"), out int n) ? n : 0,
            LoanService.ValidateMonths);

        decimal monthly = LoanService.CalculateMonthlyPayment(amount, months);
        Console.WriteLine($"\nთვიური გადასახადი: {monthly:F2} GEL; ჯამში დასაბრუნებელი: {monthly * months:F2} GEL");

        string answer = ConsoleInput.ReadText("დასადასტურებლად დაწერე: დიახ");
        if (!answer.Equals("დიახ", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("მოთხოვნა გაუქმდა.");
            return;
        }

        await loanService.RequestLoanAsync(client, card, amount, months);
        Console.WriteLine("მოთხოვნა გაიგზავნა და ადმინის დადასტურებას ელოდება.");
    }

    private async Task ShowLoansAsync()
    {
        List<Loan> loans = loanService.GetLoansOf(client);
        int index = ConsoleInput.ChooseIndex("ჩემი სესხები:", loans, Display.LoanLabel);
        Loan loan = loans[index];

        if (loan.Status != LoanStatus.Approved)
        {
            Console.WriteLine($"\nსტატუსი: {Display.StatusLabel(loan.Status)}.");
            return;
        }

        Console.WriteLine($"\nდარჩენილი გადასახდელი: {loan.RemainingToPay:F2} GEL");
        Console.WriteLine($"მომდევნო თვიური გადასახადი: {loan.MonthlyPayment:F2} GEL");

        Card card = ChooseCard("რომელი ბარათიდან გადაიხადო:");
        if (await loanService.PayInstallmentAsync(loan, card))
        {
            ConsoleStyle.Success(loan.Status == LoanStatus.Paid
            ? "სესხი სრულად დაიფარა!"
            : $"გადახდა შესრულდა. დარჩა: {loan.RemainingToPay:F2} GEL");
        }
        else
        {
            ConsoleStyle.Error("გადახდა ვერ მოხერხდა (არასაკმარისი ბალანსი ან ლიმიტი).");
        }
    }
}
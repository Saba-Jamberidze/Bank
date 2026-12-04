using System.Security.Cryptography;
using System.Text;
using Bank.Contracts;
using Bank.Models;

namespace Bank.Services;

/// <summary>Business logic of the bank: clients, cards, deposits, withdrawals, transfers, history.</summary>
public class ClientService
{
    private readonly IRepository<Client> repository;
    private readonly IRepository<Transaction> transactionRepository;

    public ClientService(IRepository<Client> repository, IRepository<Transaction> transactionRepository)
    {
        this.repository = repository;
        this.transactionRepository = transactionRepository;
    }

    /// <summary>Hashes a password with SHA256 so plain passwords are never stored.</summary>
    public static string Hash(string password) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(password)));

    /// <summary>Checks the password rules; throws <see cref="ArgumentException"/> if invalid.</summary>
    public static void ValidatePassword(string? password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < 4)
        {
            throw new ArgumentException("პაროლი მინიმუმ 4 სიმბოლო უნდა იყოს.");
        }
    }

    /// <summary>True if the username is already used (case-insensitive).</summary>
    public bool IsUsernameTaken(string username) =>
        repository.GetAll().Any(c => string.Equals(c.Username, username, StringComparison.OrdinalIgnoreCase));

    /// <summary>True if a client with this personal number already exists.</summary>
    public bool IsPersonalNumberTaken(string personalNumber) =>
        repository.GetAll().Any(c => c.PersonalNumber == personalNumber);

    /// <summary>Creates and saves a new client. Throws <see cref="ArgumentException"/> on invalid data.</summary>
    public async Task<Client> RegisterAsync(string name, string lastName, string personalNumber, string phone,
                           string email, string username, string password)
    {
        if (IsUsernameTaken(username))
        {
            throw new ArgumentException("ეს მომხმარებლის სახელი დაკავებულია.");
        }

        if (IsPersonalNumberTaken(personalNumber))
        {
            throw new ArgumentException("ამ პირადი ნომრით მომხმარებელი უკვე არსებობს.");
        }

        ValidatePassword(password);

        // მონაცემების სისწორეს Client-ის კონსტრუქტორი ამოწმებს
        var client = new Client(name, lastName, personalNumber, phone, email, username, Hash(password));
        await repository.AddAsync(client);
        return client;
    }

    /// <summary>Returns the client if the credentials are correct, otherwise null. Blocked clients are refused.</summary>
    public Client? Login(string username, string password)
    {
        string hash = Hash(password);
        Client? client = repository.GetAll().FirstOrDefault(c =>
            string.Equals(c.Username, username, StringComparison.OrdinalIgnoreCase) && c.PasswordHash == hash);

        if (client is not null && client.IsBlocked)
        {
            throw new ArgumentException("თქვენი ანგარიში დაბლოკილია. მიმართეთ ბანკს.");
        }

        return client;
    }

    /// <summary>Opens a new card with a unique number for the client.</summary>
    public async Task<Card> OpenCardAsync(Client client, CardKind kind)
    {
        string number = GenerateCardNumber(kind);

        // ტიპის მიხედვით ვქმნით შესაბამის კლასს (პოლიმორფიზმი)
        Card card = kind == CardKind.Debit ? new DebitCard(number) : new CreditCard(number);

        client.AddCard(card);
        await repository.SaveChangesAsync();
        return card;
    }

    /// <summary>Generates a unique 16-digit number (starts with 4 for debit, 5 for credit).</summary>
    private string GenerateCardNumber(CardKind kind)
    {
        string prefix = kind == CardKind.Debit ? "4" : "5";
        string number;

        do
        {
            // 15 შემთხვევითი ციფრი; ვიმეორებთ, სანამ უნიკალური ნომერი არ მოვიდა
            number = prefix + string.Concat(Enumerable.Range(0, 15).Select(_ => Random.Shared.Next(0, 10)));
        }
        while (FindCard(number) is not null);

        return number;
    }

    /// <summary>Finds a card (and its owner) by the 16-digit number, or returns null.</summary>
    public (Client Owner, Card Card)? FindCard(string number)
    {
        foreach (Client client in repository.GetAll())
        {
            Card? card = client.Cards.FirstOrDefault(c => c.Number == number);
            if (card is not null)
            {
                return (client, card);
            }
        }

        return null;
    }

    /// <summary>Deposits money on a card, saves the file and records the transaction.</summary>
    public async Task DepositAsync(Card card, decimal amount)
    {
        card.Deposit(amount);
        await repository.SaveChangesAsync();
        await transactionRepository.AddAsync(new Transaction(TransactionType.Deposit, card.Number, amount, "შეტანა"));
    }

    /// <summary>Withdraws money (if the rules allow), saves and records. Returns false if not allowed.</summary>
    public async Task<bool> WithdrawAsync(Card card, decimal amount)
    {
        bool success = card.Withdraw(amount);
        if (success)
        {
            await repository.SaveChangesAsync();
            await transactionRepository.AddAsync(new Transaction(TransactionType.Withdrawal, card.Number, amount, "გამოტანა"));
        }

        return success;
    }

    /// <summary>Adds money to a card as a system operation (e.g. loan payout) and records it.</summary>
    public async Task CreditMoneyAsync(Card card, decimal amount, TransactionType type, string description)
    {
        card.Deposit(amount);
        await repository.SaveChangesAsync();
        await transactionRepository.AddAsync(new Transaction(type, card.Number, amount, description));
    }

    /// <summary>
    /// Takes money from a card as a system operation (e.g. loan repayment) and records it.
    /// Returns false if the card rules do not allow it.
    /// </summary>
    public async Task<bool> DebitMoneyAsync(Card card, decimal amount, TransactionType type, string description)
    {
        if (!card.Withdraw(amount))
        {
            return false;
        }

        await repository.SaveChangesAsync();
        await transactionRepository.AddAsync(new Transaction(type, card.Number, amount, description));
        return true;
    }

    /// <summary>
    /// Checks that the target card number is valid for a transfer from the given card.
    /// Throws <see cref="ArgumentException"/> with the reason otherwise.
    /// </summary>
    public void ValidateTransferTarget(Card from, string toNumber)
    {
        if (toNumber.Length != 16 || !toNumber.All(char.IsDigit))
        {
            throw new ArgumentException("ბარათის ნომერი უნდა იყოს 16 ციფრი.");
        }

        if (toNumber == from.Number)
        {
            throw new ArgumentException("იგივე ბარათზე გადარიცხვა შეუძლებელია.");
        }

        if (FindCard(toNumber) is null)
        {
            throw new ArgumentException("ასეთი ბარათი ვერ მოიძებნა.");
        }
    }

    /// <summary>
    /// Transfers money between two cards (possibly of different clients).
    /// Returns false when the sender's card rules do not allow the withdrawal.
    /// </summary>
    // async მეთოდს out პარამეტრი არ შეიძლება ჰქონდეს, ამიტომ receiverName-ს მენიუ თვითონ იღებს FindCard-ით
    public async Task<bool> TransferAsync(Client sender, Card from, string toNumber, decimal amount)
    {
        ValidateTransferTarget(from, toNumber);

        (Client Owner, Card Card) target = FindCard(toNumber)!.Value;
        string receiverName = target.Owner.FullName;

        // თანხის გადატანა lock-ებით ხდება (ორივე ბარათი ფიქსირებული თანმიმდევრობით იბლოკება) - deadlock-ი არ იქნება
        if (!Card.Transfer(from, target.Card, amount))
        {
            return false;
        }

        // ფაილში ჩაწერა უკვე lock-ის გარეთაა, რადგან lock-ში await არ შეიძლება
        await repository.SaveChangesAsync();

        // ორივე ბარათის ისტორიაში ვწერთ
        await transactionRepository.AddAsync(new Transaction(TransactionType.TransferOut, from.Number, amount, $"→ {receiverName}"));
        await transactionRepository.AddAsync(new Transaction(TransactionType.TransferIn, toNumber, amount, $"← {sender.FullName}"));
        return true;
    }

    /// <summary>All transactions of all cards of the client, newest first.</summary>
    public List<Transaction> GetTransactions(Client client)
    {
        HashSet<string> numbers = client.Cards.Select(c => c.Number).ToHashSet();

        return transactionRepository.GetAll()
            .Where(t => numbers.Contains(t.CardNumber))
            .OrderByDescending(t => t.Date)
            .ToList();
    }

    /// <summary>Personal statistics of the client: income, expense and expenses of the last 6 months.</summary>
    public ClientStats GetClientStats(Client client)
    {
        List<Transaction> items = GetTransactions(client);
        List<Transaction> expenses = items.Where(t => !t.IsIncome).ToList();

        // ბოლო 6 თვის ხარჯი: ძველიდან ახალისკენ
        var months = new List<MonthlyExpense>();
        DateTime firstOfMonth = new(DateTime.Today.Year, DateTime.Today.Month, 1);
        for (int i = 5; i >= 0; i--)
        {
            DateTime month = firstOfMonth.AddMonths(-i);
            decimal sum = expenses
                .Where(t => t.Date.Year == month.Year && t.Date.Month == month.Month)
                .Sum(t => t.Amount);
            months.Add(new MonthlyExpense($"{month:yyyy-MM}", sum));
        }

        return new ClientStats(
            items.Where(t => t.IsIncome).Sum(t => t.Amount),
            expenses.Sum(t => t.Amount),
            items.Count,
            expenses.Count > 0 ? expenses.Max(t => t.Amount) : 0m,
            expenses.Count > 0 ? expenses.Average(t => t.Amount) : 0m,
            months);
    }

    /// <summary>Closes a card; allowed only when its balance is exactly zero.</summary>
    public async Task CloseCardAsync(Client client, Card card)
    {
        if (card.Balance != 0)
        {
            throw new ArgumentException("ბარათის დახურვა შესაძლებელია მხოლოდ 0 ბალანსზე (გამოიტანე თანხა ან დაფარე ვალი).");
        }

        client.RemoveCard(card);
        await repository.SaveChangesAsync();
    }

    /// <summary>Deletes the client with all cards; allowed only when every card balance is zero.</summary>
    public async Task<bool> DeleteClientAsync(Client client)
    {
        if (client.Cards.Any(card => card.Balance != 0))
        {
            throw new ArgumentException("წაშლამდე ყველა ბარათის ბალანსი 0 უნდა იყოს.");
        }

        return await repository.DeleteAsync(client.Id);
    }
}
using System.Security.Cryptography;
using System.Text;
using Bank.Contracts;
using Bank.Models;

namespace Bank.Services;

/// <summary>Business logic of the bank: clients, cards, deposits and withdrawals.</summary>
public class ClientService
{
    private readonly IRepository<Client> repository;

    public ClientService(IRepository<Client> repository)
    {
        this.repository = repository;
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
    public Client Register(string name, string lastName, string personalNumber, string phone,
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
        repository.Add(client);
        return client;
    }

    /// <summary>Returns the client if the credentials are correct, otherwise null.</summary>
    public Client? Login(string username, string password)
    {
        string hash = Hash(password);
        return repository.GetAll().FirstOrDefault(c =>
            string.Equals(c.Username, username, StringComparison.OrdinalIgnoreCase) && c.PasswordHash == hash);
    }

    /// <summary>Opens a new card with a unique number for the client.</summary>
    public Card OpenCard(Client client, CardKind kind)
    {
        string number = GenerateCardNumber(kind);

        // ტიპის მიხედვით ვქმნით შესაბამის კლასს (პოლიმორფიზმი)
        Card card = kind == CardKind.Debit ? new DebitCard(number) : new CreditCard(number);

        client.AddCard(card);
        repository.SaveChanges();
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
        while (repository.GetAll().Any(c => c.Cards.Any(card => card.Number == number)));

        return number;
    }

    /// <summary>Deposits money on a card and saves the file.</summary>
    public void Deposit(Card card, decimal amount)
    {
        card.Deposit(amount);
        repository.SaveChanges();
    }

    /// <summary>Withdraws money from a card (if the rules allow) and saves. Returns false if not allowed.</summary>
    public bool Withdraw(Card card, decimal amount)
    {
        bool success = card.Withdraw(amount);
        if (success)
        {
            repository.SaveChanges();
        }

        return success;
    }

    /// <summary>Closes a card; allowed only when its balance is exactly zero.</summary>
    public void CloseCard(Client client, Card card)
    {
        if (card.Balance != 0)
        {
            throw new ArgumentException("ბარათის დახურვა შესაძლებელია მხოლოდ 0 ბალანსზე (გამოიტანე თანხა ან დაფარე ვალი).");
        }

        client.RemoveCard(card);
        repository.SaveChanges();
    }

    /// <summary>Deletes the client with all cards; allowed only when every card balance is zero.</summary>
    public bool DeleteClient(Client client)
    {
        if (client.Cards.Any(card => card.Balance != 0))
        {
            throw new ArgumentException("წაშლამდე ყველა ბარათის ბალანსი 0 უნდა იყოს.");
        }

        return repository.Delete(client.Id);
    }
}
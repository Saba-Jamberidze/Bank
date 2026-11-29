using System.Text.Json.Serialization;
using Bank.Contracts;

namespace Bank.Models;

/// <summary>
/// Base class for all bank accounts. Encapsulates the balance (private setter)
/// and defines rules that child classes can override (polymorphism).
/// </summary>
// ეს ატრიბუტები ფაილში ინახავს ანგარიშის ტიპს ("type"), რომ ჩატვირთვისას სწორი კლასი შეიქმნას
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(DebitAccount), "debit")]
[JsonDerivedType(typeof(CreditAccount), "credit")]
public abstract class BankAccount : IEntity
{
    public Guid Id { get; }
    public string Username { get; }
    public string PasswordHash { get; }

    // ბალანსს გარედან ვერავინ შეცვლის - მხოლოდ Deposit/Withdraw-ით (ინკაფსულაცია)
    public decimal Balance { get; private set; }

    /// <summary>Human readable account type name.</summary>
    [JsonIgnore]
    public abstract string TypeName { get; }

    /// <summary>The lowest balance allowed after a withdrawal.</summary>
    [JsonIgnore]
    public virtual decimal MinimumBalance => 0m;

    /// <summary>Short description of the withdrawal rules of this account type.</summary>
    [JsonIgnore]
    public virtual string RulesInfo => "ბალანსი 0-ზე ქვემოთ ვერ დაეშვება.";

    protected BankAccount(Guid id, string username, string passwordHash, decimal balance)
    {
        ValidateUsername(username);
        Id = id;
        Username = username;
        PasswordHash = passwordHash;
        Balance = balance;
    }

    /// <summary>Checks the username rules; throws <see cref="ArgumentException"/> if invalid.</summary>
    public static void ValidateUsername(string? username)
    {
        if (string.IsNullOrWhiteSpace(username) || username.Length < 3 || username.Length > 20)
        {
            throw new ArgumentException("მომხმარებლის სახელი უნდა იყოს 3-20 სიმბოლო.");
        }

        if (!username.All(c => char.IsLetterOrDigit(c) || c == '_'))
        {
            throw new ArgumentException("სახელში დაიშვება მხოლოდ ასოები, ციფრები და _.");
        }
    }

    /// <summary>Checks that an amount is positive and has at most 2 decimal places.</summary>
    protected static void ValidateAmount(decimal amount)
    {
        if (amount <= 0)
        {
            throw new ArgumentException("თანხა უნდა იყოს 0-ზე მეტი.");
        }

        if (decimal.Round(amount, 2) != amount)
        {
            throw new ArgumentException("თანხას მაქსიმუმ 2 ციფრი უნდა ჰქონდეს წერტილის შემდეგ.");
        }
    }

    /// <summary>Adds money to the account.</summary>
    public void Deposit(decimal amount)
    {
        ValidateAmount(amount);
        Balance += amount;
    }

    /// <summary>
    /// Takes money from the account. Returns false when the rules do not allow it.
    /// Child classes override this to add their own limits.
    /// </summary>
    public virtual bool Withdraw(decimal amount)
    {
        ValidateAmount(amount);

        // დარჩენილი ბალანსი არ უნდა იყოს მინიმუმზე ნაკლები
        if (Balance - amount < MinimumBalance)
        {
            return false;
        }

        Balance -= amount;
        return true;
    }

    /// <summary>Text with the main account information.</summary>
    public virtual string GetInfo() =>
        $"{TypeName} | მომხმარებელი: {Username} | ბალანსი: {Balance:F2} GEL";
}

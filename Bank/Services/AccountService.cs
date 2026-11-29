using System.Security.Cryptography;
using System.Text;
using Bank.Contracts;
using Bank.Models;

namespace Bank.Services;

/// <summary>Business logic of the bank: registration, login, deposit, withdrawal, account deletion.</summary>
public class AccountService
{
    private readonly IRepository<BankAccount> repository;

    public AccountService(IRepository<BankAccount> repository)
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

    /// <summary>True if an account with this username already exists (case-insensitive).</summary>
    public bool IsUsernameTaken(string username) =>
        repository.GetAll().Any(a => string.Equals(a.Username, username, StringComparison.OrdinalIgnoreCase));

    /// <summary>Creates and saves a new account. Throws <see cref="ArgumentException"/> on invalid data.</summary>
    public BankAccount Register(string username, string password, AccountKind kind)
    {
        BankAccount.ValidateUsername(username);
        ValidatePassword(password);

        if (IsUsernameTaken(username))
        {
            throw new ArgumentException("ეს მომხმარებლის სახელი დაკავებულია.");
        }

        string hash = Hash(password);

        // ტიპის მიხედვით ვქმნით შესაბამის კლასს (პოლიმორფიზმი)
        BankAccount account = kind == AccountKind.Debit
            ? new DebitAccount(username, hash)
            : new CreditAccount(username, hash);

        repository.Add(account);
        return account;
    }

    /// <summary>Returns the account if the credentials are correct, otherwise null.</summary>
    public BankAccount? Login(string username, string password)
    {
        string hash = Hash(password);
        return repository.GetAll().FirstOrDefault(a =>
            string.Equals(a.Username, username, StringComparison.OrdinalIgnoreCase) && a.PasswordHash == hash);
    }

    /// <summary>Deposits money and saves the file.</summary>
    public void Deposit(BankAccount account, decimal amount)
    {
        account.Deposit(amount);
        repository.SaveChanges();
    }

    /// <summary>Withdraws money (if rules allow) and saves the file. Returns false if not allowed.</summary>
    public bool Withdraw(BankAccount account, decimal amount)
    {
        bool success = account.Withdraw(amount);
        if (success)
        {
            repository.SaveChanges();
        }

        return success;
    }

    /// <summary>Permanently deletes the account from the file.</summary>
    public bool DeleteAccount(BankAccount account) => repository.Delete(account.Id);
}

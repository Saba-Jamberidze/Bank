using System.Text.Json.Serialization;

namespace Bank.Models;

/// <summary>Credit account: the bank lends money up to the credit limit; a negative balance is the debt.</summary>
public class CreditAccount : BankAccount
{
    /// <summary>Maximum debt the client is allowed to have.</summary>
    public const decimal CreditLimit = 1000m;

    public override string TypeName => "საკრედიტო (Credit)";

    // ბალანსი შეიძლება ჩავიდეს -1000-მდე; უარყოფითი ბალანსი = ვალი ბანკის წინაშე
    public override decimal MinimumBalance => -CreditLimit;

    public override string RulesInfo =>
        $"საკრედიტო ლიმიტი: {CreditLimit:F0} GEL (ბალანსი {-CreditLimit:F0}-მდე შეიძლება ჩავიდეს).";

    /// <summary>Current debt to the bank (0 when the balance is not negative).</summary>
    [JsonIgnore]
    public decimal Debt => Balance < 0 ? -Balance : 0m;

    /// <summary>Creates a brand new account with zero balance.</summary>
    public CreditAccount(string username, string passwordHash)
        : base(Guid.NewGuid(), username, passwordHash, 0m)
    {
    }

    /// <summary>Used by the JSON deserializer to restore an existing account.</summary>
    [JsonConstructor]
    public CreditAccount(Guid id, string username, string passwordHash, decimal balance)
        : base(id, username, passwordHash, balance)
    {
    }

    /// <summary>Adds the current debt to the standard info text (method overriding).</summary>
    public override string GetInfo() =>
        $"{base.GetInfo()} | ვალი: {Debt:F2} GEL | ხელმისაწვდომი: {Balance - MinimumBalance:F2} GEL";
}
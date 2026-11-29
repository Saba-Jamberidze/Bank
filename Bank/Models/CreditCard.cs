using System.Text.Json.Serialization;

namespace Bank.Models;

/// <summary>Credit card: the bank lends money up to the credit limit; a negative balance is the debt.</summary>
public class CreditCard : Card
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

    /// <summary>Creates a brand new card with zero balance.</summary>
    public CreditCard(string number) : base(number, 0m)
    {
    }

    /// <summary>Used by the JSON deserializer to restore an existing card.</summary>
    [JsonConstructor]
    public CreditCard(string number, decimal balance) : base(number, balance)
    {
    }

    /// <summary>Adds the debt and available funds to the standard info text (method overriding).</summary>
    public override string GetInfo() =>
        $"{base.GetInfo()} | ვალი: {Debt:F2} | ხელმისაწვდომი: {Balance - MinimumBalance:F2}";
}
using System.Text.Json.Serialization;

namespace Bank.Models;

/// <summary>Debit card: only the client's own money can be spent, the balance never goes below zero.</summary>
public class DebitCard : Card
{
    public override string TypeName => "სადებეტო (Debit)";

    public override string RulesInfo => "ბალანსი 0-ზე ქვემოთ ვერ დაეშვება (მხოლოდ საკუთარი თანხის ხარჯვა).";

    /// <summary>Creates a brand new card with zero balance.</summary>
    public DebitCard(string number) : base(number, 0m)
    {
    }

    /// <summary>Used by the JSON deserializer to restore an existing card.</summary>
    [JsonConstructor]
    public DebitCard(string number, decimal balance) : base(number, balance)
    {
    }
}
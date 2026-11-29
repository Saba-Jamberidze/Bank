using System.Text.Json.Serialization;

namespace Bank.Models;

/// <summary>Debit account: only the client's own money can be spent, the balance never goes below zero.</summary>
public class DebitAccount : BankAccount
{
    public override string TypeName => "სადებეტო (Debit)";

    public override string RulesInfo => "ბალანსი 0-ზე ქვემოთ ვერ დაეშვება (მხოლოდ საკუთარი თანხის ხარჯვა).";

    /// <summary>Creates a brand new account with zero balance.</summary>
    public DebitAccount(string username, string passwordHash)
        : base(Guid.NewGuid(), username, passwordHash, 0m)
    {
    }

    /// <summary>Used by the JSON deserializer to restore an existing account.</summary>
    [JsonConstructor]
    public DebitAccount(Guid id, string username, string passwordHash, decimal balance)
        : base(id, username, passwordHash, balance)
    {
    }
}
using System.Text.Json.Serialization;
using Bank.Contracts;

namespace Bank.Models;

/// <summary>Kinds of operations that are stored in the transaction history.</summary>
/// <summary>Kinds of operations that are stored in the transaction history.</summary>
public enum TransactionType
{
    Deposit,
    Withdrawal,
    TransferOut,
    TransferIn,
    LoanPayout,
    LoanRepayment
}

/// <summary>One recorded operation on a card (deposit, withdrawal or transfer).</summary>
public class Transaction : IEntity
{
    public Guid Id { get; }
    public DateTime Date { get; }
    public TransactionType Type { get; }
    public string CardNumber { get; }
    public decimal Amount { get; }
    public string Description { get; }

    /// <summary>True when the money came to the card (deposit or incoming transfer).</summary>
    [JsonIgnore]
    public bool IsIncome => Type is TransactionType.Deposit or TransactionType.TransferIn or TransactionType.LoanPayout;

    /// <summary>Creates a new transaction stamped with the current time.</summary>
    public Transaction(TransactionType type, string cardNumber, decimal amount, string description)
        : this(Guid.NewGuid(), DateTime.Now, type, cardNumber, amount, description)
    {
    }

    /// <summary>Used by the JSON deserializer to restore a saved transaction.</summary>
    [JsonConstructor]
    public Transaction(Guid id, DateTime date, TransactionType type, string cardNumber,
                       decimal amount, string description)
    {
        Id = id;
        Date = date;
        Type = type;
        CardNumber = cardNumber;
        Amount = amount;
        Description = description;
    }
}
using System.Text.Json.Serialization;
using Bank.Contracts;

namespace Bank.Models;

/// <summary>Life cycle of a loan.</summary>
public enum LoanStatus
{
    Pending,
    Approved,
    Rejected,
    Paid
}

/// <summary>A loan requested by a client; it becomes active only after the admin approves it.</summary>
public class Loan : IEntity
{
    public Guid Id { get; }
    public Guid ClientId { get; }

    /// <summary>The card that receives the money.</summary>
    public string CardNumber { get; }
    public decimal Principal { get; }
    public decimal AnnualRatePercent { get; }
    public int Months { get; }
    public decimal MonthlyPayment { get; }
    public DateTime RequestedAt { get; }

    // სტატუსს და გადახდილ თვეებს მხოლოდ თვითონ კლასი ცვლის (ინკაფსულაცია)
    public LoanStatus Status { get; private set; }
    public int PaidInstallments { get; private set; }

    /// <summary>Total amount the client has to return.</summary>
    [JsonIgnore]
    public decimal TotalToPay => MonthlyPayment * Months;

    /// <summary>Amount that is still unpaid.</summary>
    [JsonIgnore]
    public decimal RemainingToPay => MonthlyPayment * (Months - PaidInstallments);

    /// <summary>True while the loan is waiting for a decision or is being repaid.</summary>
    [JsonIgnore]
    public bool IsOpen => Status is LoanStatus.Pending or LoanStatus.Approved;

    /// <summary>Creates a new pending loan request.</summary>
    public Loan(Guid clientId, string cardNumber, decimal principal, decimal annualRatePercent,
                int months, decimal monthlyPayment)
        : this(Guid.NewGuid(), clientId, cardNumber, principal, annualRatePercent, months,
               monthlyPayment, DateTime.Now, LoanStatus.Pending, 0)
    {
    }

    /// <summary>Used by the JSON deserializer to restore a saved loan.</summary>
    [JsonConstructor]
    public Loan(Guid id, Guid clientId, string cardNumber, decimal principal, decimal annualRatePercent,
                int months, decimal monthlyPayment, DateTime requestedAt, LoanStatus status, int paidInstallments)
    {
        Id = id;
        ClientId = clientId;
        CardNumber = cardNumber;
        Principal = principal;
        AnnualRatePercent = annualRatePercent;
        Months = months;
        MonthlyPayment = monthlyPayment;
        RequestedAt = requestedAt;
        Status = status;
        PaidInstallments = paidInstallments;
    }

    /// <summary>Marks a pending loan as approved.</summary>
    public void Approve()
    {
        if (Status != LoanStatus.Pending)
        {
            throw new ArgumentException("მხოლოდ განსახილველი სესხის დადასტურებაა შესაძლებელი.");
        }

        Status = LoanStatus.Approved;
    }

    /// <summary>Marks a pending loan as rejected.</summary>
    public void Reject()
    {
        if (Status != LoanStatus.Pending)
        {
            throw new ArgumentException("მხოლოდ განსახილველი სესხის უარყოფაა შესაძლებელი.");
        }

        Status = LoanStatus.Rejected;
    }

    /// <summary>Registers one paid installment; the loan becomes Paid after the last one.</summary>
    public void RegisterPayment()
    {
        if (Status != LoanStatus.Approved)
        {
            throw new ArgumentException("ამ სესხზე გადახდა შეუძლებელია.");
        }

        PaidInstallments++;
        if (PaidInstallments >= Months)
        {
            Status = LoanStatus.Paid;
        }
    }
}
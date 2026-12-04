using Bank.Contracts;
using Bank.Models;

namespace Bank.Services;

/// <summary>Business logic of loans: request, approval, rejection and repayment.</summary>
public class LoanService
{
    public const decimal MinAmount = 100m;
    public const decimal MaxAmount = 10000m;
    public const int MinMonths = 3;
    public const int MaxMonths = 36;
    public const decimal AnnualRatePercent = 12m;

    private readonly IRepository<Loan> loanRepository;
    private readonly ClientService clientService;

    public LoanService(IRepository<Loan> loanRepository, ClientService clientService)
    {
        this.loanRepository = loanRepository;
        this.clientService = clientService;
    }

    /// <summary>Checks the requested amount; throws <see cref="ArgumentException"/> if invalid.</summary>
    public static void ValidateAmount(decimal amount)
    {
        if (amount < MinAmount || amount > MaxAmount)
        {
            throw new ArgumentException($"თანხა უნდა იყოს {MinAmount:F0}-{MaxAmount:F0} GEL.");
        }

        if (decimal.Round(amount, 2) != amount)
        {
            throw new ArgumentException("თანხას მაქსიმუმ 2 ციფრი უნდა ჰქონდეს წერტილის შემდეგ.");
        }
    }

    /// <summary>Checks the requested term; throws <see cref="ArgumentException"/> if invalid.</summary>
    public static void ValidateMonths(int months)
    {
        if (months < MinMonths || months > MaxMonths)
        {
            throw new ArgumentException($"ვადა უნდა იყოს {MinMonths}-{MaxMonths} თვე.");
        }
    }

    /// <summary>Monthly payment by the annuity formula: P * r / (1 - (1 + r)^-n).</summary>
    public static decimal CalculateMonthlyPayment(decimal principal, int months)
    {
        double monthlyRate = (double)AnnualRatePercent / 100 / 12;
        double payment = (double)principal * monthlyRate / (1 - Math.Pow(1 + monthlyRate, -months));
        return Math.Round((decimal)payment, 2);
    }

    /// <summary>Creates a pending loan request for the client.</summary>
    public async Task<Loan> RequestLoanAsync(Client client, Card payoutCard, decimal amount, int months)
    {
        ValidateAmount(amount);
        ValidateMonths(months);

        if (GetLoansOf(client).Any(loan => loan.IsOpen))
        {
            throw new ArgumentException("გაქვს განხილვაში მყოფი ან გადასახდელი სესხი.");
        }

        var loan = new Loan(client.Id, payoutCard.Number, amount, AnnualRatePercent,
                            months, CalculateMonthlyPayment(amount, months));
        await loanRepository.AddAsync(loan);
        return loan;
    }

    /// <summary>All loans, newest first (for the admin).</summary>
    public List<Loan> GetAll() =>
        loanRepository.GetAll().OrderByDescending(loan => loan.RequestedAt).ToList();

    /// <summary>Loans waiting for the admin's decision.</summary>
    public List<Loan> GetPending() =>
        GetAll().Where(loan => loan.Status == LoanStatus.Pending).ToList();

    /// <summary>Loans of one client, newest first.</summary>
    public List<Loan> GetLoansOf(Client client) =>
        GetAll().Where(loan => loan.ClientId == client.Id).ToList();

    /// <summary>True while the client has a loan that is waiting for a decision or is still being repaid.</summary>
    public bool HasOpenLoan(Client client) => GetLoansOf(client).Any(loan => loan.IsOpen);

    /// <summary>True if an open loan pays out to (or is repaid from) the given card number.</summary>
    public bool IsCardUsedByOpenLoan(string cardNumber) =>
        loanRepository.GetAll().Any(loan => loan.IsOpen && loan.CardNumber == cardNumber);

    /// <summary>Approves a loan and pays the money to the chosen card.</summary>
    public async Task ApproveAsync(Loan loan)
    {
        if (loan.Status != LoanStatus.Pending)
        {
            throw new ArgumentException("მხოლოდ განსახილველი სესხის დადასტურებაა შესაძლებელი.");
        }

        var target = clientService.FindCard(loan.CardNumber)
            ?? throw new ArgumentException("კლიენტის ბარათი აღარ არსებობს.");

        await clientService.CreditMoneyAsync(target.Card, loan.Principal, TransactionType.LoanPayout, "სესხის ჩარიცხვა");
        loan.Approve();
        await loanRepository.SaveChangesAsync();
    }

    /// <summary>Rejects a pending loan.</summary>
    public async Task RejectAsync(Loan loan)
    {
        loan.Reject();
        await loanRepository.SaveChangesAsync();
    }

    /// <summary>Pays one monthly installment from the card. Returns false if the card rules do not allow it.</summary>
    public async Task<bool> PayInstallmentAsync(Loan loan, Card card)
    {
        if (loan.Status != LoanStatus.Approved)
        {
            throw new ArgumentException("ამ სესხზე გადახდა შეუძლებელია.");
        }

        string description = $"სესხის გადახდა ({loan.PaidInstallments + 1}/{loan.Months})";
        if (!await clientService.DebitMoneyAsync(card, loan.MonthlyPayment, TransactionType.LoanRepayment, description))
        {
            return false;
        }

        loan.RegisterPayment();
        await loanRepository.SaveChangesAsync();
        return true;
    }
}
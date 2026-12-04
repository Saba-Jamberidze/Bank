using Bank.Models;

namespace Bank.UI;

/// <summary>Text representations of objects, shared by the menus.</summary>
public static class Display
{
    /// <summary>Georgian name of a loan status.</summary>
    public static string StatusLabel(LoanStatus status) => status switch
    {
        LoanStatus.Pending => "განხილვაშია",
        LoanStatus.Approved => "აქტიური",
        LoanStatus.Rejected => "უარყოფილია",
        LoanStatus.Paid => "დაფარულია",
        _ => "?"
    };

    /// <summary>One-line description of a loan.</summary>
    public static string LoanLabel(Loan loan) =>
        $"{loan.RequestedAt:yyyy-MM-dd} | {loan.Principal:F2} GEL | {loan.Months} თვე | " +
        $"თვიური {loan.MonthlyPayment:F2} | გადახდილი {loan.PaidInstallments}/{loan.Months} | " +
        StatusLabel(loan.Status);
}
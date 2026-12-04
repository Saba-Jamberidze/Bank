namespace Bank.Models;

/// <summary>Overall statistics of the bank (shown to the admin).</summary>
public record BankStats(
    int Clients,
    int BlockedClients,
    int DebitCards,
    int CreditCards,
    decimal TotalBalance,
    decimal TotalDebt,
    int PendingLoans,
    int ActiveLoans,
    decimal IssuedLoans,
    decimal LoansLeftToPay,
    int TransactionCount,
    decimal TotalDeposited);

/// <summary>Expenses of one calendar month.</summary>
public record MonthlyExpense(string Month, decimal Amount);

/// <summary>Personal statistics of one client.</summary>
public record ClientStats(
    decimal Income,
    decimal Expense,
    int TransactionCount,
    decimal LargestExpense,
    decimal AverageExpense,
    List<MonthlyExpense> Months);
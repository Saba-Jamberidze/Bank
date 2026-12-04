using Bank.Contracts;
using Bank.Models;

namespace Bank.Services;

/// <summary>Administrator operations: login, client management and the transaction overview.</summary>
public class AdminService
{
    private readonly IRepository<Client> clientRepository;
    private readonly IRepository<Transaction> transactionRepository;
    private readonly IRepository<Loan> loanRepository;

    // ადმინის პაროლი კოდში განისაზღვრება და ჰეშად ინახება მეხსიერებაში
    private readonly string passwordHash = ClientService.Hash("admin123");

    public AdminService(IRepository<Client> clientRepository,
                        IRepository<Transaction> transactionRepository,
                        IRepository<Loan> loanRepository)
    {
        this.clientRepository = clientRepository;
        this.transactionRepository = transactionRepository;
        this.loanRepository = loanRepository;
    }

    /// <summary>Returns the admin if the credentials are correct, otherwise null.</summary>
    public Admin? Login(string username, string password) =>
        string.Equals(username, Admin.DefaultUsername, StringComparison.OrdinalIgnoreCase)
        && ClientService.Hash(password) == passwordHash
            ? new Admin()
            : null;

    /// <summary>All clients.</summary>
    public IReadOnlyList<Client> GetClients() => clientRepository.GetAll();

    /// <summary>Finds a client by id, or null.</summary>
    public Client? GetClient(Guid id) => clientRepository.GetById(id);

    /// <summary>Blocks or unblocks a client and saves the file.</summary>
    public async Task SetBlockedAsync(Client client, bool blocked)
    {
        client.SetBlocked(blocked);
        await clientRepository.SaveChangesAsync();
    }

    /// <summary>The latest transactions of all clients, newest first.</summary>
    public List<Transaction> GetRecentTransactions(int count) =>
        transactionRepository.GetAll()
            .OrderByDescending(t => t.Date)
            .Take(count)
            .ToList();

    /// <summary>Calculates the overall statistics of the bank.</summary>
    public BankStats GetBankStats()
    {
        List<Card> cards = clientRepository.GetAll().SelectMany(c => c.Cards).ToList();
        IReadOnlyList<Loan> loans = loanRepository.GetAll();

        return new BankStats(
            Clients: clientRepository.GetAll().Count,
            BlockedClients: clientRepository.GetAll().Count(c => c.IsBlocked),
            DebitCards: cards.OfType<DebitCard>().Count(),
            CreditCards: cards.OfType<CreditCard>().Count(),
            // ჯამურ ბალანსში მხოლოდ დადებით ბალანსებს ვითვლით, ვალს ცალკე
            TotalBalance: cards.Where(c => c.Balance > 0).Sum(c => c.Balance),
            TotalDebt: cards.OfType<CreditCard>().Sum(c => c.Debt),
            PendingLoans: loans.Count(l => l.Status == LoanStatus.Pending),
            ActiveLoans: loans.Count(l => l.Status == LoanStatus.Approved),
            IssuedLoans: loans.Where(l => l.Status is LoanStatus.Approved or LoanStatus.Paid).Sum(l => l.Principal),
            LoansLeftToPay: loans.Where(l => l.Status == LoanStatus.Approved).Sum(l => l.RemainingToPay),
            TransactionCount: transactionRepository.GetAll().Count,
            TotalDeposited: transactionRepository.GetAll()
                .Where(t => t.Type == TransactionType.Deposit)
                .Sum(t => t.Amount));
    }
}
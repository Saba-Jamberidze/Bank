using Bank.Contracts;
using Bank.Models;

namespace Bank.Services;

/// <summary>Administrator operations: login, client management and the transaction overview.</summary>
public class AdminService
{
    private readonly IRepository<Client> clientRepository;
    private readonly IRepository<Transaction> transactionRepository;

    // ადმინის პაროლი კოდში განისაზღვრება და ჰეშად ინახება მეხსიერებაში
    private readonly string passwordHash = ClientService.Hash("admin123");

    public AdminService(IRepository<Client> clientRepository, IRepository<Transaction> transactionRepository)
    {
        this.clientRepository = clientRepository;
        this.transactionRepository = transactionRepository;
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
    public void SetBlocked(Client client, bool blocked)
    {
        client.SetBlocked(blocked);
        clientRepository.SaveChanges();
    }

    /// <summary>The latest transactions of all clients, newest first.</summary>
    public List<Transaction> GetRecentTransactions(int count) =>
        transactionRepository.GetAll()
            .OrderByDescending(t => t.Date)
            .Take(count)
            .ToList();
}
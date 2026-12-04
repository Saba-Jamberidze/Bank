//https://github.com/Saba-Jamberidze/Bank

using Bank.Models;
using Bank.Repositories;
using Bank.Services;
using Bank.UI;

// ქართული ტექსტისთვის
Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.InputEncoding = System.Text.Encoding.UTF8;

// ობიექტების აწყობა: ფაილი -> რეპოზიტორია -> სერვისი -> მენიუ
// სამ ფაილს ერთდროულად (პარალელურად) ვტვირთავთ: ჯერ სამივე Task იწყება, მერე Task.WhenAll-ით ველოდებით

Task<Repository<Client>> clientsTask = Repository<Client>.CreateAsync(new JsonFileService<Client>("clients.json"));
Task<Repository<Transaction>> transactionsTask = Repository<Transaction>.CreateAsync(new JsonFileService<Transaction>("transactions.json"));
Task<Repository<Loan>> loansTask = Repository<Loan>.CreateAsync(new JsonFileService<Loan>("loans.json"));

await Task.WhenAll(clientsTask, transactionsTask, loansTask);

var repository = await clientsTask;
var transactionRepository = await transactionsTask;
var loanRepository = await loansTask;

var clientService = new ClientService(repository, transactionRepository);
var loanService = new LoanService(loanRepository, clientService);
var adminService = new AdminService(repository, transactionRepository, loanRepository);

try
{
    await new MainMenu(clientService, loanService, adminService).RunAsync();
}
catch (Exception ex)
{
    Console.WriteLine($"მოულოდნელი შეცდომა: {ex.Message}");
}
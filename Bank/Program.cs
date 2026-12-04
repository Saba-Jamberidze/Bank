//https://github.com/Saba-Jamberidze/Bank

using Bank.Models;
using Bank.Repositories;
using Bank.Services;
using Bank.UI;

// ქართული ტექსტისთვის
Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.InputEncoding = System.Text.Encoding.UTF8;

// ობიექტების აწყობა: ფაილი -> რეპოზიტორია -> სერვისი -> მენიუ
var repository = new Repository<Client>(new JsonFileService<Client>("clients.json"));
var transactionRepository = new Repository<Transaction>(new JsonFileService<Transaction>("transactions.json"));
var clientService = new ClientService(repository, transactionRepository);

try
{
    new MainMenu(clientService).Run();
}
catch (Exception ex)
{
    Console.WriteLine($"მოულოდნელი შეცდომა: {ex.Message}");
}
using Bank.Models;
using Bank.Repositories;
using Bank.Services;
using Bank.UI;

// ქართული ტექსტისთვის
Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.InputEncoding = System.Text.Encoding.UTF8;

// ობიექტების აწყობა: ფაილი -> რეპოზიტორია -> სერვისი -> მენიუ
var repository = new Repository<BankAccount>(new JsonFileService<BankAccount>("accounts.json"));
var accountService = new AccountService(repository);

try
{
    new MainMenu(accountService).Run();
}
catch (Exception ex)
{
    Console.WriteLine($"მოულოდნელი შეცდომა: {ex.Message}");
}

using Bank.Models;
using Bank.Services;

namespace Bank.UI;

/// <summary>Menu of a logged-in client: cards, deposit, withdrawal, profile, delete account.</summary>
public class ClientMenu
{
    private static readonly string[] Options =
    {
        "ჩემი ბარათები",
        "ახალი ბარათის გახსნა",
        "თანხის შეტანა ბარათზე",
        "თანხის გამოტანა ბარათიდან",
        "ბარათის დახურვა",
        "ჩემი პროფილი",
        "მომხმარებლის წაშლა"
    };

    private static readonly string[] CardTypes = { "სადებეტო (Debit)", "საკრედიტო (Credit)" };

    private readonly ClientService clientService;
    private readonly Client client;

    // მომხმარებლის წაშლის შემდეგ მენიუდან გამოსასვლელად
    private bool deleted;

    public ClientMenu(ClientService clientService, Client client)
    {
        this.clientService = clientService;
        this.client = client;
    }

    /// <summary>Menu loop until the client logs out or deletes the account.</summary>
    public void Run()
    {
        while (!deleted)
        {
            int choice = ConsoleInput.ShowMenu($"გამარჯობა, {client.Name}", Options, "გასვლა (logout)");
            switch (choice)
            {
                case 1: ConsoleInput.Execute(ShowCards); break;
                case 2: ConsoleInput.Execute(OpenCard); break;
                case 3: ConsoleInput.Execute(Deposit); break;
                case 4: ConsoleInput.Execute(Withdraw); break;
                case 5: ConsoleInput.Execute(CloseCard); break;
                case 6: ConsoleInput.Execute(ShowProfile); break;
                case 7: ConsoleInput.Execute(DeleteClient); break;
                case 0: return;
            }
        }
    }

    /// <summary>Lets the client pick one of own cards.</summary>
    private Card ChooseCard(string title)
    {
        int index = ConsoleInput.ChooseIndex(title, client.Cards, card => card.GetInfo());
        return client.Cards[index];
    }

    private void ShowCards()
    {
        if (client.Cards.Count == 0)
        {
            Console.WriteLine("ბარათები ჯერ არ გაქვს.");
            return;
        }

        Console.WriteLine();
        foreach (Card card in client.Cards)
        {
            Console.WriteLine(card.GetInfo());
        }

        Console.WriteLine($"\nჯამური ბალანსი ყველა ბარათზე: {client.TotalBalance:F2} GEL");
    }

    private void OpenCard()
    {
        Console.WriteLine("\nბარათის ტიპი:");
        for (int i = 0; i < CardTypes.Length; i++)
        {
            Console.WriteLine($"  {i + 1}. {CardTypes[i]}");
        }

        int choice = ConsoleInput.ReadValid(
            () => int.TryParse(ConsoleInput.ReadText("არჩევანი (1 ან 2)"), out int n) ? n : 0,
            n =>
            {
                if (n < 1 || n > CardTypes.Length)
                {
                    throw new ArgumentException("აირჩიე 1 ან 2.");
                }
            });

        CardKind kind = choice == 1 ? CardKind.Debit : CardKind.Credit;
        Card card = clientService.OpenCard(client, kind);

        Console.WriteLine($"\nბარათი გაიხსნა: {card.FormattedNumber}");
        Console.WriteLine($"წესები: {card.RulesInfo}");
    }

    private void Deposit()
    {
        Card card = ChooseCard("აირჩიე ბარათი:");

        // ვალიდაციად ვიყენებთ თვითონ შეტანას: არასწორ თანხაზე იგივე ველს ისევ ვკითხულობთ
        ConsoleInput.ReadValid(
            () => ConsoleInput.ReadAmount("შესატანი თანხა"),
            value => clientService.Deposit(card, value));

        Console.WriteLine($"თანხა შეტანილია. ახალი ბალანსი: {card.Balance:F2} GEL");
    }

    private void Withdraw()
    {
        Card card = ChooseCard("აირჩიე ბარათი:");
        Console.WriteLine($"წესები: {card.RulesInfo}");

        decimal amount = ConsoleInput.ReadAmount("გამოსატანი თანხა");
        if (clientService.Withdraw(card, amount))
        {
            Console.WriteLine($"თანხა გამოტანილია. ახალი ბალანსი: {card.Balance:F2} GEL");
        }
        else
        {
            Console.WriteLine("გამოტანა ვერ მოხერხდა (არასაკმარისი ბალანსი ან ლიმიტი).");
        }
    }

    private void CloseCard()
    {
        Card card = ChooseCard("რომელი ბარათი დავხუროთ:");
        clientService.CloseCard(client, card);
        Console.WriteLine("ბარათი დაიხურა.");
    }

    private void ShowProfile() => Console.WriteLine($"\n{client.GetInfo()}");

    private void DeleteClient()
    {
        Console.WriteLine("ყურადღება: მომხმარებელი და ყველა ბარათი სამუდამოდ წაიშლება.");
        string answer = ConsoleInput.ReadText("დასადასტურებლად დაწერე: დიახ");

        if (answer.Equals("დიახ", StringComparison.OrdinalIgnoreCase) && clientService.DeleteClient(client))
        {
            deleted = true;
            Console.WriteLine("მომხმარებელი წაიშალა.");
        }
        else
        {
            Console.WriteLine("წაშლა გაუქმდა.");
        }
    }
}
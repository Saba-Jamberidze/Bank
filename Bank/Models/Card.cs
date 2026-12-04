using System.Text.Json.Serialization;

namespace Bank.Models;

/// <summary>
/// Base class for all bank cards. Every card has its own unique 16-digit number and its own balance.
/// The balance is encapsulated (private setter) and child classes override the rules (polymorphism).
/// </summary>
// ეს ატრიბუტები ფაილში ინახავს ბარათის ტიპს ("type"), რომ ჩატვირთვისას სწორი კლასი შეიქმნას
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(DebitCard), "debit")]
[JsonDerivedType(typeof(CreditCard), "credit")]
public abstract class Card
{
    // ბალანსის ცვლილებას ერთდროულად ორი თრედი არ უნდა ახორციელებდეს (მასწავლებლის BankAccount-ის მსგავსად)
    private readonly Lock balanceLock = new();

    /// <summary>Unique 16-digit card number.</summary>
    public string Number { get; }

    // ბალანსს გარედან ვერავინ შეცვლის - მხოლოდ Deposit/Withdraw-ით (ინკაფსულაცია)
    public decimal Balance { get; private set; }

    /// <summary>Human readable card type name.</summary>
    [JsonIgnore]
    public abstract string TypeName { get; }

    /// <summary>The lowest balance allowed after a withdrawal.</summary>
    [JsonIgnore]
    public virtual decimal MinimumBalance => 0m;

    /// <summary>Short description of the rules of this card type.</summary>
    [JsonIgnore]
    public virtual string RulesInfo => "ბალანსი 0-ზე ქვემოთ ვერ დაეშვება.";

    /// <summary>Card number in groups of four digits, e.g. "4123 4567 8901 2345".</summary>
    [JsonIgnore]
    public string FormattedNumber =>
        string.Join(' ', Enumerable.Range(0, 4).Select(i => Number.Substring(i * 4, 4)));

    protected Card(string number, decimal balance)
    {
        if (number.Length != 16 || !number.All(char.IsDigit))
        {
            throw new ArgumentException("ბარათის ნომერი უნდა იყოს 16 ციფრი.");
        }

        Number = number;
        Balance = balance;
    }

    /// <summary>Checks that an amount is positive and has at most 2 decimal places.</summary>
    protected static void ValidateAmount(decimal amount)
    {
        if (amount <= 0)
        {
            throw new ArgumentException("თანხა უნდა იყოს 0-ზე მეტი.");
        }

        if (decimal.Round(amount, 2) != amount)
        {
            throw new ArgumentException("თანხას მაქსიმუმ 2 ციფრი უნდა ჰქონდეს წერტილის შემდეგ.");
        }
    }

    /// <summary>Adds money to the card.</summary>
    public void Deposit(decimal amount)
    {
        ValidateAmount(amount);

        lock (balanceLock)
        {
            Balance += amount;
        }
    }

    /// <summary>Takes money from the card. Returns false when the rules do not allow it.</summary>
    public virtual bool Withdraw(decimal amount)
    {
        ValidateAmount(amount);

        // შემოწმება და გამოკლება ერთ lock-ში უნდა იყოს, თორემ ორი თრედი ერთდროულად გაივლის შემოწმებას
        lock (balanceLock)
        {
            // დარჩენილი ბალანსი არ უნდა იყოს მინიმუმზე ნაკლები
            if (Balance - amount < MinimumBalance)
            {
                return false;
            }

            Balance -= amount;
            return true;
        }
    }

    /// <summary>
    /// Moves money from one card to another. Both cards are locked in a fixed order (by card number),
    /// so two opposite transfers at the same time can never create a deadlock.
    /// Returns false when the sender's card rules do not allow the withdrawal.
    /// </summary>
    public static bool Transfer(Card from, Card to, decimal amount)
    {
        ValidateAmount(amount);

        // ყოველთვის ჯერ "პატარა" ნომრის ბარათს ვბლოკავთ - ბლოკირების თანმიმდევრობა ყველა თრედში ერთნაირია
        Card first = string.CompareOrdinal(from.Number, to.Number) < 0 ? from : to;
        Card second = first == from ? to : from;

        lock (first.balanceLock)
        {
            lock (second.balanceLock)
            {
                // Lock რეენტრანტულია: Withdraw/Deposit იგივე თრედიდან თავის lock-ს ისევ იღებს
                if (!from.Withdraw(amount))
                {
                    return false;
                }

                to.Deposit(amount);
                return true;
            }
        }
    }

    /// <summary>Text with the main card information.</summary>
    public virtual string GetInfo() =>
        $"{FormattedNumber} | {TypeName} | ბალანსი: {Balance:F2} GEL";
}
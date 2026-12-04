using System.Net.Mail;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Bank.Contracts;

namespace Bank.Models;

/// <summary>A bank client: personal data, login data and any number of cards.</summary>
public class Client : IEntity
{
    public Guid Id { get; }
    public string Name { get; }
    public string LastName { get; }
    public string PersonalNumber { get; }
    public string Phone { get; }
    public string Email { get; }
    public string Username { get; }
    public string PasswordHash { get; }

    /// <summary>All cards of this client (a client may have several).</summary>
    [JsonInclude]
    public List<Card> Cards { get; private set; } = new();

    /// <summary>True when the admin has blocked this client; a blocked client cannot log in.</summary>
    [JsonInclude]
    public bool IsBlocked { get; private set; }

    [JsonIgnore]
    public string FullName => $"{Name} {LastName}";

    /// <summary>Sum of balances of all cards.</summary>
    [JsonIgnore]
    public decimal TotalBalance => Cards.Sum(card => card.Balance);

    /// <summary>Creates a brand new client without cards.</summary>
    public Client(string name, string lastName, string personalNumber, string phone,
                  string email, string username, string passwordHash)
        : this(Guid.NewGuid(), name, lastName, personalNumber, phone, email, username, passwordHash)
    {
    }

    /// <summary>Used by the JSON deserializer to restore an existing client.</summary>
    [JsonConstructor]
    public Client(Guid id, string name, string lastName, string personalNumber, string phone,
                  string email, string username, string passwordHash)
    {
        ValidateName(name);
        ValidateName(lastName);
        ValidatePersonalNumber(personalNumber);
        ValidatePhone(phone);
        ValidateEmail(email);
        ValidateUsername(username);

        Id = id;
        Name = name;
        LastName = lastName;
        PersonalNumber = personalNumber;
        Phone = phone;
        Email = email;
        Username = username;
        PasswordHash = passwordHash;
    }

    /// <summary>Name/last name: 2-30 characters, letters, space or hyphen only.</summary>
    public static void ValidateName(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length < 2 || value.Length > 30)
        {
            throw new ArgumentException("უნდა იყოს 2-30 სიმბოლო.");
        }

        if (!value.All(c => char.IsLetter(c) || c == ' ' || c == '-'))
        {
            throw new ArgumentException("დაიშვება მხოლოდ ასოები.");
        }
    }

    /// <summary>Personal number: exactly 11 digits.</summary>
    public static void ValidatePersonalNumber(string? value)
    {
        if (value is null || value.Length != 11 || !value.All(char.IsDigit))
        {
            throw new ArgumentException("პირადი ნომერი უნდა იყოს ზუსტად 11 ციფრი.");
        }
    }

    /// <summary>Phone: Georgian mobile number, 9 digits starting with 5.</summary>
    public static void ValidatePhone(string? value)
    {
        if (value is null || !Regex.IsMatch(value, @"^5\d{8}$"))
        {
            throw new ArgumentException("ტელეფონი უნდა იყოს 9 ციფრი და იწყებოდეს 5-ით (მაგ. 599123456).");
        }
    }

    /// <summary>Email: must be a valid address like name@mail.com.</summary>
    public static void ValidateEmail(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)
            || !MailAddress.TryCreate(value, out MailAddress? address)
            || address.Address != value
            || !value.Contains('.'))
        {
            throw new ArgumentException("არასწორი ელფოსტის ფორმატია (მაგ. name@mail.com).");
        }
    }

    /// <summary>Username: 3-20 characters, letters, digits or underscore.</summary>
    public static void ValidateUsername(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length < 3 || value.Length > 20)
        {
            throw new ArgumentException("მომხმარებლის სახელი უნდა იყოს 3-20 სიმბოლო.");
        }

        if (string.Equals(value, Admin.DefaultUsername, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("ეს მომხმარებლის სახელი დაცულია.");
        }

        if (!value.All(c => char.IsLetterOrDigit(c) || c == '_'))
        {
            throw new ArgumentException("სახელში დაიშვება მხოლოდ ასოები, ციფრები და _.");
        }
    }

    /// <summary>Adds a card to this client.</summary>
    public void AddCard(Card card) => Cards.Add(card);

    /// <summary>Removes a card from this client.</summary>
    public bool RemoveCard(Card card) => Cards.Remove(card);

    /// <summary>Multi-line profile text.</summary>
    public string GetInfo() =>
        $"სახელი, გვარი: {FullName}\n" +
        $"პირადი ნომერი: {PersonalNumber}\n" +
        $"ტელეფონი: {Phone}\n" +
        $"ელფოსტა: {Email}\n" +
        $"მომხმარებელი: {Username}\n" +
        $"ბარათების რაოდენობა: {Cards.Count}";

    /// <summary>Blocks or unblocks the client.</summary>
    public void SetBlocked(bool blocked) => IsBlocked = blocked;
}
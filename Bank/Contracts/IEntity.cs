namespace Bank.Contracts;

/// <summary>Any object that can be stored in a repository and has a unique id.</summary>
public interface IEntity
{
    Guid Id { get; }
}

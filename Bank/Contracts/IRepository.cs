namespace Bank.Contracts;

/// <summary>Storage abstraction: keeps items in memory and persists them via a file service.</summary>
public interface IRepository<T> where T : IEntity
{
    IReadOnlyList<T> GetAll();
    T? GetById(Guid id);
    void Add(T item);
    bool Delete(Guid id);
    void SaveChanges();
}

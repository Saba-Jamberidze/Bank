namespace Bank.Contracts;

/// <summary>Storage abstraction: keeps items in memory and persists them via a file service.</summary>
public interface IRepository<T> where T : IEntity
{
    // კითხვა მეხსიერებიდან ხდება, ამიტომ სინქრონულია; ფაილთან მუშაობა კი ასინქრონული
    IReadOnlyList<T> GetAll();
    T? GetById(Guid id);
    Task AddAsync(T item);
    Task<bool> DeleteAsync(Guid id);
    Task SaveChangesAsync();
}
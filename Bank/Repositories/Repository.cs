using Bank.Contracts;

namespace Bank.Repositories;

/// <summary>Generic in-memory repository that persists itself through an <see cref="IFileService{T}"/>.</summary>
public class Repository<T> : IRepository<T> where T : IEntity
{
    private readonly IFileService<T> fileService;
    private readonly List<T> items;

    public Repository(IFileService<T> fileService)
    {
        this.fileService = fileService;
        items = fileService.GetListFromFile(); // ფაილიდან ვტვირთავთ ერთხელ, გაშვებისას
    }

    /// <summary>Returns all items (read-only view).</summary>
    public IReadOnlyList<T> GetAll() => items;

    /// <summary>Finds an item by id, or null.</summary>
    public T? GetById(Guid id) => items.FirstOrDefault(item => item.Id == id);

    /// <summary>Adds an item and saves the file.</summary>
    public void Add(T item)
    {
        items.Add(item);
        SaveChanges();
    }

    /// <summary>Deletes an item by id and saves the file. Returns false if it was not found.</summary>
    public bool Delete(Guid id)
    {
        T? item = GetById(id);
        if (item is null)
        {
            return false;
        }

        items.Remove(item);
        SaveChanges();
        return true;
    }

    /// <summary>Writes the current state to the file.</summary>
    public void SaveChanges() => fileService.SaveChanges(items);
}

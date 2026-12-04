using Bank.Contracts;

namespace Bank.Repositories;

/// <summary>Generic in-memory repository that persists itself through an <see cref="IFileService{T}"/>.</summary>
public class Repository<T> : IRepository<T> where T : IEntity
{
    private readonly IFileService<T> fileService;
    private readonly List<T> items;

    // lock-ში await არ შეიძლება, ამიტომ ასინქრონულ კოდში SemaphoreSlim გვჭირდება:
    // ერთდროულად მხოლოდ ერთი ოპერაცია ცვლის სიას და წერს ფაილს
    private readonly SemaphoreSlim gate = new(1, 1);

    // კონსტრუქტორი ასინქრონული ვერ იქნება, ამიტომ ობიექტს CreateAsync ქმნის
    private Repository(IFileService<T> fileService, List<T> items)
    {
        this.fileService = fileService;
        this.items = items;
    }

    /// <summary>Creates the repository and loads the data from the file (once, at startup).</summary>
    public static async Task<Repository<T>> CreateAsync(IFileService<T> fileService)
    {
        List<T> items = await fileService.GetListFromFileAsync();
        return new Repository<T>(fileService, items);
    }

    /// <summary>Returns all items (read-only view).</summary>
    public IReadOnlyList<T> GetAll() => items;

    /// <summary>Finds an item by id, or null.</summary>
    public T? GetById(Guid id) => items.FirstOrDefault(item => item.Id == id);

    /// <summary>Adds an item and saves the file.</summary>
    public async Task AddAsync(T item)
    {
        await gate.WaitAsync();
        try
        {
            items.Add(item);
            await fileService.SaveChangesAsync(items);
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>Deletes an item by id and saves the file. Returns false if it was not found.</summary>
    public async Task<bool> DeleteAsync(Guid id)
    {
        await gate.WaitAsync();
        try
        {
            T? item = GetById(id);
            if (item is null)
            {
                return false;
            }

            items.Remove(item);
            await fileService.SaveChangesAsync(items);
            return true;
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>Writes the current state to the file.</summary>
    public async Task SaveChangesAsync()
    {
        await gate.WaitAsync();
        try
        {
            await fileService.SaveChangesAsync(items);
        }
        finally
        {
            gate.Release();
        }
    }
}
namespace Bank.Contracts;

/// <summary>Reads and writes a list of objects from/to a file asynchronously.</summary>
public interface IFileService<T>
{
    /// <summary>Loads all items from the file (creates the file if it does not exist).</summary>
    Task<List<T>> GetListFromFileAsync();

    /// <summary>Overwrites the file with the given items.</summary>
    Task SaveChangesAsync(List<T> items);
}
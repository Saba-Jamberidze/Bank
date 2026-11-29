namespace Bank.Contracts;

/// <summary>Reads and writes a list of objects from/to a file.</summary>
public interface IFileService<T>
{
    /// <summary>Loads all items from the file (creates the file if it does not exist).</summary>
    List<T> GetListFromFile();

    /// <summary>Overwrites the file with the given items.</summary>
    void SaveChanges(List<T> items);
}

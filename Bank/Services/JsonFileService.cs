using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bank.Contracts;

namespace Bank.Services;

/// <summary>Stores a list of objects in a JSON text file inside the project's Data folder.</summary>
public class JsonFileService<T> : IFileService<T>
{
    private readonly string filePath;

    // UnsafeRelaxedJsonEscaping - რომ ქართული ასოები ფაილში ნორმალურად ჩაიწეროს
    private readonly JsonSerializerOptions options = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() }
    };

    public JsonFileService(string fileName)
    {
        // bin/Debug/net10.0 -> სამი საფეხურით ზევით = პროექტის საქაღალდე
        string folder = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Data"));
        Directory.CreateDirectory(folder);
        filePath = Path.Combine(folder, fileName);
    }

    /// <summary>Loads all items; a missing or empty file is treated as an empty list.</summary>
    public async Task<List<T>> GetListFromFileAsync()
    {
        if (File.Exists(filePath))
        {
            // StreamReader + ReadToEndAsync: ფაილის კითხვისას თრედი არ იბლოკება
            using StreamReader reader = new StreamReader(filePath);
            string json = await reader.ReadToEndAsync();
            if (!string.IsNullOrWhiteSpace(json))
            {
                return JsonSerializer.Deserialize<List<T>>(json, options) ?? new List<T>();
            }
        }

        // ფაილი არ არსებობს ან ცარიელია - ვქმნით ცარიელ ფაილს
        await SaveChangesAsync(new List<T>());
        return new List<T>();
    }

    /// <summary>Writes all items to the file.</summary>
    public async Task SaveChangesAsync(List<T> items)
    {
        string json = JsonSerializer.Serialize(items, options);
        using StreamWriter writer = new StreamWriter(filePath);
        await writer.WriteAsync(json);
    }
}
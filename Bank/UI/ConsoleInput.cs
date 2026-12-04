using System.Globalization;

namespace Bank.UI;

/// <summary>Thrown when the user presses Enter on an empty line, meaning "go back".</summary>
public class BackException : Exception
{
}

/// <summary>Helper methods for safe console input. Empty input (Enter) always means "back".</summary>
public static class ConsoleInput
{
    /// <summary>Reads a line; throws <see cref="BackException"/> if it is empty.</summary>
    private static string ReadLineOrBack()
    {
        string? input = Console.ReadLine()?.Trim();
        if (string.IsNullOrEmpty(input))
        {
            throw new BackException();
        }

        return input;
    }

    /// <summary>Waits for Enter so the user can read the result.</summary>
    public static void Pause()
    {
        Console.WriteLine("\nEnter - გასაგრძელებლად...");
        Console.ReadLine();
    }

    /// <summary>Reads non-empty text.</summary>
    public static string ReadText(string prompt)
    {
        Console.Write($"{prompt} (Enter - უკან): ");
        return ReadLineOrBack();
    }

    /// <summary>Reads a money amount (accepts both "12.5" and "12,5").</summary>
    public static decimal ReadAmount(string prompt)
    {
        while (true)
        {
            Console.Write($"{prompt} (Enter - უკან): ");
            string input = ReadLineOrBack().Replace(',', '.');

            // InvariantCulture - რომ წერტილი ყოველთვის წერტილად იკითხებოდეს
            if (decimal.TryParse(input, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal amount))
            {
                return amount;
            }

            ConsoleStyle.Error("შეიყვანე რიცხვი (მაგ. 50 ან 12.5).");
        }
    }

    /// <summary>
    /// Reads a value and immediately validates it. On error shows the reason and asks again
    /// only for this field, so previously entered fields are not lost.
    /// </summary>
    public static T ReadValid<T>(Func<T> read, Action<T> validate)
    {
        while (true)
        {
            T value = read();
            try
            {
                validate(value);
                return value;
            }
            catch (ArgumentException ex)
            {
                ConsoleStyle.Error($"არასწორია: {ex.Message}");
            }
        }
    }

    /// <summary>Async version of <see cref="ReadValid{T}(Func{T}, Action{T})"/>: the validation itself may be asynchronous.</summary>
    public static async Task<T> ReadValidAsync<T>(Func<T> read, Func<T, Task> validate)
    {
        while (true)
        {
            T value = read();
            try
            {
                await validate(value);
                return value;
            }
            catch (ArgumentException ex)
            {
                ConsoleStyle.Error($"არასწორია: {ex.Message}");
            }
        }
    }

    /// <summary>Clears the screen, shows a numbered menu and returns the choice (0 or Enter = exit).</summary>
    public static int ShowMenu(string title, string[] options, string exitLabel)
    {
        Console.Clear();
        ConsoleStyle.Header(title);

        // მენიუს პუნქტები მასივიდან გამოგვაქვს ციკლით
        for (int i = 0; i < options.Length; i++)
        {
            Console.WriteLine($"{i + 1}. {options[i]}");
        }

        ConsoleStyle.Separator();
        Console.WriteLine($"0. {exitLabel} (ან Enter)");

        while (true)
        {
            Console.Write("არჩევანი: ");
            string? input = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(input))
            {
                return 0;
            }

            if (int.TryParse(input, out int value) && value >= 0 && value <= options.Length)
            {
                return value;
            }

            Console.WriteLine("არასწორი არჩევანია.");
        }
    }

    /// <summary>
    /// Runs an action, shows invalid-data errors, then waits for Enter.
    /// Going back with Enter skips the pause.
    /// </summary>
    public static void Execute(Action action)
    {
        try
        {
            action();
        }
        catch (BackException)
        {
            return;
        }
        catch (ArgumentException ex)
        {
            ConsoleStyle.Error($"არასწორი მონაცემი: {ex.Message}");
        }

        Pause();
    }

    /// <summary>Async version of <see cref="Execute(Action)"/> for actions that work with files.</summary>
    public static async Task ExecuteAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (BackException)
        {
            return;
        }
        catch (ArgumentException ex)
        {
            ConsoleStyle.Error($"არასწორი მონაცემი: {ex.Message}");
        }

        Pause();
    }

    /// <summary>
    /// Shows a numbered list and returns the chosen index. An empty list or Enter
    /// throws <see cref="BackException"/>.
    /// </summary>
    public static int ChooseIndex<T>(string title, IReadOnlyList<T> items, Func<T, string> label)
    {
        if (items.Count == 0)
        {
            ConsoleStyle.Info("სია ცარიელია.");
            Pause();
            throw new BackException();
        }

        Console.WriteLine($"\n{title}");
        for (int i = 0; i < items.Count; i++)
        {
            Console.WriteLine($"  {i + 1}. {label(items[i])}");
        }

        while (true)
        {
            Console.Write($"არჩევანი (1-{items.Count}, Enter - უკან): ");
            string input = ReadLineOrBack();
            if (int.TryParse(input, out int value) && value >= 1 && value <= items.Count)
            {
                return value - 1;
            }

            Console.WriteLine("არასწორი არჩევანია.");
        }
    }
}
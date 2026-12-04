namespace Bank.UI;

/// <summary>Shared console styling: colors, centered headers and separator lines (no external packages).</summary>
public static class ConsoleStyle
{
    // ხაზების სიგანე ერთ ადგილას, რომ ყველა გამყოფი და გაცენტრილი ტექსტი ერთნაირ სიგანეში იყოს
    private const int Width = 60;

    /// <summary>Prints a centered title between two lines.</summary>
    public static void Header(string title)
    {
        Console.WriteLine(new string('=', Width));
        Line(Center(title), ConsoleColor.Cyan);
        Console.WriteLine(new string('=', Width));
    }

    /// <summary>Prints a thin separator line.</summary>
    public static void Separator() => Console.WriteLine(new string('-', Width));

    /// <summary>Prints a centered success message in green.</summary>
    public static void Success(string message) => Line(Center(message), ConsoleColor.Green);

    /// <summary>Prints a centered error message in red.</summary>
    public static void Error(string message) => Line(Center(message), ConsoleColor.Red);

    /// <summary>Prints a centered informational message in yellow.</summary>
    public static void Info(string message) => Line(Center(message), ConsoleColor.Yellow);

    /// <summary>Centers the text inside the line width; text that is longer than the width stays unchanged.</summary>
    public static string Center(string text)
    {
        // მრავალხაზიან ტექსტს (მაგ. "\nტექსტი") თითოეულ ხაზს ცალკე ვაცენტრებთ
        return string.Join('\n', text.Split('\n').Select(CenterLine));
    }

    /// <summary>Adds spaces in front of one line so that it appears in the middle.</summary>
    private static string CenterLine(string line)
    {
        int padding = (Width - line.Length) / 2;
        return line.Length == 0 || padding <= 0 ? line : new string(' ', padding) + line;
    }

    /// <summary>Prints a line in the given color and restores the default color afterwards.</summary>
    public static void Line(string text, ConsoleColor color)
    {
        Console.ForegroundColor = color;
        Console.WriteLine(text);
        Console.ResetColor();
    }
}
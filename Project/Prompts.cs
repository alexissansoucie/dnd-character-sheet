using Spectre.Console;

// One place for how every menu in the app looks and behaves.
// SelectionPrompt reads arrow keys from the terminal, so these need an interactive console.
public static class Prompts
{
    public const string Cancel = "Cancel";

    public static T Choose<T>(string title, IEnumerable<T> choices, Func<T, string> label) where T : notnull
    {
        var prompt = new SelectionPrompt<T>()
            .Title(title)
            .PageSize(12)
            .MoreChoicesText("[grey](Move up and down to see more)[/]")
            // Spectre strips a choice's own markup from the highlighted row, so purple applies only
            // to the rows that aren't highlighted, and the highlight style takes over on the current one.
            .HighlightStyle(new Style(Color.Magenta1, decoration: Decoration.Bold))
            .UseConverter(choice => $"[#8700D7]{Markup.Escape(label(choice))}[/]")
            .AddChoices(choices);

        return AnsiConsole.Prompt(prompt);
    }

    // Lets the person pick one item from a list, or Cancel. Returns null on Cancel.
    public static T? ChooseOrCancel<T>(string title, IEnumerable<T> items, Func<T, string> label) where T : class
    {
        var choices = items.Select(item => new Option<T>(item)).Append(new Option<T>(null));
        Option<T> picked = Choose(title, choices, option => option.Value == null ? Cancel : label(option.Value));
        return picked.Value;
    }

    public static bool YesNo(string question, bool defaultValue = false)
    {
        return AnsiConsole.Confirm(question, defaultValue);
    }

    // SelectionPrompt<T> needs a non-null T, so a Cancel entry is wrapped instead of being a bare null.
    private sealed record Option<T>(T? Value) where T : class;
}

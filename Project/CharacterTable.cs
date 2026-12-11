using Spectre.Console;

public static class CharacterTable
{
    public static void Display(Registry registry, CampaignBook campaigns)
    {
        DisplayTable(registry, registry.All());

        if (registry.Count == 0)
        {
            AnsiConsole.MarkupLine("[yellow]There are no characters to select.[/]");
            return;
        }

        if (Prompts.YesNo("[DeepSkyBlue4]Would you like to select a character?[/]"))
        {
            CharacterFunctions.SelectCharacter(registry, campaigns, registry.All());
        }
    }

    public static void DisplayOnly(Registry registry)
    {
        DisplayTable(registry, registry.All());
    }

    public static void DisplaySorted(Registry registry)
    {
        DisplayTable(registry, registry.Sorted());
    }

    private static void DisplayTable(Registry registry, List<Character> characters)
    {
        AnsiConsole.MarkupLine($"[bold teal]\n{Markup.Escape(Registry.Topic)}[/]");
        AnsiConsole.MarkupLine($"[blue]{registry.Count} character(s) on file.[/]");
        WriteTable("D&D Characters", characters);
    }

    // The same table for any group of characters, e.g. one campaign's party.
    public static void DisplayGroup(string title, List<Character> characters)
    {
        Console.WriteLine();
        WriteTable(title, characters);
    }

    private static void WriteTable(string title, List<Character> characters)
    {
        var table = new Table
        {
            Border = TableBorder.Rounded,
            BorderStyle = new Style(Color.Violet)
        };

        table.Title($"[bold purple]{Markup.Escape(title)}[/]");
        table.AddColumn("[bold CornflowerBlue]Index[/]");
        table.AddColumn("[bold DarkMagenta]Name[/]");
        table.AddColumn("[bold aqua]Species[/]");
        table.AddColumn("[bold DarkViolet]Class[/]");
        table.AddColumn("[bold DeepSkyBlue4]Background[/]");
        table.AddColumn("[bold blue]Age[/]");
        table.AddColumn("[bold teal]Level[/]");
        table.AddColumn("[bold DarkMagenta]HP[/]");
        table.AddColumn("[bold aqua]Hit Dice[/]");
        table.AddColumn("[bold CornflowerBlue]Death Saves[/]");
        table.AddColumn("[bold DarkMagenta]Added[/]");
        table.AddColumn("[bold aqua]Campaigns[/]");

        int rowIndex = 0;
        foreach (Character character in characters)
        {
            string rowColor = rowIndex % 2 == 0 ? "blue" : "purple";

            table.AddRow(
                $"[{rowColor}]{rowIndex}[/]",
                $"[{rowColor}]{Markup.Escape(character.Name)}[/]",
                $"[{rowColor}]{Markup.Escape(character.Species)}[/]",
                $"[{rowColor}]{Markup.Escape(character.Class)}[/]",
                $"[{rowColor}]{Markup.Escape(character.Background)}[/]",
                $"[{rowColor}]{character.Age}[/]",
                $"[{rowColor}]Level {character.Level}[/]",
                $"[{rowColor}]{character.HitPointsText}[/]",
                $"[{rowColor}]{character.HitDiceText} {Markup.Escape(character.HitDie == "hit die" ? "" : character.HitDie)}[/]",
                $"[{rowColor}]{character.DeathSaveRolls}[/]",
                $"[{rowColor}]{character.AddedOn()}[/]",
                $"[{rowColor}]{Markup.Escape(CampaignNames(character))}[/]");

            rowIndex++;
        }

        AnsiConsole.Write(table);
    }

    private static string CampaignNames(Character character)
    {
        return character.Campaigns.Count == 0
            ? "-"
            : string.Join(", ", character.Campaigns.Select(c => c.Name).OrderBy(name => name));
    }
}

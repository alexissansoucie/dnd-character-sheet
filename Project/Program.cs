using Spectre.Console;
using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;

class Program
{
    static void Main(string[] args)
    {
        var registry = new Registry();
        ProjectContext db = new ProjectContext();

        if (!db.Database.CanConnect())
        {
            Console.WriteLine("The program can't reach its database, so it stopped here.");
            Console.WriteLine("Check your network and your connection string, then run it again.");
            return;
        }

        registry.Load(db);

        Console.WriteLine(Registry.Topic);
        Console.WriteLine($"{registry.Count} on file.");
        Console.WriteLine();

        bool noExit = true;

        var fontPath = Path.Combine(AppContext.BaseDirectory, "Small.flf");
        var font = FigletFont.Load(fontPath);
        var dungeonsAndDragons = new FigletText(font, "Dungeons And Dragons")
        {
            Justification = Justify.Center,
            Color = Color.DeepSkyBlue1

        };
        var characterSheet = new FigletText(font, "Character Sheet Manager")
        {
            Justification = Justify.Center,
            Color = Color.BlueViolet

        };

        var mediumFont = FigletFont.Load(Path.Combine(AppContext.BaseDirectory, "bubble.flf"));

        var onFile = new FigletText(mediumFont, $"{registry.Count} on File")
        {
            Justification = Justify.Center,
            Color = Color.DeepSkyBlue4
        };

        AnsiConsole.Write(dungeonsAndDragons);
        AnsiConsole.Write(characterSheet);
        AnsiConsole.Write(onFile);
        AnsiConsole.WriteLine();

        string[] dragonLines = Dragon.Art.Split(Environment.NewLine);
        int dragonWidth = dragonLines.Max(line => line.Length);
        int consoleWidth;
        try
        {
            consoleWidth = Console.WindowWidth;
        }
        catch (IOException)
        {
            consoleWidth = dragonWidth;
        }

        int leftPadding = Math.Max(0, (consoleWidth - dragonWidth) / 2);
        for (int lineIndex = 0; lineIndex < dragonLines.Length; lineIndex++)
        {
            string color = lineIndex % 2 == 0 ? "purple" : "blue";
            string centeredLine = new string(' ', leftPadding) + dragonLines[lineIndex];
            AnsiConsole.MarkupLine($"[{color}]{Markup.Escape(centeredLine)}[/]");
        }

        while (noExit)
        {
            Menu();
        }

        void Menu()
        {

            AnsiConsole.MarkupLine("[bold aqua]\nD&D Character Menu[/]");
            foreach (string item in MenuItems.Items)
            {
                AnsiConsole.MarkupLine($"\t[fuchsia]{Markup.Escape(item)}[/]");
            }
            Console.WriteLine();

            AnsiConsole.Markup("[bold blue]What do you want to do? [/] ");
            string choiceInput = Console.ReadLine()?.Trim() ?? string.Empty;

            if (!int.TryParse(choiceInput, out int choice) || choice < 0 || choice >= MenuItems.Items.Count)
            {
                AnsiConsole.MarkupLine($"[fuchsia]Please enter a menu number from 0 to {MenuItems.Items.Count - 1}.[/]");
                return;
            }

            switch (choice)
            {
                case 1:
                    Character character = Character.AddCharacter();
                    if (registry.Find(character.Name) != null)
                    {
                        AnsiConsole.MarkupLine($"[yellow]A character named {Markup.Escape(character.Name)} is already on file.[/]");
                        break;
                    }

                    registry.Add(character);
                    break;
                case 2:
                    CharacterTable.Display(registry);
                    break;
                case 3:
                    CharacterFunctions.FindCharacter(registry);
                    break;

                case 4:
                    RegistryDesk.Remove(registry);
                    break;
                case 5:
                    CharacterFunctions.RemoveCharacter(registry);
                    break;
                case 6:
                    CharacterFunctions.LevelUpCharacters(registry);
                    break;
                case 7:
                    RollDice();
                    break;
                case 8:
                    CharacterTable.DisplaySorted(registry);
                    break;
                case 9:
                    RegistryDesk.Import(registry);
                    break;
                case 10:
                    ShowPartyStats(registry);
                    break;
                case 11:
                    List<string> withGear = registry.WithDetails(db);
                    if (withGear.Count == 0)
                    {
                        AnsiConsole.MarkupLine("[yellow]No character has any inventory.[/]");
                        break;
                    }

                    AnsiConsole.MarkupLine("[bold purple]Characters with gear:[/]");
                    foreach (string name in withGear)
                    {
                        AnsiConsole.MarkupLine($"  {Markup.Escape(name)}");
                    }
                    break;

                case 0:
                    noExit = false;
                    break;
            }
        }
        RegistryDesk.Import(registry);
        try
        {
            registry.Save(db);
        }
        catch (DbUpdateException)
        {
            Console.WriteLine("A record this run was holding has gone from its table, so nothing was saved.");
            Console.WriteLine("Run the program again to pick up from what's there.");
            return;
        }
        Console.WriteLine($"{registry.Count} on file, saved to {db.Database.GetDbConnection().Database}.");

    }

    static void ShowPartyStats(Registry registry)
    {
        List<Character> characters = registry.All();

        if (characters.Count == 0)
        {
            AnsiConsole.MarkupLine("[yellow]There are no characters on file.[/]");
            return;
        }

        var stats = new
        {
            Total = characters.Count,
            ByClass = characters
                .GroupBy(character => character.Class, StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(group => group.Count())
                .ThenBy(group => group.Key)
                .Select(group => (Name: group.Key, Count: group.Count()))
                .ToList(),
            BySpecies = characters
                .GroupBy(character => character.Species, StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(group => group.Count())
                .ThenBy(group => group.Key)
                .Select(group => (Name: group.Key, Count: group.Count()))
                .ToList(),
            AverageLevel = characters.Average(character => character.Level),
            TotalWeight = characters
                .SelectMany(character => character.CharactersInventory)
                .Sum(item => item.TotalWeight)
        };

        AnsiConsole.MarkupLine("[bold purple]\nParty Stats[/]");
        AnsiConsole.MarkupLine($"[blue]Characters on file:[/] {stats.Total}");
        AnsiConsole.MarkupLine($"[blue]Average level:[/] {stats.AverageLevel:0.0}");
        AnsiConsole.MarkupLine($"[blue]Total inventory weight:[/] {stats.TotalWeight:0.##}");

        AnsiConsole.MarkupLine("[bold DarkViolet]By class[/]");
        foreach (var (name, count) in stats.ByClass)
        {
            AnsiConsole.MarkupLine($"  {Markup.Escape(name)}: {count}");
        }

        AnsiConsole.MarkupLine("[bold aqua]By species[/]");
        foreach (var (name, count) in stats.BySpecies)
        {
            AnsiConsole.MarkupLine($"  {Markup.Escape(name)}: {count}");
        }
    }

    static readonly int[] DieSides = { 4, 6, 8, 10, 12, 20 };

    static void RollDice()
    {
        int sides;
        while (true)
        {
            AnsiConsole.Markup("[aqua]Which die? (d4, d6, d8, d10, d12, d20, or press enter to cancel):[/] ");
            string input = Console.ReadLine()?.Trim().ToLowerInvariant() ?? string.Empty;

            if (string.IsNullOrEmpty(input))
            {
                return;
            }

            if (input.StartsWith("d"))
            {
                input = input.Substring(1);
            }

            if (int.TryParse(input, out sides) && DieSides.Contains(sides))
            {
                break;
            }

            AnsiConsole.MarkupLine("[red]Choose d4, d6, d8, d10, d12, or d20.[/]");
        }

        int roll = Random.Shared.Next(1, sides + 1);
        AnsiConsole.MarkupLine($"[DeepSkyBlue4]d{sides} rolled: [bold]{roll}[/][/]");

        while (true)
        {
            AnsiConsole.Markup("[aqua]Roll with advantage (a), disadvantage (d), or press enter to finish:[/] ");
            string mode = Console.ReadLine()?.Trim().ToLowerInvariant() ?? string.Empty;

            if (string.IsNullOrEmpty(mode))
            {
                return;
            }

            bool advantage = mode == "a" || mode == "advantage";
            bool disadvantage = mode == "d" || mode == "disadvantage";

            if (!advantage && !disadvantage)
            {
                AnsiConsole.MarkupLine("[red]Enter a, d, or press enter.[/]");
                continue;
            }

            int first = Random.Shared.Next(1, sides + 1);
            int second = Random.Shared.Next(1, sides + 1);
            int counted = advantage ? Math.Max(first, second) : Math.Min(first, second);
            string label = advantage ? "advantage, higher" : "disadvantage, lower";

            AnsiConsole.MarkupLine($"[DeepSkyBlue4]d{sides} rolled {first} and {second} — [bold]{counted}[/] counts ({label}).[/]");
            return;
        }
    }
}
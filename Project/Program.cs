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

        // After registry.Load, on the same context, so campaigns link to the registry's own characters.
        var campaigns = new CampaignBook();
        campaigns.Load(db);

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
            Console.WriteLine();
            MainMenuOption choice = Prompts.Choose(
                "[bold aqua]D&D Character Menu[/] [blue]— what do you want to do?[/]",
                Enum.GetValues<MainMenuOption>(),
                option => MenuItems.Labels[option]);

            switch (choice)
            {
                case MainMenuOption.AddCharacter:
                    Character character = Character.AddCharacter();
                    if (registry.Find(character.Name) != null)
                    {
                        AnsiConsole.MarkupLine($"[yellow]A character named {Markup.Escape(character.Name)} is already on file.[/]");
                        break;
                    }

                    registry.Add(character);
                    break;
                case MainMenuOption.ViewCharacters:
                    CharacterTable.Display(registry, campaigns);
                    break;
                case MainMenuOption.Campaigns:
                    CampaignFunctions.Menu(campaigns, registry);
                    break;
                case MainMenuOption.RemoveCharacterBySelection:
                    CharacterFunctions.RemoveCharacter(registry);
                    break;
                case MainMenuOption.RollDice:
                    RollDice();
                    break;
                case MainMenuOption.ViewCharactersSorted:
                    CharacterTable.DisplaySorted(registry);
                    break;
                case MainMenuOption.ImportCharacters:
                    RegistryDesk.Import(registry);
                    break;
                case MainMenuOption.WhoHasGear:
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

                case MainMenuOption.Exit:
                    noExit = false;
                    break;
            }
        }
        try
        {
            // Campaigns first: it unlinks characters removed this run, so registry.Save's
            // SaveChanges never re-inserts one by following a campaign's party.
            campaigns.Save(db, registry);
            registry.Save(db);
        }
        catch (DbUpdateException)
        {
            Console.WriteLine("A record this run was holding has gone from its table, so nothing was saved.");
            Console.WriteLine("Run the program again to pick up from what's there.");
            return;
        }
        Console.WriteLine($"{registry.Count} on file and {campaigns.Count} campaign(s), saved to {db.Database.GetDbConnection().Database}.");

    }

    static readonly int[] DieSides = { 4, 6, 8, 10, 12, 20 };

    static void RollDice()
    {
        const int cancel = 0;
        int sides = Prompts.Choose(
            "[aqua]Which die?[/]",
            DieSides.Append(cancel),
            side => side == cancel ? Prompts.Cancel : $"d{side}");

        if (sides == cancel)
        {
            return;
        }

        int roll = Random.Shared.Next(1, sides + 1);
        AnsiConsole.MarkupLine($"[DeepSkyBlue4]d{sides} rolled: [bold]{roll}[/][/]");

        const string advantageChoice = "Roll with advantage";
        const string disadvantageChoice = "Roll with disadvantage";
        string mode = Prompts.Choose(
            "[aqua]Roll again?[/]",
            new[] { advantageChoice, disadvantageChoice, "Done" },
            choice => choice);

        bool advantage = mode == advantageChoice;
        if (!advantage && mode != disadvantageChoice)
        {
            return;
        }

        int first = Random.Shared.Next(1, sides + 1);
        int second = Random.Shared.Next(1, sides + 1);
        int counted = advantage ? Math.Max(first, second) : Math.Min(first, second);
        string label = advantage ? "advantage, higher" : "disadvantage, lower";

        AnsiConsole.MarkupLine($"[DeepSkyBlue4]d{sides} rolled {first} and {second} — [bold]{counted}[/] counts ({label}).[/]");
    }
}
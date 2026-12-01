using System.ComponentModel;
using Spectre.Console;
using System;
using System.Diagnostics;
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

        Character phoenix = new Character("Phoenix Longbottom", "Phoenix", "Longbottom", "Fairy", "Rouge", "background", 45);
        registry.Add(phoenix);
        Character virgil = new Character("Virgil Pureman", "Virgil", "Pureman", "Human", "Bard", "background", 36);
        registry.Add(virgil);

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
        Console.WriteLine($"{registry.Count} on file, saved to {db}.");

    }
}
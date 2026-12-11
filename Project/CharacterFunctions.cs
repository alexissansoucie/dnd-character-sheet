using Spectre.Console;

public static class CharacterFunctions
{
    private enum CharacterAction { View, LevelUp, ShortRest, LongRest, EditInventory, Campaigns, Remove, RollDeathSave, Edit, Back }

    private enum CharacterField { Species, Class, Background, Age, MaxHitPoints, CurrentHitPoints, Done }

    private enum ShortRestStep { SpendHitDie, Done }

    private enum SearchMethod { FullName, PartialName, Cancel }

    private enum DeathSaveOutcome { Success, Failure, Cancel }

    // Pick from the given characters (everyone on file, or one campaign's party) and open the character menu.
    public static void SelectCharacter(Registry registry, CampaignBook campaigns, List<Character> choices)
    {
        if (choices.Count == 0)
        {
            AnsiConsole.MarkupLine("[yellow]There are no characters to select.[/]");
            return;
        }

        Character? character = PickCharacter(choices, "[DarkViolet]Which character?[/]");
        if (character != null)
        {
            CharacterMenu(registry, campaigns, character);
        }
    }

    private static Character? PickCharacter(List<Character> choices, string title)
    {
        return Prompts.ChooseOrCancel(
            title,
            choices,
            character => $"{character.Name} — {character.Species} {character.Class}, level {character.Level}");
    }

    private static void CharacterMenu(Registry registry, CampaignBook campaigns, Character character)
    {
        while (true)
        {
            Console.WriteLine();
            CharacterAction action = Prompts.Choose(
                $"[bold aqua]{Markup.Escape(character.Name)}[/] [blue]— what do you want to do?[/]",
                Enum.GetValues<CharacterAction>(),
                choice => choice switch
                {
                    CharacterAction.View => "View character",
                    CharacterAction.LevelUp => "Level up",
                    CharacterAction.ShortRest => "Short rest",
                    CharacterAction.LongRest => "Long rest",
                    CharacterAction.EditInventory => "Edit inventory",
                    CharacterAction.Campaigns => "Campaigns",
                    CharacterAction.Remove => "Remove character",
                    CharacterAction.RollDeathSave => "Record death save",
                    CharacterAction.Edit => "Edit character",
                    _ => "Back"
                });

            switch (action)
            {
                case CharacterAction.View:
                    AnsiConsole.MarkupLine($"[aqua]{Markup.Escape(character.Line())}[/]");
                    break;
                case CharacterAction.LevelUp:
                    character.LevelUp();
                    AnsiConsole.MarkupLine($"[DeepSkyBlue4]{Markup.Escape(character.Name)} leveled up to level {character.Level}.[/]");
                    break;
                case CharacterAction.ShortRest:
                    ShortRest(character);
                    break;
                case CharacterAction.LongRest:
                    if (Prompts.YesNo($"[aqua]Take a long rest for {Markup.Escape(character.Name)}?[/]"))
                    {
                        LongRest(character);
                    }
                    break;
                case CharacterAction.EditInventory:
                    InventoryFunctions.Edit(character);
                    break;
                case CharacterAction.Campaigns:
                    CampaignFunctions.ManageCharacterCampaigns(character, campaigns);
                    break;
                case CharacterAction.Remove:
                    if (ConfirmRemoval(character))
                    {
                        registry.Remove(character.Name);
                        AnsiConsole.MarkupLine($"[red]{Markup.Escape(character.Name)} has been removed.[/]");
                        return;
                    }

                    break;
                case CharacterAction.RollDeathSave:
                    if (RecordDeathSave(registry, character))
                    {
                        return;
                    }

                    break;
                case CharacterAction.Edit:
                    EditCharacter(character);
                    break;
                case CharacterAction.Back:
                    return;
            }
        }
    }

    private static void EditCharacter(Character character)
    {
        while (true)
        {
            Console.WriteLine();
            CharacterField field = Prompts.Choose(
                $"[bold aqua]Edit {Markup.Escape(character.Name)}[/] [blue]— which field do you want to change?[/]",
                Enum.GetValues<CharacterField>(),
                choice => choice switch
                {
                    CharacterField.Species => $"Species ({character.Species})",
                    CharacterField.Class => $"Class ({character.Class})",
                    CharacterField.Background => $"Background ({character.Background})",
                    CharacterField.Age => $"Age ({character.Age})",
                    CharacterField.MaxHitPoints => $"Max HP ({(character.HasHitPoints ? character.MaxHitPoints : "not set")})",
                    CharacterField.CurrentHitPoints => $"Current HP ({character.HitPointsText})",
                    _ => "Done"
                });

            switch (field)
            {
                case CharacterField.Species:
                    string? species = ReadNewText("species", character.Species);
                    if (species != null)
                    {
                        character.Species = species;
                    }
                    break;
                case CharacterField.Class:
                    string? characterClass = ReadNewText("class", character.Class);
                    if (characterClass != null)
                    {
                        character.Class = characterClass;
                    }
                    break;
                case CharacterField.Background:
                    string? background = ReadNewText("background", character.Background);
                    if (background != null)
                    {
                        character.Background = background;
                    }
                    break;
                case CharacterField.Age:
                    EditAge(character);
                    break;
                case CharacterField.MaxHitPoints:
                    int? max = ReadOptionalNumber("New max HP", 1, 999);
                    if (max != null)
                    {
                        character.SetMaxHitPoints(max.Value);
                        AnsiConsole.MarkupLine($"[green]HP is now {character.HitPointsText}.[/]");
                    }
                    break;
                case CharacterField.CurrentHitPoints:
                    if (!character.HasHitPoints)
                    {
                        AnsiConsole.MarkupLine("[yellow]Set max HP first.[/]");
                        break;
                    }

                    int? current = ReadOptionalNumber("New current HP", 0, character.MaxHitPoints);
                    if (current != null)
                    {
                        character.SetCurrentHitPoints(current.Value);
                        AnsiConsole.MarkupLine($"[green]HP is now {character.HitPointsText}.[/]");
                    }
                    break;
                case CharacterField.Done:
                    return;
            }
        }
    }

    // Short rest: the player rolls each hit die at the table and enters the healing (die + Con modifier).
    public static void ShortRest(Character character)
    {
        string name = Markup.Escape(character.Name);

        if (!character.HasHitPoints)
        {
            AnsiConsole.MarkupLine($"[yellow]{name} has no max HP set yet. Set it under Edit character first.[/]");
            return;
        }

        while (true)
        {
            Console.WriteLine();
            AnsiConsole.MarkupLine($"[bold aqua]Short rest — {name}[/] [blue]HP {character.HitPointsText}, hit dice {character.HitDiceText} ({character.HitDie})[/]");

            if (character.HitDiceRemaining == 0)
            {
                AnsiConsole.MarkupLine($"[yellow]{name} has no hit dice left to spend.[/]");
                return;
            }

            if (character.CurrentHitPoints == character.MaxHitPoints)
            {
                AnsiConsole.MarkupLine($"[green]{name} is at full HP.[/]");
                return;
            }

            ShortRestStep step = Prompts.Choose(
                "[aqua]Spend a hit die?[/]",
                Enum.GetValues<ShortRestStep>(),
                choice => choice == ShortRestStep.SpendHitDie
                    ? $"Spend a hit die (roll {character.HitDie} + Con modifier)"
                    : "Done resting");

            if (step == ShortRestStep.Done)
            {
                return;
            }

            int? healing = ReadOptionalNumber("How much did they heal? (die + Con modifier)", 0, 999);
            if (healing == null)
            {
                continue;
            }

            int? regained = character.SpendHitDie(healing.Value);
            AnsiConsole.MarkupLine($"[green]{name} regained {regained} HP. Now HP {character.HitPointsText}, hit dice {character.HitDiceText}.[/]");
        }
    }

    public static void LongRest(Character character)
    {
        character.LongRest();
        AnsiConsole.MarkupLine(character.HasHitPoints
            ? $"[green]{Markup.Escape(character.Name)} is rested: HP {character.HitPointsText}, hit dice {character.HitDiceText}, death saves {character.DeathSaveRolls}.[/]"
            : $"[green]{Markup.Escape(character.Name)} is rested: hit dice {character.HitDiceText}, death saves {character.DeathSaveRolls}.[/] [yellow](No max HP set yet.)[/]");
    }

    // Returns a whole number in [min, max], or null when the person presses Enter to cancel.
    private static int? ReadOptionalNumber(string prompt, int min, int max)
    {
        while (true)
        {
            AnsiConsole.Markup($"[aqua]{Markup.Escape(prompt)} (enter to cancel):[/] ");
            string input = Console.ReadLine()?.Trim() ?? string.Empty;

            if (string.IsNullOrEmpty(input))
            {
                return null;
            }

            if (int.TryParse(input, out int value) && value >= min && value <= max)
            {
                return value;
            }

            AnsiConsole.MarkupLine($"[red]Enter a whole number from {min} to {max}.[/]");
        }
    }

    // Returns the trimmed new value, or null when the user pressed Enter (or typed only spaces) to keep the current one.
    private static string? ReadNewText(string field, string current)
    {
        AnsiConsole.MarkupLine($"[aqua]Current {field}: {Markup.Escape(current)}[/]");
        AnsiConsole.Markup($"[aqua]New {field} (press enter to keep):[/] ");
        string input = Console.ReadLine()?.Trim() ?? string.Empty;

        if (string.IsNullOrEmpty(input))
        {
            AnsiConsole.MarkupLine($"[yellow]The {field} was not changed.[/]");
            return null;
        }

        AnsiConsole.MarkupLine($"[green]The {field} is now {Markup.Escape(input)}.[/]");
        return input;
    }

    private static void EditAge(Character character)
    {
        AnsiConsole.MarkupLine($"[aqua]Current age: {character.Age}[/]");

        while (true)
        {
            AnsiConsole.Markup("[aqua]New age (press enter to keep):[/] ");
            string input = Console.ReadLine()?.Trim() ?? string.Empty;

            if (string.IsNullOrEmpty(input))
            {
                AnsiConsole.MarkupLine("[yellow]The age was not changed.[/]");
                return;
            }

            if (int.TryParse(input, out int age) && character.ChangeAge(age))
            {
                AnsiConsole.MarkupLine($"[green]The age is now {character.Age}.[/]");
                return;
            }

            AnsiConsole.MarkupLine("[red]Please enter a valid age.[/]");
        }
    }

    // The player rolls a real d20 at the table and says whether it saved; this records the outcome.
    // Returns true when the character died and was removed from the registry.
    private static bool RecordDeathSave(Registry registry, Character character)
    {
        DeathSaveOutcome outcome = Prompts.Choose(
            $"[aqua]How did {Markup.Escape(character.Name)}'s death save go?[/]",
            Enum.GetValues<DeathSaveOutcome>(),
            choice => choice switch
            {
                DeathSaveOutcome.Success => "Success",
                DeathSaveOutcome.Failure => "Failure",
                _ => Prompts.Cancel
            });

        if (outcome == DeathSaveOutcome.Cancel)
        {
            AnsiConsole.MarkupLine("[yellow]No death save recorded.[/]");
            return false;
        }

        if (outcome == DeathSaveOutcome.Success)
        {
            AnsiConsole.MarkupLine($"[green]Success! {Markup.Escape(character.Name)} holds on. {character.DeathSaveRolls} death save(s) remaining.[/]");
            return false;
        }

        character.DeathSaveRolls--;

        if (character.DeathSaveRolls == 0)
        {
            registry.Remove(character.Name);
            AnsiConsole.MarkupLine($"[red]Failure. {Markup.Escape(character.Name)} has died.[/]");
            return true;
        }

        AnsiConsole.MarkupLine($"[yellow]Failure. {Markup.Escape(character.Name)} has {character.DeathSaveRolls} death save(s) remaining.[/]");
        return false;
    }

    private static bool ConfirmRemoval(Character character)
    {
        return Prompts.YesNo($"[red]Are you sure you want to remove {Markup.Escape(character.Name)}?[/]");
    }

    public static void FindCharacter(Registry registry)
    {
        SearchMethod searchMethod = Prompts.Choose(
            "[purple]Search by[/]",
            Enum.GetValues<SearchMethod>(),
            choice => choice switch
            {
                SearchMethod.FullName => "Full name",
                SearchMethod.PartialName => "Partial name",
                _ => Prompts.Cancel
            });

        if (searchMethod == SearchMethod.Cancel)
        {
            return;
        }

        string name;
        while (true)
        {
            AnsiConsole.Markup("[aqua]What is the Character's name? (enter to cancel)[/] ");
            string? typed = Console.ReadLine()?.Trim();

            if (string.IsNullOrWhiteSpace(typed))
            {
                return;
            }

            if (typed.Any(char.IsLetter))
            {
                name = typed;
                break;
            }

            AnsiConsole.MarkupLine("[red]Enter a name that contains at least one letter.[/]");
        }

        if (searchMethod == SearchMethod.FullName)
        {
            Character? character = registry.Find(name);
            if (character != null)
            {
                Console.WriteLine(character.Line());
            }
            else
            {
                PromptToAddCharacter(registry, name);
            }
        }
        else
        {
            List<Character> matches = registry.Matching(name);
            if (matches.Count == 0)
            {
                PromptToAddCharacter(registry, name);
            }
            else
            {
                foreach (Character character in matches)
                {
                    Console.WriteLine(character.Line());
                }
            }
        }
    }

    private static void PromptToAddCharacter(Registry registry, string searchedName)
    {
        AnsiConsole.MarkupLine($"[yellow]No character found matching {Markup.Escape(searchedName)}.[/] ");
        if (!Prompts.YesNo("[aqua]Would you like to add this character?[/]"))
        {
            return;
        }

        Character character = Character.AddCharacter();
        if (registry.Find(character.Name) != null)
        {
            AnsiConsole.MarkupLine($"[yellow]A character named {Markup.Escape(character.Name)} is already on file.[/]");
            return;
        }

        registry.Add(character);
        AnsiConsole.MarkupLine($"[green]{Markup.Escape(character.Name)} was added.[/]");
    }

    public static void RemoveCharacter(Registry registry)
    {
        if (registry.Count == 0)
        {
            AnsiConsole.MarkupLine("[yellow]There are no characters to remove.[/]");
            return;
        }

        CharacterTable.DisplayOnly(registry);

        Character? character = PickCharacter(registry.All(), "[aqua]Which character do you want to remove?[/]");
        if (character == null)
        {
            AnsiConsole.MarkupLine("[red]Nothing Removed.[/]");
            return;
        }

        if (ConfirmRemoval(character))
        {
            registry.Remove(character.Name);
            AnsiConsole.MarkupLine($"[red]{Markup.Escape(character.Name)} has been removed[/]");
            return;
        }

        AnsiConsole.MarkupLine("[yellow]Character was not removed.[/]");
    }

    public static void LevelUpCharacters(Registry registry)
    {
        if (registry.Count == 0)
        {
            AnsiConsole.MarkupLine("[yellow]There are no characters to level up.[/]");
            return;
        }

        if (!Prompts.YesNo("[aqua]Level up ALL characters?[/]"))
        {
            AnsiConsole.MarkupLine("[yellow]No characters were leveled up.[/]");
            return;
        }

        foreach (Character character in registry.All())
        {
            character.LevelUp();
        }

        AnsiConsole.MarkupLine("[DeepSkyBlue4]\nALL CHARACTERS LEVELED UP!!![/]");
    }
}

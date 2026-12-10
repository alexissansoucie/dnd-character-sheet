using Spectre.Console;

public static class InventoryFunctions
{
    private enum InventoryAction { View, Add, Remove, Back }

    public static void Edit(Character character)
    {
        while (true)
        {
            Console.WriteLine();
            InventoryAction action = Prompts.Choose(
                $"[bold aqua]{Markup.Escape(character.Name)} Inventory[/] [blue]— what do you want to do?[/]",
                Enum.GetValues<InventoryAction>(),
                choice => choice switch
                {
                    InventoryAction.View => "View inventory",
                    InventoryAction.Add => "Add item",
                    InventoryAction.Remove => "Remove item",
                    _ => "Back"
                });

            switch (action)
            {
                case InventoryAction.View:
                    Display(character);
                    break;
                case InventoryAction.Add:
                    CharacterInventory item = ReadInventoryItem();
                    Add(character, item);
                    AnsiConsole.MarkupLine($"[green]{Markup.Escape(item.Name)} added to the inventory.[/]");
                    break;
                case InventoryAction.Remove:
                    RemoveFromMenu(character);
                    break;
                case InventoryAction.Back:
                    return;
            }
        }
    }

    public static void Display(Character character)
    {
        var table = new Table
        {
            Border = TableBorder.Rounded,
            BorderStyle = new Style(Color.Violet)
        };

        table.Title($"[bold purple]{Markup.Escape(character.Name)} Inventory[/]");
        table.AddColumn("[bold CornflowerBlue]Index[/]");
        table.AddColumn("[bold DarkMagenta]Name[/]");
        table.AddColumn("[bold aqua]Type[/]");
        table.AddColumn("[bold blue]Quantity[/]");
        table.AddColumn("[bold teal]Unit Weight[/]");
        table.AddColumn("[bold teal]Total Weight[/]");
        table.AddColumn("[bold purple]Damage[/]");
        table.AddColumn("[bold blue]Description[/]");

        for (int index = 0; index < character.CharactersInventory.Count; index++)
        {
            CharacterInventory item = character.CharactersInventory[index];
            table.AddRow(
                index.ToString(),
                Markup.Escape(item.Name),
                Markup.Escape(item.Type),
                item.Quantity.ToString(),
                item.Weight.ToString(),
                item.TotalWeight.ToString(),
                Markup.Escape(item.Damage),
                Markup.Escape(item.Description));
        }

        AnsiConsole.Write(table);
    }

    public static void Add(Character character, CharacterInventory item)
    {
        character.CharactersInventory.Add(item);
    }

    public static bool Remove(Character character, int index)
    {
        if (index < 0 || index >= character.CharactersInventory.Count)
        {
            return false;
        }

        character.CharactersInventory.RemoveAt(index);
        return true;
    }

    private static CharacterInventory ReadInventoryItem()
    {
        string name = ReadRequiredText("[aqua]What is the item's name?[/] ");
        string type = ReadRequiredText("[aqua]What is the item's type?[/] ");
        double weight = ReadWeight();

        AnsiConsole.Markup("[aqua]What is the item's description? (optional)[/] ");
        string description = Console.ReadLine()?.Trim() ?? string.Empty;

        string damage = ReadRequiredText("[aqua]What damage does it do? (enter None if not applicable)[/] ");
        int quantity = ReadQuantity();

        return new CharacterInventory(name, type, weight, description, damage, quantity);
    }

    private static string ReadRequiredText(string prompt)
    {
        while (true)
        {
            AnsiConsole.Markup(prompt);
            string value = Console.ReadLine()?.Trim() ?? string.Empty;

            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }

            AnsiConsole.MarkupLine("[red]A response is required.[/]");
        }
    }

    private static double ReadWeight()
    {
        while (true)
        {
            AnsiConsole.Markup("[aqua]What is the item's weight? Enter 0 or greater.[/] ");
            string input = Console.ReadLine()?.Trim() ?? string.Empty;

            if (double.TryParse(input, out double weight) && double.IsFinite(weight) && weight >= 0)
            {
                return weight;
            }

            AnsiConsole.MarkupLine("[red]Enter a valid non-negative weight.[/]");
        }
    }

    private static int ReadQuantity()
    {
        while (true)
        {
            AnsiConsole.Markup("[aqua]How many are in the inventory? Enter a positive whole number.[/] ");
            string input = Console.ReadLine()?.Trim() ?? string.Empty;

            if (int.TryParse(input, out int quantity) && quantity > 0)
            {
                return quantity;
            }

            AnsiConsole.MarkupLine("[red]Enter a valid quantity greater than zero.[/]");
        }
    }

    private static void RemoveFromMenu(Character character)
    {
        if (character.CharactersInventory.Count == 0)
        {
            AnsiConsole.MarkupLine("[yellow]The inventory is empty.[/]");
            return;
        }

        Display(character);

        // Picks by position, not by item, so two identical items stay distinguishable.
        const int cancel = -1;
        int index = Prompts.Choose(
            "[aqua]Which item do you want to remove?[/]",
            Enumerable.Range(0, character.CharactersInventory.Count).Append(cancel),
            i => i == cancel
                ? Prompts.Cancel
                : $"{character.CharactersInventory[i].Name} (x{character.CharactersInventory[i].Quantity})");

        if (index == cancel)
        {
            return;
        }

        string itemName = character.CharactersInventory[index].Name;
        if (Remove(character, index))
        {
            AnsiConsole.MarkupLine($"[red]{Markup.Escape(itemName)} removed from the inventory.[/]");
        }
    }
}

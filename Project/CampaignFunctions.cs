using Spectre.Console;

public static class CampaignFunctions
{
    private enum CampaignsAction { View, Open, Create, Back }

    private enum CampaignAction { Details, ManageParty, PartyStats, Edit, Delete, Back }

    private enum CampaignField { Description, DungeonMaster, StartedOn, Schedule, NextSession, Status, Done }

    private enum PartyAction { View, EditMembers, LevelUp, ShortRest, LongRest, Back }

    public static void Menu(CampaignBook campaigns, Registry registry)
    {
        while (true)
        {
            Console.WriteLine();
            CampaignsAction action = Prompts.Choose(
                "[bold aqua]Campaigns[/] [blue]— what do you want to do?[/]",
                Enum.GetValues<CampaignsAction>(),
                choice => choice switch
                {
                    CampaignsAction.View => "View campaigns",
                    CampaignsAction.Open => "Open a campaign",
                    CampaignsAction.Create => "Create campaign",
                    _ => "Back"
                });

            switch (action)
            {
                case CampaignsAction.View:
                    DisplayTable(campaigns, registry);
                    break;
                case CampaignsAction.Open:
                    Campaign? picked = Pick(campaigns, "[aqua]Which campaign?[/]");
                    if (picked != null)
                    {
                        CampaignMenu(campaigns, registry, picked);
                    }
                    break;
                case CampaignsAction.Create:
                    Create(campaigns);
                    break;
                case CampaignsAction.Back:
                    return;
            }
        }
    }

    private static Campaign? Pick(CampaignBook campaigns, string title)
    {
        if (campaigns.Count == 0)
        {
            AnsiConsole.MarkupLine("[yellow]There are no campaigns yet.[/]");
            return null;
        }

        return Prompts.ChooseOrCancel(
            title,
            campaigns.All().OrderByDescending(c => c.IsActive).ThenBy(c => c.Name),
            c => c.IsActive ? c.Name : $"{c.Name} (ended)");
    }

    private static void CampaignMenu(CampaignBook campaigns, Registry registry, Campaign campaign)
    {
        while (true)
        {
            Console.WriteLine();
            CampaignAction action = Prompts.Choose(
                $"[bold aqua]{Markup.Escape(campaign.Name)}[/] [blue]— what do you want to do?[/]",
                Enum.GetValues<CampaignAction>(),
                choice => choice switch
                {
                    CampaignAction.Details => "View details",
                    CampaignAction.ManageParty => "Manage party",
                    CampaignAction.PartyStats => "Party stats",
                    CampaignAction.Edit => "Edit details",
                    CampaignAction.Delete => "Delete campaign",
                    _ => "Back"
                });

            switch (action)
            {
                case CampaignAction.Details:
                    DisplayDetails(campaign, registry);
                    break;
                case CampaignAction.ManageParty:
                    ManageParty(campaigns, campaign, registry);
                    break;
                case CampaignAction.PartyStats:
                    ShowPartyStats(campaign, registry);
                    break;
                case CampaignAction.Edit:
                    Edit(campaigns, campaign);
                    break;
                case CampaignAction.Delete:
                    if (Prompts.YesNo($"[red]Delete {Markup.Escape(campaign.Name)}? Its characters stay on file.[/]"))
                    {
                        foreach (Character member in campaign.Party.ToList())
                        {
                            Leave(campaign, member);
                        }

                        campaigns.Remove(campaign);
                        AnsiConsole.MarkupLine($"[red]{Markup.Escape(campaign.Name)} has been deleted.[/]");
                        return;
                    }
                    break;
                case CampaignAction.Back:
                    return;
            }
        }
    }

    public static void DisplayTable(CampaignBook campaigns, Registry registry)
    {
        if (campaigns.Count == 0)
        {
            AnsiConsole.MarkupLine("[yellow]There are no campaigns yet.[/]");
            return;
        }

        var table = new Table
        {
            Border = TableBorder.Rounded,
            BorderStyle = new Style(Color.Violet)
        };

        table.Title("[bold purple]Campaigns[/]");
        table.AddColumn("[bold DarkMagenta]Name[/]");
        table.AddColumn("[bold aqua]Status[/]");
        table.AddColumn("[bold DarkViolet]Dungeon Master[/]");
        table.AddColumn("[bold DeepSkyBlue4]Started[/]");
        table.AddColumn("[bold blue]Next Session[/]");
        table.AddColumn("[bold teal]Party[/]");
        table.AddColumn("[bold CornflowerBlue]Avg Level[/]");

        int rowIndex = 0;
        foreach (Campaign campaign in campaigns.All().OrderByDescending(c => c.IsActive).ThenBy(c => c.Name))
        {
            string rowColor = rowIndex % 2 == 0 ? "blue" : "purple";
            List<Character> party = CampaignBook.PartyOf(campaign, registry);

            table.AddRow(
                $"[{rowColor}]{Markup.Escape(campaign.Name)}[/]",
                campaign.IsActive ? "[green]Active[/]" : "[grey]Ended[/]",
                $"[{rowColor}]{Markup.Escape(OrDash(campaign.DungeonMaster))}[/]",
                $"[{rowColor}]{FormatDate(campaign.StartedOn)}[/]",
                $"[{rowColor}]{FormatDateTime(campaign.NextSession)}[/]",
                $"[{rowColor}]{party.Count}[/]",
                $"[{rowColor}]{(party.Count == 0 ? "-" : party.Average(c => c.Level).ToString("0.0"))}[/]");

            rowIndex++;
        }

        AnsiConsole.Write(table);
    }

    private static void DisplayDetails(Campaign campaign, Registry registry)
    {
        var grid = new Grid().AddColumn().AddColumn();
        grid.AddRow("[blue]Status[/]", campaign.IsActive ? "[green]Active[/]" : "[grey]Ended[/]");
        grid.AddRow("[blue]Dungeon Master[/]", Markup.Escape(OrDash(campaign.DungeonMaster)));
        grid.AddRow("[blue]Started[/]", FormatDate(campaign.StartedOn));
        grid.AddRow("[blue]Schedule[/]", Markup.Escape(OrDash(campaign.Schedule)));
        grid.AddRow("[blue]Next session[/]", FormatDateTime(campaign.NextSession));
        grid.AddRow("[blue]Description[/]", Markup.Escape(OrDash(campaign.Description)));

        AnsiConsole.Write(new Panel(grid)
            .Header($"[bold purple]{Markup.Escape(campaign.Name)}[/]")
            .Border(BoxBorder.Rounded)
            .BorderStyle(new Style(Color.Violet)));

        List<Character> party = CampaignBook.PartyOf(campaign, registry);
        if (party.Count == 0)
        {
            AnsiConsole.MarkupLine("[yellow]No one is in this party yet.[/]");
            return;
        }

        AnsiConsole.MarkupLine("[bold DarkViolet]Party[/]");
        foreach (Character member in party)
        {
            AnsiConsole.MarkupLine($"  [aqua]{Markup.Escape(member.Line())}[/]");
        }
    }

    private static void ManageParty(CampaignBook campaigns, Campaign campaign, Registry registry)
    {
        while (true)
        {
            Console.WriteLine();
            int partySize = CampaignBook.PartyOf(campaign, registry).Count;
            PartyAction action = Prompts.Choose(
                $"[bold aqua]{Markup.Escape(campaign.Name)} party[/] [blue]({partySize} member(s)) — what do you want to do?[/]",
                Enum.GetValues<PartyAction>(),
                choice => choice switch
                {
                    PartyAction.View => "View party",
                    PartyAction.EditMembers => "Edit party members",
                    PartyAction.LevelUp => "Level up party",
                    PartyAction.ShortRest => "Short rest",
                    PartyAction.LongRest => "Long rest",
                    _ => "Back"
                });

            switch (action)
            {
                case PartyAction.View:
                    List<Character> party = CampaignBook.PartyOf(campaign, registry);
                    if (party.Count == 0)
                    {
                        AnsiConsole.MarkupLine("[yellow]No one is in this party yet. Choose Edit party members to add some.[/]");
                        break;
                    }

                    CharacterTable.DisplayGroup($"{campaign.Name} Party", party);

                    if (Prompts.YesNo("[DeepSkyBlue4]Would you like to select a character?[/]"))
                    {
                        CharacterFunctions.SelectCharacter(registry, campaigns, party);
                    }
                    break;
                case PartyAction.EditMembers:
                    EditPartyMembers(campaign, registry);
                    break;
                case PartyAction.LevelUp:
                    LevelUpParty(campaign, registry);
                    break;
                case PartyAction.ShortRest:
                    ShortRestParty(campaign, registry);
                    break;
                case PartyAction.LongRest:
                    LongRestParty(campaign, registry);
                    break;
                case PartyAction.Back:
                    return;
            }
        }
    }

    private static void ShowPartyStats(Campaign campaign, Registry registry)
    {
        List<Character> party = CampaignBook.PartyOf(campaign, registry);

        if (party.Count == 0)
        {
            AnsiConsole.MarkupLine("[yellow]No one is in this party yet.[/]");
            return;
        }

        var stats = new
        {
            Total = party.Count,
            ByClass = party
                .GroupBy(character => character.Class, StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(group => group.Count())
                .ThenBy(group => group.Key)
                .Select(group => (Name: group.Key, Count: group.Count()))
                .ToList(),
            BySpecies = party
                .GroupBy(character => character.Species, StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(group => group.Count())
                .ThenBy(group => group.Key)
                .Select(group => (Name: group.Key, Count: group.Count()))
                .ToList(),
            AverageLevel = party.Average(character => character.Level),
            TotalWeight = party
                .SelectMany(character => character.CharactersInventory)
                .Sum(item => item.TotalWeight)
        };

        AnsiConsole.MarkupLine($"[bold purple]\n{Markup.Escape(campaign.Name)} Party Stats[/]");
        AnsiConsole.MarkupLine($"[blue]Party members:[/] {stats.Total}");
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

    // Each member decides how many hit dice to spend, so this walks the party one at a time.
    private static void ShortRestParty(Campaign campaign, Registry registry)
    {
        List<Character> party = CampaignBook.PartyOf(campaign, registry);
        if (party.Count == 0)
        {
            AnsiConsole.MarkupLine("[yellow]No one is in this party yet.[/]");
            return;
        }

        AnsiConsole.MarkupLine($"[bold purple]{Markup.Escape(campaign.Name)} takes a short rest.[/]");
        foreach (Character member in party)
        {
            CharacterFunctions.ShortRest(member);
        }
    }

    private static void LongRestParty(Campaign campaign, Registry registry)
    {
        List<Character> party = CampaignBook.PartyOf(campaign, registry);
        if (party.Count == 0)
        {
            AnsiConsole.MarkupLine("[yellow]No one is in this party yet.[/]");
            return;
        }

        if (!Prompts.YesNo($"[aqua]Long rest for all {party.Count} member(s) of {Markup.Escape(campaign.Name)}?[/]"))
        {
            AnsiConsole.MarkupLine("[yellow]No one rested.[/]");
            return;
        }

        foreach (Character member in party)
        {
            CharacterFunctions.LongRest(member);
        }
    }

    private static void LevelUpParty(Campaign campaign, Registry registry)
    {
        List<Character> party = CampaignBook.PartyOf(campaign, registry);
        if (party.Count == 0)
        {
            AnsiConsole.MarkupLine("[yellow]No one is in this party yet.[/]");
            return;
        }

        if (!Prompts.YesNo($"[aqua]Level up all {party.Count} member(s) of {Markup.Escape(campaign.Name)}?[/]"))
        {
            AnsiConsole.MarkupLine("[yellow]No one was leveled up.[/]");
            return;
        }

        foreach (Character member in party)
        {
            int before = member.Level;
            member.LevelUp();

            // LevelUp stops at 20, so say so rather than reporting a level-up that didn't happen.
            AnsiConsole.MarkupLine(member.Level > before
                ? $"[DeepSkyBlue4]{Markup.Escape(member.Name)}: level {before} → [bold]{member.Level}[/][/]"
                : $"[grey]{Markup.Escape(member.Name)} is already at the max level ({member.Level}).[/]");
        }
    }

    // A checkbox list of every character, with the current party already ticked.
    private static void EditPartyMembers(Campaign campaign, Registry registry)
    {
        List<Character> everyone = registry.Sorted();
        if (everyone.Count == 0)
        {
            AnsiConsole.MarkupLine("[yellow]There are no characters on file to add.[/]");
            return;
        }

        List<Character> before = CampaignBook.PartyOf(campaign, registry);

        var prompt = new MultiSelectionPrompt<Character>()
            .Title($"[aqua]Who is in {Markup.Escape(campaign.Name)}?[/]")
            .NotRequired()
            .PageSize(12)
            .MoreChoicesText("[grey](Move up and down to see more)[/]")
            .InstructionsText("[grey](Space to toggle, Enter to save)[/]")
            .HighlightStyle(new Style(Color.Magenta1, decoration: Decoration.Bold))
            .UseConverter(c => $"[#8700D7]{Markup.Escape($"{c.Name} — {c.Species} {c.Class}, level {c.Level}")}[/]")
            .AddChoices(everyone);

        foreach (Character member in before)
        {
            prompt.Select(member);
        }

        List<Character> after = AnsiConsole.Prompt(prompt);

        foreach (Character joined in after.Except(before))
        {
            Join(campaign, joined);
        }

        foreach (Character left in before.Except(after))
        {
            Leave(campaign, left);
        }

        AnsiConsole.MarkupLine($"[green]{Markup.Escape(campaign.Name)} now has a party of {after.Count}.[/]");
    }

    // The character-side view of the same link: tick the campaigns this character plays in.
    public static void ManageCharacterCampaigns(Character character, CampaignBook campaigns)
    {
        if (campaigns.Count == 0)
        {
            AnsiConsole.MarkupLine("[yellow]There are no campaigns yet. Create one from the main menu.[/]");
            return;
        }

        List<Campaign> all = campaigns.All();
        List<Campaign> before = all.Where(c => c.Party.Contains(character)).ToList();

        var prompt = new MultiSelectionPrompt<Campaign>()
            .Title($"[aqua]Which campaigns is {Markup.Escape(character.Name)} in?[/]")
            .NotRequired()
            .PageSize(12)
            .MoreChoicesText("[grey](Move up and down to see more)[/]")
            .InstructionsText("[grey](Space to toggle, Enter to save)[/]")
            .HighlightStyle(new Style(Color.Magenta1, decoration: Decoration.Bold))
            .UseConverter(c => $"[#8700D7]{Markup.Escape(c.IsActive ? c.Name : $"{c.Name} (ended)")}[/]")
            .AddChoices(all);

        foreach (Campaign campaign in before)
        {
            prompt.Select(campaign);
        }

        List<Campaign> after = AnsiConsole.Prompt(prompt);

        foreach (Campaign joined in after.Except(before))
        {
            Join(joined, character);
        }

        foreach (Campaign left in before.Except(after))
        {
            Leave(left, character);
        }

        AnsiConsole.MarkupLine(after.Count == 0
            ? $"[yellow]{Markup.Escape(character.Name)} is not in any campaign.[/]"
            : $"[green]{Markup.Escape(character.Name)} is in {Markup.Escape(string.Join(", ", after.Select(c => c.Name)))}.[/]");
    }

    // Both sides are kept in step by hand, so screens read the right thing before the next
    // save. EF only syncs the two lists itself when it detects changes.
    private static void Join(Campaign campaign, Character character)
    {
        if (!campaign.Party.Contains(character))
        {
            campaign.Party.Add(character);
        }

        if (!character.Campaigns.Contains(campaign))
        {
            character.Campaigns.Add(campaign);
        }
    }

    private static void Leave(Campaign campaign, Character character)
    {
        campaign.Party.Remove(character);
        character.Campaigns.Remove(campaign);
    }

    private static void Create(CampaignBook campaigns)
    {
        string name;
        while (true)
        {
            AnsiConsole.Markup("[aqua]Campaign name (enter to cancel):[/] ");
            name = Console.ReadLine()?.Trim() ?? string.Empty;

            if (string.IsNullOrEmpty(name))
            {
                return;
            }

            if (name.Length > 100)
            {
                AnsiConsole.MarkupLine("[red]Keep the name to 100 characters or fewer.[/]");
                continue;
            }

            if (campaigns.Find(name) != null)
            {
                AnsiConsole.MarkupLine($"[red]A campaign named {Markup.Escape(name)} already exists.[/]");
                continue;
            }

            break;
        }

        var campaign = new Campaign(name)
        {
            DungeonMaster = ReadOptionalText("Dungeon Master", 100) ?? string.Empty,
            Description = ReadOptionalText("Description", null) ?? string.Empty,
            StartedOn = ReadOptionalDate("Start date") ?? DateOnly.FromDateTime(DateTime.Today),
            Schedule = ReadOptionalText("Schedule (e.g. every other Friday, 7pm)", 200) ?? string.Empty,
            NextSession = ReadOptionalDateTime("Next session")
        };

        campaigns.Add(campaign);
        AnsiConsole.MarkupLine($"[green]{Markup.Escape(campaign.Name)} was created. Open it to add a party.[/]");
    }

    private static void Edit(CampaignBook campaigns, Campaign campaign)
    {
        while (true)
        {
            Console.WriteLine();
            CampaignField field = Prompts.Choose(
                $"[bold aqua]Edit {Markup.Escape(campaign.Name)}[/] [blue]— which field do you want to change?[/]",
                Enum.GetValues<CampaignField>(),
                choice => choice switch
                {
                    CampaignField.Description => $"Description ({OrDash(campaign.Description)})",
                    CampaignField.DungeonMaster => $"Dungeon Master ({OrDash(campaign.DungeonMaster)})",
                    CampaignField.StartedOn => $"Start date ({FormatDate(campaign.StartedOn)})",
                    CampaignField.Schedule => $"Schedule ({OrDash(campaign.Schedule)})",
                    CampaignField.NextSession => $"Next session ({FormatDateTime(campaign.NextSession)})",
                    CampaignField.Status => campaign.IsActive ? "Mark as ended" : "Mark as active",
                    _ => "Done"
                });

            switch (field)
            {
                case CampaignField.Description:
                    campaign.Description = ReadOptionalText("Description", null) ?? campaign.Description;
                    break;
                case CampaignField.DungeonMaster:
                    campaign.DungeonMaster = ReadOptionalText("Dungeon Master", 100) ?? campaign.DungeonMaster;
                    break;
                case CampaignField.StartedOn:
                    campaign.StartedOn = ReadOptionalDate("Start date") ?? campaign.StartedOn;
                    break;
                case CampaignField.Schedule:
                    campaign.Schedule = ReadOptionalText("Schedule", 200) ?? campaign.Schedule;
                    break;
                case CampaignField.NextSession:
                    campaign.NextSession = ReadOptionalDateTime("Next session") ?? campaign.NextSession;
                    break;
                case CampaignField.Status:
                    campaign.IsActive = !campaign.IsActive;
                    AnsiConsole.MarkupLine($"[green]{Markup.Escape(campaign.Name)} is now {(campaign.IsActive ? "active" : "ended")}.[/]");
                    break;
                case CampaignField.Done:
                    return;
            }
        }
    }

    // Each reader returns null when the person presses Enter, meaning "leave it as it is".

    private static string? ReadOptionalText(string field, int? maxLength)
    {
        while (true)
        {
            AnsiConsole.Markup($"[aqua]{Markup.Escape(field)} (press enter to skip):[/] ");
            string input = Console.ReadLine()?.Trim() ?? string.Empty;

            if (string.IsNullOrEmpty(input))
            {
                return null;
            }

            if (maxLength != null && input.Length > maxLength)
            {
                AnsiConsole.MarkupLine($"[red]Keep it to {maxLength} characters or fewer.[/]");
                continue;
            }

            return input;
        }
    }

    private static DateOnly? ReadOptionalDate(string field)
    {
        while (true)
        {
            AnsiConsole.Markup($"[aqua]{Markup.Escape(field)} as yyyy-mm-dd (press enter to skip):[/] ");
            string input = Console.ReadLine()?.Trim() ?? string.Empty;

            if (string.IsNullOrEmpty(input))
            {
                return null;
            }

            if (DateOnly.TryParse(input, out DateOnly date))
            {
                return date;
            }

            AnsiConsole.MarkupLine("[red]That isn't a date. Try something like 2026-12-18.[/]");
        }
    }

    private static DateTime? ReadOptionalDateTime(string field)
    {
        while (true)
        {
            AnsiConsole.Markup($"[aqua]{Markup.Escape(field)} as yyyy-mm-dd hh:mm (press enter to skip):[/] ");
            string input = Console.ReadLine()?.Trim() ?? string.Empty;

            if (string.IsNullOrEmpty(input))
            {
                return null;
            }

            if (DateTime.TryParse(input, out DateTime when))
            {
                return when;
            }

            AnsiConsole.MarkupLine("[red]That isn't a date and time. Try something like 2026-12-18 19:00.[/]");
        }
    }

    private static string OrDash(string value) => string.IsNullOrWhiteSpace(value) ? "-" : value;

    private static string FormatDate(DateOnly? date) => date?.ToString("yyyy-MM-dd") ?? "-";

    private static string FormatDateTime(DateTime? when) => when?.ToString("yyyy-MM-dd HH:mm") ?? "-";
}

public enum MainMenuOption
{
    AddCharacter,
    ViewCharacters,
    Campaigns,
    RemoveCharacterBySelection,
    RollDice,
    ViewCharactersSorted,
    ImportCharacters,
    WhoHasGear,
    Exit
}

public static class MenuItems
{
    public static readonly IReadOnlyDictionary<MainMenuOption, string> Labels = new Dictionary<MainMenuOption, string>
    {
        [MainMenuOption.Campaigns] = "Campaigns",
        [MainMenuOption.AddCharacter] = "Add Character",
        [MainMenuOption.ViewCharacters] = "View All Characters",
        [MainMenuOption.ViewCharactersSorted] = "View Characters Sorted By Name",
        [MainMenuOption.WhoHasGear] = "Who Has Gear?",
        [MainMenuOption.RemoveCharacterBySelection] = "Remove Character",
        [MainMenuOption.RollDice] = "Roll Dice",
        [MainMenuOption.ImportCharacters] = "Import Characters From JSON",
        [MainMenuOption.Exit] = "Exit"
    };
}

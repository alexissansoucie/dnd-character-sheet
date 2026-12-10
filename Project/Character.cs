using Spectre.Console;
using System.Text.Json.Serialization;

public class Character : IListed
{
    public int Id { get; set; }
    private string _name = "Unknown";
    private string _firstName = "Unknown";
    private string _lastName = "Unknown";
    private string _species = "Unknown";
    private string _class = "Unknown";
    private string _background = "Unknown";
    public string Kind => "CHARACTER";
    public List<CharacterInventory> CharactersInventory { get; private set; } = new List<CharacterInventory>();

    // The other side of Campaign.Party. Ignored by JSON so a character never drags its campaigns
    // (and through them, every other character) into a serialized file.
    [JsonIgnore]
    public List<Campaign> Campaigns { get; private set; } = new List<Campaign>();
    public DateTime? Added { get; private set; }

    public string AddedOn()
    {
        if (Added == null)
        {
            return "-";
        }

        return Added.Value.ToString("yyyy-MM-dd");
    }
    private int _deathSaveRolls = 3;
    public int DeathSaveRolls
    {
        get { return _deathSaveRolls; }
        set { _deathSaveRolls = Math.Clamp(value, 0, 3); }
    }

    public string Line() => $"{Name} is a {Species} {Class} and is currently Level {Level} - added {AddedOn()}, {DeathSaveRolls} Death Save Rolls - remaining";

    [JsonInclude]
    public string Name
    {
        get { return _name; }
        set
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                _name = value.Trim();
            }
        }
    }

    [JsonInclude]
    public string FirstName
    {
        get { return _firstName; }
        set
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                _firstName = value.Trim();
            }
        }
    }

    [JsonInclude]
    public string LastName
    {
        get { return _lastName; }
        set
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                _lastName = value.Trim();
            }
        }
    }

    [JsonInclude]
    public string Species
    {
        get { return _species; }
        set
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                _species = value.Trim();
            }
        }
    }

    [JsonInclude]
    public string Class
    {
        get { return _class; }
        set
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                _class = value.Trim();
            }
        }
    }

    [JsonInclude]
    public string Background
    {
        get { return _background; }
        set
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                _background = value.Trim();
            }
        }
    }

    [JsonInclude]
    public int Age { get; private set; }

    // Same rule as AddCharacter: age must be 0 or higher. Returns false and leaves Age unchanged otherwise.
    public bool ChangeAge(int age)
    {
        if (age < 0)
        {
            return false;
        }

        Age = age;
        return true;
    }

    [JsonInclude]
    public int Level { get; private set; } = 1;

    public void LevelUp()
    {
        if (Level < 20)
        {
            Level++;
        }
    }

    public Character()
    {
    }

    public Character(string name)
    {
        Name = name;
    }

    public Character(string name, string firstName, string lastName, string species, string characterClass, string background, int age)
    {
        Name = name;
        FirstName = firstName;
        LastName = lastName;
        Species = species;
        Class = characterClass;
        Background = background;
        Age = age;
        Added = DateTime.Now;
    }
    public static Character AddCharacter()
    {
        AnsiConsole.Markup("[aqua]What is your Character's first name?[/] ");
        string firstName;
        do
        {
            firstName = Console.ReadLine()?.Trim() ?? string.Empty;
            if (!firstName.Any(char.IsLetter))
            {
                AnsiConsole.MarkupLine("[red]Enter a first name that contains at least one letter.[/]");
                AnsiConsole.Markup("[aqua]What is your Character's first name?[/] ");
            }
        } while (!firstName.Any(char.IsLetter));

        AnsiConsole.Markup("[aqua]What is your Character's last name?[/] ");
        string lastName;
        do
        {
            lastName = Console.ReadLine()?.Trim() ?? string.Empty;
            if (!lastName.Any(char.IsLetter))
            {
                AnsiConsole.MarkupLine("[red]Enter a last name that contains at least one letter.[/]");
                AnsiConsole.Markup("[aqua]What is your Character's last name?[/] ");
            }
        } while (!lastName.Any(char.IsLetter));

        string name = $"{firstName} {lastName}";


        AnsiConsole.Markup("[blue]What is your Character's species?[/] ");
        string species;
        do
        {
            species = Console.ReadLine()?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(species))
            {
                AnsiConsole.MarkupLine("[red]A response is required.[/]");
                AnsiConsole.Markup("[blue]What is your Character's species?[/] ");
            }
        } while (string.IsNullOrEmpty(species));

        AnsiConsole.Markup("[purple]What is your Character's class?[/] ");
        string characterClass;
        do
        {
            characterClass = Console.ReadLine()?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(characterClass))
            {
                AnsiConsole.MarkupLine("[red]A response is required.[/]");
                AnsiConsole.Markup("[purple]What is your Character's class?[/] ");
            }
        } while (string.IsNullOrEmpty(characterClass));

        AnsiConsole.Markup("[blue]What is your Character's background?[/] ");
        string background;
        do
        {
            background = Console.ReadLine()?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(background))
            {
                AnsiConsole.MarkupLine("[red]A response is required.[/]");
                AnsiConsole.Markup("[blue]What is your Character's background?[/] ");
            }
        } while (string.IsNullOrEmpty(background));

        AnsiConsole.Markup("[aqua]What is your Character's age?[/] ");
        int age;
        string ageInput;
        do
        {
            ageInput = Console.ReadLine()?.Trim() ?? string.Empty;
            if (!int.TryParse(ageInput, out age) || age < 0)
            {
                AnsiConsole.MarkupLine("[red]Please enter a valid age.[/]");
                AnsiConsole.Markup("[aqua]What is your Character's age?[/] ");
            }
        } while (!int.TryParse(ageInput, out age) || age < 0);

        return new Character(name, firstName, lastName, species, characterClass, background, age);
    }
}



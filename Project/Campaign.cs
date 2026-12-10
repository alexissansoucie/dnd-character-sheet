public class Campaign : IListed
{
    private string _name = "Unknown";

    public int Id { get; set; }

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

    public string Description { get; set; } = string.Empty;

    public string DungeonMaster { get; set; } = string.Empty;

    public DateOnly? StartedOn { get; set; }

    // Free text for the recurring slot, e.g. "Every other Friday, 7pm".
    public string Schedule { get; set; } = string.Empty;

    public DateTime? NextSession { get; set; }

    public bool IsActive { get; set; } = true;

    // Many-to-many: a character can sit in several campaigns. EF keeps the pairs in a join table.
    public List<Character> Party { get; private set; } = new List<Character>();

    public string Kind => "CAMPAIGN";

    public string Line() =>
        $"{Name} ({(IsActive ? "active" : "ended")}) run by {(DungeonMaster.Length == 0 ? "-" : DungeonMaster)}, party of {Party.Count}";

    // For EF Core, which builds the object first and then fills in the columns.
    private Campaign()
    {
    }

    public Campaign(string name)
    {
        Name = name;
    }
}

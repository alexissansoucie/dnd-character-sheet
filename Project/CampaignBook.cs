using Microsoft.EntityFrameworkCore;

// Holds the campaigns the way Registry holds the characters. Kept separate from Registry
// because Registry's shape is dictated by the course checks.
public class CampaignBook
{
    private readonly List<Campaign> _campaigns = new List<Campaign>();

    public int Count => _campaigns.Count;

    public List<Campaign> All() => _campaigns.OrderBy(c => c.Name).ToList();

    public Campaign? Find(string name) =>
        _campaigns.FirstOrDefault(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));

    public bool Add(Campaign campaign)
    {
        if (Find(campaign.Name) != null)
        {
            return false;
        }

        _campaigns.Add(campaign);
        return true;
    }

    public void Remove(Campaign campaign)
    {
        _campaigns.Remove(campaign);
    }

    // The party as it stands right now. A character removed from the registry this run is
    // still in Party until the next save, so it is filtered out here.
    public static List<Character> PartyOf(Campaign campaign, Registry registry)
    {
        List<Character> onFile = registry.All();
        return campaign.Party.Where(onFile.Contains).OrderBy(c => c.Name).ToList();
    }

    // Run after registry.Load on the SAME context: EF's identity resolution then hands back
    // the very Character objects the registry holds, so both sides of the link stay in sync.
    public void Load(ProjectContext db)
    {
        _campaigns.Clear();
        _campaigns.AddRange(db.Campaigns.Include(c => c.Party).OrderBy(c => c.Id));
    }

    // Run BEFORE registry.Save, so a character removed this run is unlinked first and
    // EF never re-inserts it by following a campaign's Party.
    public void Save(ProjectContext db, Registry registry)
    {
        List<Character> onFile = registry.All();

        foreach (Campaign campaign in _campaigns)
        {
            campaign.Party.RemoveAll(character => !onFile.Contains(character));

            // Ask EF whether it knows this campaign, not whether Id is 0: a provider may hand out
            // real key values as soon as something is added.
            if (db.Entry(campaign).State == EntityState.Detached)
            {
                db.Campaigns.Add(campaign);
            }
        }

        foreach (Campaign row in db.Campaigns.Local.ToList())
        {
            if (!_campaigns.Contains(row))
            {
                db.Campaigns.Remove(row);
            }
        }
    }
}

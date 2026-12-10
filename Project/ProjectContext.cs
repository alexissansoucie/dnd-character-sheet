using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

public class ProjectContext : DbContext
{
    public DbSet<Character> Characters { get; set; }
    public DbSet<CharacterInventory> CharactersInventory { get; set; }
    public DbSet<Campaign> Campaigns { get; set; }
    public ProjectContext()
    {
    }

    public ProjectContext(DbContextOptions<ProjectContext> options)
        : base(options)
    {
    }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        if (options.IsConfigured)
        {
            return;
        }

        IConfiguration config = new ConfigurationBuilder()
            .AddUserSecrets<ProjectContext>()
            .Build();

        options.UseSqlServer(config["ConnectionStrings:Project"]);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Character>()
            .HasMany(character => character.CharactersInventory)
            .WithOne()
            .HasForeignKey(detail => detail.YourRecordId);

        modelBuilder.Entity<Campaign>(campaign =>
        {
            campaign.Property(c => c.Name).HasMaxLength(100);
            campaign.HasIndex(c => c.Name).IsUnique();
            campaign.Property(c => c.DungeonMaster).HasMaxLength(100);
            campaign.Property(c => c.Schedule).HasMaxLength(200);

            // Join table CampaignCharacters (CampaignId, CharacterId). Deleting either side
            // deletes only the pairing rows, never the other side's records.
            campaign.HasMany(c => c.Party)
                .WithMany(character => character.Campaigns)
                .UsingEntity<Dictionary<string, object>>(
                    "CampaignCharacters",
                    toCharacter => toCharacter.HasOne<Character>().WithMany().HasForeignKey("CharacterId"),
                    toCampaign => toCampaign.HasOne<Campaign>().WithMany().HasForeignKey("CampaignId"),
                    join => join.HasKey("CampaignId", "CharacterId"));
        });
    }
}
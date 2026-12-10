// Project/Registry.cs
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query;
using System.Text.Json;


public class Registry : IListed
{
    private readonly List<Character> _items = new List<Character>();

    public static string Topic => "D&D Character Sheet Manager";     // ← yours

    public Character NewItem(string name) => new Character(name);
    public CharacterInventory NewDetail(string name) => new CharacterInventory(name);

    public void Add(Character item)
    {
        if (Find(item.Name) != null)
        {
            return;
        }
        _items.Add(item);
    }

    public List<IListed> Everything()
    {
        List<IListed> listing = new List<IListed>();

        listing.Add(this);

        foreach (Character item in _items)
        {
            listing.Add(item);
        }

        return listing;
    }

    public int Count => _items.Count;

    public List<Character> All()
    {
        return new List<Character>(_items);                                 // ← yours
    }

    public Character? Find(string name)
    {
        return _items.FirstOrDefault(item =>
            string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));
    }

    public bool Remove(string name)
    {
        Character? found = Find(name);

        if (found == null)
        {
            return false;
        }

        _items.Remove(found);
        return true;
    }

    public string Kind => "REGISTRY";

    public string Line() => $"{Registry.Topic} with {_items.Count} on file";

    public void Save(ProjectContext db)
    {
        foreach (Character item in _items)
        {
            // Already queued for insert, e.g. reached through a new campaign's party.
            // Calling Update on it would turn that insert into an update of a row that doesn't exist.
            if (db.Entry(item).State == EntityState.Added)
            {
                continue;
            }

            if (item.Id == 0)
            {
                db.Characters.Add(item);
            }
            else
            {
                db.Characters.Update(item);
            }
        }

        foreach (Character row in db.Characters.ToList())
        {
            if (!_items.Any(item => item.Id == row.Id))
            {
                db.Characters.Remove(row);
            }
        }

        db.SaveChanges();
    }

    public void Load(ProjectContext db)
    {
        List<Character> loaded = db.Characters
            .Include(item => item.CharactersInventory)
            .OrderBy(item => item.Id)
            .ToList();

        if (loaded.Count == 0)
        {
            return;
        }

        _items.Clear();


        _items.AddRange(loaded);
    }

    public List<string> WithDetails(ProjectContext db)
    {
        return db.Characters
            .Where(item => item.CharactersInventory.Any())
            .OrderBy(item => item.Name)
            .Select(item => item.Name)
            .ToList();
    }

    public List<Character> Matching(string term)
    {
        return _items
            .Where(item => item.Name.Contains(term, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    public List<string> Names()
    {
        return _items.Select(item => item.Name).ToList();
    }

    public List<Character> Sorted()
    {
        return _items.OrderBy(item => item.Name).ToList();
    }

        public int Import(string path)
    {
        string json = File.ReadAllText(path);
        List<string> names = JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();

                foreach (string name in names)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new InvalidDataException("The file has a blank name in it.");
            }
        }
        
        int before = Count;

        foreach (string name in names)
        {
            Add(NewItem(name));
        }

        return Count - before;
    }
}
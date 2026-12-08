## What it does

This console app manages D&D characters: you can add, list, find, remove, level them up, roll death saves and dice, edit them, and view party stats. It saves characters and their inventory details in a SQL Server database.

## One decision, and why

I made the `DeathSaveRolls` database column non-null with a default of 3 so existing characters get three death saves when the migration is applied.

## What's next

Next, I want to rename `YourRecordId` to `CharacterId`, add a unique index on character names so the database enforces what the registry currently enforces in memory, and add an export of the registry to JSON.

## Setup

Prerequisites: .NET 10 SDK and SQL Server.

Clone the repository, then set the connection string. It is not in the repo — it lives in User Secrets:

```bash
dotnet user-secrets set "ConnectionStrings:Project" "Server=...;Database=...;..." --project Project
```

Create the database from the migrations:

```bash
dotnet ef database update --project Project
```

Run it:

```bash
dotnet run --project Project
```

Test it:

```bash
dotnet test
```

The menu is: 1 Add, 2 View, 3 Find, 4 Remove by Name, 5 Remove by Selection, 6 Level Up Character(s), 7 Roll Dice, 8 View Sorted, 9 Import from JSON, 10 Party Stats, 11 Who Has Gear?, 0 Exit. Exiting saves your changes and asks about importing characters from a JSON file — for example, `delivery.json`.

## Week by week

From the previous README (commit `98d951c` replaced this log), plus Weeks 13–14 from the commits after it:

- **Week 4:** Initial class build
- **Week 5:** The record does something; the registry can find one, or say there isn't one; and can take one off the books
- **Week 6:** The records know how to be listed; the registry writes its own heading; one list holds them both
- **Week 7:** The project gets a suite of its own; Find hands back the record it holds; removing a stranger says no; the guard, visible in the program; the same name cannot register twice
- **Week 8:** The registry writes itself down, and reads itself back; a record keeps its own facts, and my fact proves it; other design changes / visuals
- **Week 9:** Find and Load, one line each, and my fact about Find; the registry finds every match; the registry hands back its names; and it comes back in order
- **Week 10:** EF Core, and somewhere for the password (User Secrets); a record the database can keep; the migration that made the table; the registry moves into the database; a second save changes the row
- **Week 11:** Removal of a record complete; a removed record stays gone
- **Week 12:** A second table; a test — a record's details come back; a record's details come back; the database answers; broke out functions; migrations fixed
- **Week 13:** A wrong name asks again; the desk catches a bad file; a bad file adds nothing; the program stops in a sentence (`CanConnect` / `DbUpdateException`)
- **Week 14:** A column nobody knows; every record gets three stars — `DeathSaveRolls`, non-null with a default of 3

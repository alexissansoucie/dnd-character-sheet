## What it does

This console app manages D&D characters: you can add, list, find, remove, and level them up. It saves characters and their inventory details in a SQL Server database.

## One decision, and why

I made the `DeathSaveRolls` database column non-null with a default of 3 so existing characters get three death saves when the migration is applied.

## What's next

Next, I want to run the full app with the configured database and check each menu option from start to save.

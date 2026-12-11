using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Project.Migrations
{
    /// <inheritdoc />
    public partial class HitPointsAndHitDice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CurrentHitPoints",
                table: "Characters",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "HitDiceRemaining",
                table: "Characters",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "MaxHitPoints",
                table: "Characters",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // Existing characters have one hit die per level, all unspent.
            // MaxHitPoints stays 0 ("not set") until a player enters it under Edit character.
            migrationBuilder.Sql("UPDATE Characters SET HitDiceRemaining = Level;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CurrentHitPoints",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "HitDiceRemaining",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "MaxHitPoints",
                table: "Characters");
        }
    }
}

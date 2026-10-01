using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Library_Project.Migrations
{
    /// <inheritdoc />
    public partial class ReaderTableModification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Address",
                table: "Readers",
                newName: "EmailAddress");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "EmailAddress",
                table: "Readers",
                newName: "Address");
        }
    }
}

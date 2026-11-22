using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Library_Project.Migrations
{
    /// <inheritdoc />
    public partial class AddReaderCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ReaderCode",
                table: "Readers",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReaderCode",
                table: "Readers");
        }
    }
}

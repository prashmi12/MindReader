using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MindReader.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddFileTypeToBook : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FileType",
                table: "Books",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FileType",
                table: "Books");
        }
    }
}

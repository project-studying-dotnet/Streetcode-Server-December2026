using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Streetcode.DAL.Persistence.Migrations
{
    public partial class AddStreetcodeDatePrecision : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte>(
                name: "EndDatePrecision",
                schema: "streetcode",
                table: "streetcodes",
                type: "tinyint",
                nullable: true);

            migrationBuilder.AddColumn<byte>(
                name: "StartDatePrecision",
                schema: "streetcode",
                table: "streetcodes",
                type: "tinyint",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EndDatePrecision",
                schema: "streetcode",
                table: "streetcodes");

            migrationBuilder.DropColumn(
                name: "StartDatePrecision",
                schema: "streetcode",
                table: "streetcodes");
        }
    }
}

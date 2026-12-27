using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Streetcode.DAL.Persistence.Migrations
{
    public partial class AddFactIndex : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Index",
                schema: "streetcode",
                table: "facts",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql(@"
                UPDATE f
                SET f.[Index] = o.[Position]
                FROM [streetcode].[facts] AS f
                INNER JOIN (
                    SELECT [Id], ROW_NUMBER() OVER (PARTITION BY [StreetcodeId] ORDER BY [Id]) AS [Position]
                    FROM [streetcode].[facts]
                ) AS o ON o.[Id] = f.[Id];");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Index",
                schema: "streetcode",
                table: "facts");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DesafioSprint4RH.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarStatusAcaoEndomarketing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "AcoesEndomarketing",
                type: "varchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Aprovada")
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Status",
                table: "AcoesEndomarketing");
        }
    }
}

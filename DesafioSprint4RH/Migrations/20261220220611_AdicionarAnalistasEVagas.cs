using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DesafioSprint4RH.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarAnalistasEVagas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AnalistaId",
                table: "Funcionarios",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AnalistaId",
                table: "AcoesEndomarketing",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Vagas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    Cargo = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Area = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Posicoes = table.Column<int>(type: "int", nullable: false),
                    DataAbertura = table.Column<DateOnly>(type: "date", nullable: false),
                    DataFechamento = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    AnalistaId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Vagas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Vagas_Usuarios_AnalistaId",
                        column: x => x.AnalistaId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_Funcionarios_AnalistaId",
                table: "Funcionarios",
                column: "AnalistaId");

            migrationBuilder.CreateIndex(
                name: "IX_AcoesEndomarketing_AnalistaId",
                table: "AcoesEndomarketing",
                column: "AnalistaId");

            migrationBuilder.CreateIndex(
                name: "IX_Vagas_AnalistaId",
                table: "Vagas",
                column: "AnalistaId");

            migrationBuilder.AddForeignKey(
                name: "FK_AcoesEndomarketing_Usuarios_AnalistaId",
                table: "AcoesEndomarketing",
                column: "AnalistaId",
                principalTable: "Usuarios",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Funcionarios_Usuarios_AnalistaId",
                table: "Funcionarios",
                column: "AnalistaId",
                principalTable: "Usuarios",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AcoesEndomarketing_Usuarios_AnalistaId",
                table: "AcoesEndomarketing");

            migrationBuilder.DropForeignKey(
                name: "FK_Funcionarios_Usuarios_AnalistaId",
                table: "Funcionarios");

            migrationBuilder.DropTable(
                name: "Vagas");

            migrationBuilder.DropIndex(
                name: "IX_Funcionarios_AnalistaId",
                table: "Funcionarios");

            migrationBuilder.DropIndex(
                name: "IX_AcoesEndomarketing_AnalistaId",
                table: "AcoesEndomarketing");

            migrationBuilder.DropColumn(
                name: "AnalistaId",
                table: "Funcionarios");

            migrationBuilder.DropColumn(
                name: "AnalistaId",
                table: "AcoesEndomarketing");
        }
    }
}

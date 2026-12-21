using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DesafioSprint4RH.Migrations
{
    /// <inheritdoc />
    public partial class VincularVagaAoColaborador : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PosicoesPreenchidas",
                table: "Vagas",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // Vagas que já estavam fechadas contam como totalmente preenchidas
            migrationBuilder.Sql("UPDATE Vagas SET PosicoesPreenchidas = Posicoes WHERE Status = 'Fechada';");

            migrationBuilder.AddColumn<int>(
                name: "VagaId",
                table: "Funcionarios",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Funcionarios_VagaId",
                table: "Funcionarios",
                column: "VagaId");

            migrationBuilder.AddForeignKey(
                name: "FK_Funcionarios_Vagas_VagaId",
                table: "Funcionarios",
                column: "VagaId",
                principalTable: "Vagas",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Funcionarios_Vagas_VagaId",
                table: "Funcionarios");

            migrationBuilder.DropIndex(
                name: "IX_Funcionarios_VagaId",
                table: "Funcionarios");

            migrationBuilder.DropColumn(
                name: "PosicoesPreenchidas",
                table: "Vagas");

            migrationBuilder.DropColumn(
                name: "VagaId",
                table: "Funcionarios");
        }
    }
}

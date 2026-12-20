using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DeskFlow.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AdicionaIndicesDosFiltros : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Tickets_Modulo",
                table: "Tickets",
                column: "Modulo");

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_Prioridade_Prazo",
                table: "Tickets",
                columns: new[] { "Prioridade", "Prazo" },
                descending: new[] { true, false });

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_Status",
                table: "Tickets",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Tickets_Modulo",
                table: "Tickets");

            migrationBuilder.DropIndex(
                name: "IX_Tickets_Prioridade_Prazo",
                table: "Tickets");

            migrationBuilder.DropIndex(
                name: "IX_Tickets_Status",
                table: "Tickets");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UDX.BD.Migrations
{
    /// <inheritdoc />
    public partial class AgregarHijoIdSolicitudClaseYClaseAgendada : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "HijoId",
                table: "SolicitudesClases",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "HijoId",
                table: "ClasesAgendadas",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesClases_HijoId",
                table: "SolicitudesClases",
                column: "HijoId");

            migrationBuilder.CreateIndex(
                name: "IX_ClasesAgendadas_HijoId",
                table: "ClasesAgendadas",
                column: "HijoId");

            migrationBuilder.AddForeignKey(
                name: "FK_ClasesAgendadas_Hijos_HijoId",
                table: "ClasesAgendadas",
                column: "HijoId",
                principalTable: "Hijos",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_SolicitudesClases_Hijos_HijoId",
                table: "SolicitudesClases",
                column: "HijoId",
                principalTable: "Hijos",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ClasesAgendadas_Hijos_HijoId",
                table: "ClasesAgendadas");

            migrationBuilder.DropForeignKey(
                name: "FK_SolicitudesClases_Hijos_HijoId",
                table: "SolicitudesClases");

            migrationBuilder.DropIndex(
                name: "IX_SolicitudesClases_HijoId",
                table: "SolicitudesClases");

            migrationBuilder.DropIndex(
                name: "IX_ClasesAgendadas_HijoId",
                table: "ClasesAgendadas");

            migrationBuilder.DropColumn(
                name: "HijoId",
                table: "SolicitudesClases");

            migrationBuilder.DropColumn(
                name: "HijoId",
                table: "ClasesAgendadas");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AccesoDatos.Migraciones
{
    /// <inheritdoc />
    public partial class AtletaModulo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Atletas_Dni",
                table: "Atletas");

            // 1 = EntrenamientoDeportivo (todos los atletas actuales).
            migrationBuilder.AddColumn<int>(
                name: "Modulo",
                table: "Atletas",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateIndex(
                name: "IX_Atletas_Dni_Modulo",
                table: "Atletas",
                columns: new[] { "Dni", "Modulo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Atletas_Modulo",
                table: "Atletas",
                column: "Modulo");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Atletas_Dni_Modulo",
                table: "Atletas");

            migrationBuilder.DropIndex(
                name: "IX_Atletas_Modulo",
                table: "Atletas");

            migrationBuilder.DropColumn(
                name: "Modulo",
                table: "Atletas");

            migrationBuilder.CreateIndex(
                name: "IX_Atletas_Dni",
                table: "Atletas",
                column: "Dni",
                unique: true);
        }
    }
}

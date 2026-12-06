using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AccesoDatos.Migraciones
{
    /// <inheritdoc />
    public partial class AgendaEntrenamiento : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AgendasEntrenamiento",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AtletaId = table.Column<int>(type: "integer", nullable: false),
                    DiaSemana = table.Column<byte>(type: "smallint", nullable: true),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: true),
                    EsExclusion = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AgendasEntrenamiento", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AgendasEntrenamiento_Atletas_AtletaId",
                        column: x => x.AtletaId,
                        principalTable: "Atletas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AgendasEntrenamiento_AtletaId",
                table: "AgendasEntrenamiento",
                column: "AtletaId");

            migrationBuilder.CreateIndex(
                name: "IX_AgendasEntrenamiento_AtletaId_DiaSemana",
                table: "AgendasEntrenamiento",
                columns: new[] { "AtletaId", "DiaSemana" },
                unique: true,
                filter: "\"DiaSemana\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AgendasEntrenamiento_AtletaId_Fecha_EsExclusion",
                table: "AgendasEntrenamiento",
                columns: new[] { "AtletaId", "Fecha", "EsExclusion" },
                unique: true,
                filter: "\"Fecha\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AgendasEntrenamiento");
        }
    }
}

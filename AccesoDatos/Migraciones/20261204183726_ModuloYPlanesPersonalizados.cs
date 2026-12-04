using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AccesoDatos.Migraciones
{
    /// <inheritdoc />
    public partial class ModuloYPlanesPersonalizados : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Modulo",
                table: "Usuarios",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateTable(
                name: "EjerciciosCache",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ExternoId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Categoria = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                    Musculos = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Equipamiento = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ImagenUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    FechaCache = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EjerciciosCache", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PlanesPersonalizados",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Nombre = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Notas = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Activo = table.Column<bool>(type: "boolean", nullable: false),
                    CreadoPorUsuarioId = table.Column<int>(type: "integer", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlanesPersonalizados", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlanesPersonalizados_Usuarios_CreadoPorUsuarioId",
                        column: x => x.CreadoPorUsuarioId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PlanesAsignaciones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PlanPersonalizadoId = table.Column<int>(type: "integer", nullable: false),
                    AtletaId = table.Column<int>(type: "integer", nullable: false),
                    FechaAsignacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FechaFin = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Activa = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlanesAsignaciones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlanesAsignaciones_Atletas_AtletaId",
                        column: x => x.AtletaId,
                        principalTable: "Atletas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PlanesAsignaciones_PlanesPersonalizados_PlanPersonalizadoId",
                        column: x => x.PlanPersonalizadoId,
                        principalTable: "PlanesPersonalizados",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PlanesDias",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PlanPersonalizadoId = table.Column<int>(type: "integer", nullable: false),
                    Orden = table.Column<int>(type: "integer", nullable: false),
                    Etiqueta = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlanesDias", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlanesDias_PlanesPersonalizados_PlanPersonalizadoId",
                        column: x => x.PlanPersonalizadoId,
                        principalTable: "PlanesPersonalizados",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PlanesEjercicios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PlanDiaId = table.Column<int>(type: "integer", nullable: false),
                    Orden = table.Column<int>(type: "integer", nullable: false),
                    EjercicioExternoId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Nombre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SeriesObjetivo = table.Column<int>(type: "integer", nullable: false),
                    RepsObjetivo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    DescansoSegundos = table.Column<int>(type: "integer", nullable: true),
                    Notas = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlanesEjercicios", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlanesEjercicios_PlanesDias_PlanDiaId",
                        column: x => x.PlanDiaId,
                        principalTable: "PlanesDias",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RegistrosCarga",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PlanEjercicioId = table.Column<int>(type: "integer", nullable: false),
                    AtletaId = table.Column<int>(type: "integer", nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    Serie = table.Column<int>(type: "integer", nullable: false),
                    Kg = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    Reps = table.Column<int>(type: "integer", nullable: true),
                    FechaRegistro = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegistrosCarga", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RegistrosCarga_Atletas_AtletaId",
                        column: x => x.AtletaId,
                        principalTable: "Atletas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RegistrosCarga_PlanesEjercicios_PlanEjercicioId",
                        column: x => x.PlanEjercicioId,
                        principalTable: "PlanesEjercicios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EjerciciosCache_ExternoId",
                table: "EjerciciosCache",
                column: "ExternoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EjerciciosCache_Nombre",
                table: "EjerciciosCache",
                column: "Nombre");

            migrationBuilder.CreateIndex(
                name: "IX_PlanesAsignaciones_AtletaId_Activa",
                table: "PlanesAsignaciones",
                columns: new[] { "AtletaId", "Activa" });

            migrationBuilder.CreateIndex(
                name: "IX_PlanesAsignaciones_PlanPersonalizadoId",
                table: "PlanesAsignaciones",
                column: "PlanPersonalizadoId");

            migrationBuilder.CreateIndex(
                name: "IX_PlanesDias_PlanPersonalizadoId_Orden",
                table: "PlanesDias",
                columns: new[] { "PlanPersonalizadoId", "Orden" });

            migrationBuilder.CreateIndex(
                name: "IX_PlanesEjercicios_PlanDiaId_Orden",
                table: "PlanesEjercicios",
                columns: new[] { "PlanDiaId", "Orden" });

            migrationBuilder.CreateIndex(
                name: "IX_PlanesPersonalizados_Activo",
                table: "PlanesPersonalizados",
                column: "Activo");

            migrationBuilder.CreateIndex(
                name: "IX_PlanesPersonalizados_CreadoPorUsuarioId",
                table: "PlanesPersonalizados",
                column: "CreadoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_PlanesPersonalizados_FechaCreacion",
                table: "PlanesPersonalizados",
                column: "FechaCreacion");

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosCarga_AtletaId_PlanEjercicioId_Fecha_Serie",
                table: "RegistrosCarga",
                columns: new[] { "AtletaId", "PlanEjercicioId", "Fecha", "Serie" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosCarga_PlanEjercicioId",
                table: "RegistrosCarga",
                column: "PlanEjercicioId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EjerciciosCache");

            migrationBuilder.DropTable(
                name: "PlanesAsignaciones");

            migrationBuilder.DropTable(
                name: "RegistrosCarga");

            migrationBuilder.DropTable(
                name: "PlanesEjercicios");

            migrationBuilder.DropTable(
                name: "PlanesDias");

            migrationBuilder.DropTable(
                name: "PlanesPersonalizados");

            migrationBuilder.DropColumn(
                name: "Modulo",
                table: "Usuarios");
        }
    }
}

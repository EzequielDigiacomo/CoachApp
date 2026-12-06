using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AccesoDatos.Migraciones
{
    /// <inheritdoc />
    public partial class SeriesObjetivoTexto : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                ALTER TABLE "PlanesEjercicios"
                ALTER COLUMN "SeriesObjetivo" TYPE character varying(80)
                USING "SeriesObjetivo"::text;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                ALTER TABLE "PlanesEjercicios"
                ALTER COLUMN "SeriesObjetivo" TYPE integer
                USING CASE
                    WHEN "SeriesObjetivo" ~ '^[0-9]+$' THEN "SeriesObjetivo"::integer
                    ELSE 3
                END;
                """);
        }
    }
}

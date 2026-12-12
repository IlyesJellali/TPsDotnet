using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace AspCoreCinemaTP123.Migrations.Catalog
{
    /// <summary>
    /// Passage de Genre.Id et Movie.GenreId de int (IDENTITY) à Guid, relation 1-N en Restrict,
    /// et suppression des données de départ du TP2 (remplacées par SeedCatalog).
    ///
    /// Migration RETOUCHÉE À LA MAIN : EF Core avait généré des AlterColumn de int vers uniqueidentifier,
    /// que SQL Server refuse (une colonne IDENTITY ne peut pas être modifiée, et int ne se convertit pas en
    /// uniqueidentifier). Les tables étant vidées de leurs données de départ, on supprime puis recrée les colonnes.
    /// </summary>
    public partial class CatalogV2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Movies_Genres_GenreId",
                table: "Movies");

            // Données de départ du TP2 (supprimées du modèle).
            migrationBuilder.DeleteData(table: "Movies", keyColumn: "Id", keyValues: new object[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12 });
            migrationBuilder.DeleteData(table: "Genres", keyColumn: "Id", keyValues: new object[] { 1, 2, 3 });

            // Garde-fou : on ne détruit jamais des films ou des genres ajoutés à la main.
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM [Movies]) OR EXISTS (SELECT 1 FROM [Genres])
    THROW 50001, 'CatalogV2 refusee : Movies ou Genres contient des lignes ajoutees manuellement. Les identifiants int ne peuvent pas devenir des Guid sans perte : videz ou exportez ces lignes puis relancez.', 1;");

            migrationBuilder.DropIndex(
                name: "IX_Movies_GenreId",
                table: "Movies");

            migrationBuilder.DropColumn(
                name: "GenreId",
                table: "Movies");

            migrationBuilder.AddColumn<Guid>(
                name: "GenreId",
                table: "Movies",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: Guid.Empty);

            migrationBuilder.DropPrimaryKey(
                name: "PK_Genres",
                table: "Genres");

            migrationBuilder.DropColumn(
                name: "Id",
                table: "Genres");

            migrationBuilder.AddColumn<Guid>(
                name: "Id",
                table: "Genres",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: Guid.Empty);

            migrationBuilder.AddPrimaryKey(
                name: "PK_Genres",
                table: "Genres",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_Movies_GenreId",
                table: "Movies",
                column: "GenreId");

            migrationBuilder.AddForeignKey(
                name: "FK_Movies_Genres_GenreId",
                table: "Movies",
                column: "GenreId",
                principalTable: "Genres",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Movies_Genres_GenreId",
                table: "Movies");

            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM [Movies]) OR EXISTS (SELECT 1 FROM [Genres])
    THROW 50001, 'Retour arriere refuse : Movies ou Genres contient des lignes (les Guid ne peuvent pas redevenir des int). Videz ces tables puis relancez.', 1;");

            migrationBuilder.DropIndex(
                name: "IX_Movies_GenreId",
                table: "Movies");

            migrationBuilder.DropColumn(
                name: "GenreId",
                table: "Movies");

            migrationBuilder.AddColumn<int>(
                name: "GenreId",
                table: "Movies",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.DropPrimaryKey(
                name: "PK_Genres",
                table: "Genres");

            migrationBuilder.DropColumn(
                name: "Id",
                table: "Genres");

            migrationBuilder.AddColumn<int>(
                name: "Id",
                table: "Genres",
                type: "int",
                nullable: false,
                defaultValue: 0)
                .Annotation("SqlServer:Identity", "1, 1");

            migrationBuilder.AddPrimaryKey(
                name: "PK_Genres",
                table: "Genres",
                column: "Id");

            migrationBuilder.InsertData(
                table: "Genres",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Action" },
                    { 2, "Drame" },
                    { 3, "Comédie" }
                });

            migrationBuilder.InsertData(
                table: "Movies",
                columns: new[] { "Id", "GenreId", "IsAvailable", "Name" },
                values: new object[,]
                {
                    { 1, 1, true, "Spider-Man" },
                    { 2, 1, true, "Doctor Strange" },
                    { 3, 2, true, "Harry Potter à l'école des sorciers" },
                    { 4, 2, true, "Joker" },
                    { 5, 1, true, "Fast & Furious" },
                    { 6, 2, true, "Titanic" },
                    { 7, 3, true, "Shrek" },
                    { 8, 3, true, "Sahbek Rajel" },
                    { 9, 1, true, "Avengers: Endgame" },
                    { 10, 2, true, "Le Roi Lion" },
                    { 11, 3, true, "Jumanji" },
                    { 12, 1, true, "Mission: Impossible" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Movies_GenreId",
                table: "Movies",
                column: "GenreId");

            migrationBuilder.AddForeignKey(
                name: "FK_Movies_Genres_GenreId",
                table: "Movies",
                column: "GenreId",
                principalTable: "Genres",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AspCoreCinemaTP4.Migrations.Rental
{
    /// <inheritdoc />
    public partial class AddReturnedAtToRental : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ReturnedAt",
                schema: "rental",
                table: "Rentals",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReturnedAt",
                schema: "rental",
                table: "Rentals");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ofiador.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCupomReceiptFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Atendente",
                table: "Compras",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CupomToken",
                table: "Compras",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MetodoPagamento",
                table: "Compras",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NomeNoCupom",
                table: "Compras",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PagaNaCompra",
                table: "Compras",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_Compras_CupomToken",
                table: "Compras",
                column: "CupomToken",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Compras_CupomToken",
                table: "Compras");

            migrationBuilder.DropColumn(
                name: "Atendente",
                table: "Compras");

            migrationBuilder.DropColumn(
                name: "CupomToken",
                table: "Compras");

            migrationBuilder.DropColumn(
                name: "MetodoPagamento",
                table: "Compras");

            migrationBuilder.DropColumn(
                name: "NomeNoCupom",
                table: "Compras");

            migrationBuilder.DropColumn(
                name: "PagaNaCompra",
                table: "Compras");
        }
    }
}

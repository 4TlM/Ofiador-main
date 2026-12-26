using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Ofiador.Infrastructure.Data;

#nullable disable

namespace Ofiador.Infrastructure.Migrations
{
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20261225220000_AddOptionalCustomerDataAndPdvReversals")]
    public partial class AddOptionalCustomerDataAndPdvReversals : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Cpf_Cnpj",
                table: "Clientes",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<bool>(
                name: "Cancelada",
                table: "Compras",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "IdCompra",
                table: "Pagamentos",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Pagamentos_IdCompra",
                table: "Pagamentos",
                column: "IdCompra");

            migrationBuilder.AddForeignKey(
                name: "FK_Pagamentos_Compras_IdCompra",
                table: "Pagamentos",
                column: "IdCompra",
                principalTable: "Compras",
                principalColumn: "IdCompra",
                onDelete: ReferentialAction.SetNull);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Pagamentos_Compras_IdCompra",
                table: "Pagamentos");

            migrationBuilder.DropIndex(
                name: "IX_Pagamentos_IdCompra",
                table: "Pagamentos");

            migrationBuilder.DropColumn(
                name: "IdCompra",
                table: "Pagamentos");

            migrationBuilder.DropColumn(
                name: "Cancelada",
                table: "Compras");

            migrationBuilder.AlterColumn<string>(
                name: "Cpf_Cnpj",
                table: "Clientes",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);
        }
    }
}

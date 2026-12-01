using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Way2Pay.Payments.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261201163717_AddPaymentOperationStarts : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "PaymentOperationStarts",
            columns: table => new
            {
                MerchantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                IdempotencyKey = table.Column<byte[]>(type: "varbinary(512)", nullable: false),
                PaymentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Type = table.Column<int>(type: "int", nullable: false),
                Amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                Currency = table.Column<string>(type: "char(3)", unicode: false, nullable: false),
                OperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PaymentOperationStarts", x => new { x.MerchantId, x.IdempotencyKey });
                table.ForeignKey(
                    name: "FK_PaymentOperationStarts_PaymentOperations_OperationId",
                    column: x => x.OperationId,
                    principalTable: "PaymentOperations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_PaymentOperationStarts_OperationId",
            table: "PaymentOperationStarts",
            column: "OperationId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "PaymentOperationStarts");
    }
}

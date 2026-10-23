using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddAnticiposProveedor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AnticiposProveedor",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProveedorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AsientoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaAnticipoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CuentaSalidaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    Moneda = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TipoCambio = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    ImporteGtq = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Referencia = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Metodo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Usuario = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    HuellaSolicitud = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AnticiposProveedor", x => x.Id);
                    table.UniqueConstraint("AK_AnticiposProveedor_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.CheckConstraint("CK_Anticipo_Importe", "[Importe] > 0 AND [ImporteGtq] > 0 AND [TipoCambio] > 0 AND [Moneda] IN ('GTQ','USD') AND ([Moneda] <> 'GTQ' OR [TipoCambio] = 1)");
                    table.ForeignKey(
                        name: "FK_AnticiposProveedor_AsientosContables_AsientoId",
                        column: x => x.AsientoId,
                        principalTable: "AsientosContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AnticiposProveedor_CuentasContables_CuentaAnticipoId",
                        column: x => x.CuentaAnticipoId,
                        principalTable: "CuentasContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AnticiposProveedor_CuentasContables_CuentaSalidaId",
                        column: x => x.CuentaSalidaId,
                        principalTable: "CuentasContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AnticiposProveedor_Proveedores_EmpresaId_ProveedorId",
                        columns: x => new { x.EmpresaId, x.ProveedorId },
                        principalTable: "Proveedores",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AplicacionesAnticipoProveedor",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AnticipoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FacturaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AsientoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    AnticipoConsumidoGtq = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DeudaCanceladaGtq = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DiferenciaGtq = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Usuario = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    HuellaSolicitud = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AplicacionesAnticipoProveedor", x => x.Id);
                    table.UniqueConstraint("AK_AplicacionesAnticipoProveedor_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.CheckConstraint("CK_AplicacionAnticipo_Importe", "[Importe] > 0 AND [AnticipoConsumidoGtq] >= 0 AND [DeudaCanceladaGtq] >= 0");
                    table.ForeignKey(
                        name: "FK_AplicacionesAnticipoProveedor_AnticiposProveedor_EmpresaId_AnticipoId",
                        columns: x => new { x.EmpresaId, x.AnticipoId },
                        principalTable: "AnticiposProveedor",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AplicacionesAnticipoProveedor_AsientosContables_AsientoId",
                        column: x => x.AsientoId,
                        principalTable: "AsientosContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AplicacionesAnticipoProveedor_FacturasCompra_EmpresaId_FacturaId",
                        columns: x => new { x.EmpresaId, x.FacturaId },
                        principalTable: "FacturasCompra",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReversionesAnticipoProveedor",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AnticipoId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AplicacionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AsientoId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    Motivo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Usuario = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    HuellaSolicitud = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReversionesAnticipoProveedor", x => x.Id);
                    table.CheckConstraint("CK_ReversionAnticipo_Destino", "([AnticipoId] IS NOT NULL AND [AplicacionId] IS NULL) OR ([AnticipoId] IS NULL AND [AplicacionId] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_ReversionesAnticipoProveedor_AnticiposProveedor_EmpresaId_AnticipoId",
                        columns: x => new { x.EmpresaId, x.AnticipoId },
                        principalTable: "AnticiposProveedor",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReversionesAnticipoProveedor_AplicacionesAnticipoProveedor_EmpresaId_AplicacionId",
                        columns: x => new { x.EmpresaId, x.AplicacionId },
                        principalTable: "AplicacionesAnticipoProveedor",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReversionesAnticipoProveedor_AsientosContables_AsientoId",
                        column: x => x.AsientoId,
                        principalTable: "AsientosContables",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AnticiposProveedor_AsientoId",
                table: "AnticiposProveedor",
                column: "AsientoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AnticiposProveedor_CuentaAnticipoId",
                table: "AnticiposProveedor",
                column: "CuentaAnticipoId");

            migrationBuilder.CreateIndex(
                name: "IX_AnticiposProveedor_CuentaSalidaId",
                table: "AnticiposProveedor",
                column: "CuentaSalidaId");

            migrationBuilder.CreateIndex(
                name: "IX_AnticiposProveedor_EmpresaId_CuentaSalidaId_Referencia",
                table: "AnticiposProveedor",
                columns: new[] { "EmpresaId", "CuentaSalidaId", "Referencia" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AnticiposProveedor_EmpresaId_ProveedorId_Moneda_Fecha",
                table: "AnticiposProveedor",
                columns: new[] { "EmpresaId", "ProveedorId", "Moneda", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_AnticiposProveedor_EmpresaId_SolicitudId",
                table: "AnticiposProveedor",
                columns: new[] { "EmpresaId", "SolicitudId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AplicacionesAnticipoProveedor_AsientoId",
                table: "AplicacionesAnticipoProveedor",
                column: "AsientoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AplicacionesAnticipoProveedor_EmpresaId_AnticipoId",
                table: "AplicacionesAnticipoProveedor",
                columns: new[] { "EmpresaId", "AnticipoId" });

            migrationBuilder.CreateIndex(
                name: "IX_AplicacionesAnticipoProveedor_EmpresaId_FacturaId_Fecha",
                table: "AplicacionesAnticipoProveedor",
                columns: new[] { "EmpresaId", "FacturaId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_AplicacionesAnticipoProveedor_EmpresaId_SolicitudId",
                table: "AplicacionesAnticipoProveedor",
                columns: new[] { "EmpresaId", "SolicitudId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReversionesAnticipoProveedor_AnticipoId",
                table: "ReversionesAnticipoProveedor",
                column: "AnticipoId",
                unique: true,
                filter: "[AnticipoId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ReversionesAnticipoProveedor_AplicacionId",
                table: "ReversionesAnticipoProveedor",
                column: "AplicacionId",
                unique: true,
                filter: "[AplicacionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ReversionesAnticipoProveedor_AsientoId",
                table: "ReversionesAnticipoProveedor",
                column: "AsientoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReversionesAnticipoProveedor_EmpresaId_AnticipoId",
                table: "ReversionesAnticipoProveedor",
                columns: new[] { "EmpresaId", "AnticipoId" });

            migrationBuilder.CreateIndex(
                name: "IX_ReversionesAnticipoProveedor_EmpresaId_AplicacionId",
                table: "ReversionesAnticipoProveedor",
                columns: new[] { "EmpresaId", "AplicacionId" });

            migrationBuilder.CreateIndex(
                name: "IX_ReversionesAnticipoProveedor_EmpresaId_SolicitudId",
                table: "ReversionesAnticipoProveedor",
                columns: new[] { "EmpresaId", "SolicitudId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReversionesAnticipoProveedor");

            migrationBuilder.DropTable(
                name: "AplicacionesAnticipoProveedor");

            migrationBuilder.DropTable(
                name: "AnticiposProveedor");
        }
    }
}

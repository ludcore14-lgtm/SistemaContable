using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SistemaContable.Api.Migrations
{
    /// <inheritdoc />
    public partial class ChatYPropietario : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "EsPropietario",
                table: "Usuarios",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "ChatConversaciones",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Tipo = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    ParticipanteAId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ParticipanteBId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LeidoA = table.Column<long>(type: "bigint", nullable: false),
                    LeidoB = table.Column<long>(type: "bigint", nullable: false),
                    LeidoSoporte = table.Column<long>(type: "bigint", nullable: false),
                    CreadaUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChatConversaciones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ChatConversaciones_Empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "Empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ChatConversaciones_Usuarios_ParticipanteAId",
                        column: x => x.ParticipanteAId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ChatConversaciones_Usuarios_ParticipanteBId",
                        column: x => x.ParticipanteBId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ChatMensajes",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ConversacionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmisorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SolicitudId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Texto = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    EsSoporte = table.Column<bool>(type: "bit", nullable: false),
                    CreadoUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChatMensajes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ChatMensajes_ChatConversaciones_ConversacionId",
                        column: x => x.ConversacionId,
                        principalTable: "ChatConversaciones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ChatMensajes_Usuarios_EmisorId",
                        column: x => x.EmisorId,
                        principalTable: "Usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ChatConversaciones_EmpresaId_Tipo_ParticipanteAId_ParticipanteBId",
                table: "ChatConversaciones",
                columns: new[] { "EmpresaId", "Tipo", "ParticipanteAId", "ParticipanteBId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChatConversaciones_ParticipanteAId",
                table: "ChatConversaciones",
                column: "ParticipanteAId");

            migrationBuilder.CreateIndex(
                name: "IX_ChatConversaciones_ParticipanteBId",
                table: "ChatConversaciones",
                column: "ParticipanteBId");

            migrationBuilder.CreateIndex(
                name: "IX_ChatMensajes_ConversacionId_EmisorId_SolicitudId",
                table: "ChatMensajes",
                columns: new[] { "ConversacionId", "EmisorId", "SolicitudId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChatMensajes_ConversacionId_Id",
                table: "ChatMensajes",
                columns: new[] { "ConversacionId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_ChatMensajes_EmisorId_CreadoUtc",
                table: "ChatMensajes",
                columns: new[] { "EmisorId", "CreadoUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ChatMensajes");

            migrationBuilder.DropTable(
                name: "ChatConversaciones");

            migrationBuilder.DropColumn(
                name: "EsPropietario",
                table: "Usuarios");
        }
    }
}

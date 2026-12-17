using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DevFlow.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProjetosOrigemAtual : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Origem (Email/Teams/Chamado) no lugar de "TeveChamado", e o card atual.
            migrationBuilder.AddColumn<string>(
                name: "Origem",
                table: "Cards",
                type: "TEXT",
                maxLength: 20,
                nullable: false,
                defaultValue: "Nenhuma");

            migrationBuilder.AddColumn<string>(
                name: "SolicitanteEmail",
                table: "Cards",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SolicitanteNome",
                table: "Cards",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Atual",
                table: "Cards",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("UPDATE Cards SET Origem = 'Chamado' WHERE TeveChamado = 1;");

            migrationBuilder.DropColumn(
                name: "TeveChamado",
                table: "Cards");

            // 2. Módulos viram Projetos: cria as tabelas novas, copia os dados e apaga as antigas.
            migrationBuilder.CreateTable(
                name: "Projetos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Nome = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Ordem = table.Column<int>(type: "INTEGER", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "TEXT", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "TEXT", nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    RowVersion = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Projetos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CardProjetos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    CardId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProjetoId = table.Column<Guid>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "TEXT", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "TEXT", nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    RowVersion = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CardProjetos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CardProjetos_Cards_CardId",
                        column: x => x.CardId,
                        principalTable: "Cards",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CardProjetos_Projetos_ProjetoId",
                        column: x => x.ProjetoId,
                        principalTable: "Projetos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.Sql("INSERT INTO Projetos (Id, Nome, Ordem, IsActive, CreatedAt, UpdatedAt, CreatedByUserId, UpdatedByUserId, IsDeleted, RowVersion) SELECT Id, Nome, Ordem, IsActive, CreatedAt, UpdatedAt, CreatedByUserId, UpdatedByUserId, IsDeleted, RowVersion FROM Modulos;");
            migrationBuilder.Sql("INSERT INTO CardProjetos (Id, CardId, ProjetoId, CreatedAt, UpdatedAt, CreatedByUserId, UpdatedByUserId, IsDeleted, RowVersion) SELECT Id, CardId, ModuloId, CreatedAt, UpdatedAt, CreatedByUserId, UpdatedByUserId, IsDeleted, RowVersion FROM CardModulos;");

            migrationBuilder.DropTable(
                name: "CardModulos");

            migrationBuilder.DropTable(
                name: "Modulos");

            migrationBuilder.CreateIndex(
                name: "IX_CardProjetos_CardId_ProjetoId",
                table: "CardProjetos",
                columns: new[] { "CardId", "ProjetoId" });

            migrationBuilder.CreateIndex(
                name: "IX_CardProjetos_ProjetoId",
                table: "CardProjetos",
                column: "ProjetoId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Modulos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "TEXT", nullable: true),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    Nome = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Ordem = table.Column<int>(type: "INTEGER", nullable: false),
                    RowVersion = table.Column<Guid>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Modulos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CardModulos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ModuloId = table.Column<Guid>(type: "TEXT", nullable: false),
                    CardId = table.Column<Guid>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "TEXT", nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    RowVersion = table.Column<Guid>(type: "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedByUserId = table.Column<Guid>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CardModulos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CardModulos_Cards_CardId",
                        column: x => x.CardId,
                        principalTable: "Cards",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CardModulos_Modulos_ModuloId",
                        column: x => x.ModuloId,
                        principalTable: "Modulos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.Sql("INSERT INTO Modulos (Id, Nome, Ordem, IsActive, CreatedAt, UpdatedAt, CreatedByUserId, UpdatedByUserId, IsDeleted, RowVersion) SELECT Id, Nome, Ordem, IsActive, CreatedAt, UpdatedAt, CreatedByUserId, UpdatedByUserId, IsDeleted, RowVersion FROM Projetos;");
            migrationBuilder.Sql("INSERT INTO CardModulos (Id, CardId, ModuloId, CreatedAt, UpdatedAt, CreatedByUserId, UpdatedByUserId, IsDeleted, RowVersion) SELECT Id, CardId, ProjetoId, CreatedAt, UpdatedAt, CreatedByUserId, UpdatedByUserId, IsDeleted, RowVersion FROM CardProjetos;");

            migrationBuilder.DropTable(
                name: "CardProjetos");

            migrationBuilder.DropTable(
                name: "Projetos");

            migrationBuilder.CreateIndex(
                name: "IX_CardModulos_CardId_ModuloId",
                table: "CardModulos",
                columns: new[] { "CardId", "ModuloId" });

            migrationBuilder.CreateIndex(
                name: "IX_CardModulos_ModuloId",
                table: "CardModulos",
                column: "ModuloId");

            migrationBuilder.AddColumn<bool>(
                name: "TeveChamado",
                table: "Cards",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("UPDATE Cards SET TeveChamado = 1 WHERE Origem = 'Chamado';");

            migrationBuilder.DropColumn(
                name: "Origem",
                table: "Cards");

            migrationBuilder.DropColumn(
                name: "SolicitanteEmail",
                table: "Cards");

            migrationBuilder.DropColumn(
                name: "SolicitanteNome",
                table: "Cards");

            migrationBuilder.DropColumn(
                name: "Atual",
                table: "Cards");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Oel.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddPhotoAssets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PhotoId",
                table: "Beers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PhotoId",
                table: "BeerLogs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PhotoJobs",
                columns: table => new
                {
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    LastSuccessfulRun = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhotoJobs", x => x.Name);
                });

            migrationBuilder.CreateTable(
                name: "Photos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UploadedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Photos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PhotoVariants",
                columns: table => new
                {
                    PhotoAssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Size = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Bytes = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Width = table.Column<int>(type: "int", nullable: false),
                    Height = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhotoVariants", x => new { x.PhotoAssetId, x.Size });
                    table.ForeignKey(
                        name: "FK_PhotoVariants_Photos_PhotoAssetId",
                        column: x => x.PhotoAssetId,
                        principalTable: "Photos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Beers_PhotoId",
                table: "Beers",
                column: "PhotoId");

            migrationBuilder.CreateIndex(
                name: "IX_BeerLogs_PhotoId",
                table: "BeerLogs",
                column: "PhotoId");

            migrationBuilder.CreateIndex(
                name: "IX_Photos_UploadedAt",
                table: "Photos",
                column: "UploadedAt");

            migrationBuilder.AddForeignKey(
                name: "FK_BeerLogs_Photos_PhotoId",
                table: "BeerLogs",
                column: "PhotoId",
                principalTable: "Photos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Beers_Photos_PhotoId",
                table: "Beers",
                column: "PhotoId",
                principalTable: "Photos",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BeerLogs_Photos_PhotoId",
                table: "BeerLogs");

            migrationBuilder.DropForeignKey(
                name: "FK_Beers_Photos_PhotoId",
                table: "Beers");

            migrationBuilder.DropTable(
                name: "PhotoJobs");

            migrationBuilder.DropTable(
                name: "PhotoVariants");

            migrationBuilder.DropTable(
                name: "Photos");

            migrationBuilder.DropIndex(
                name: "IX_Beers_PhotoId",
                table: "Beers");

            migrationBuilder.DropIndex(
                name: "IX_BeerLogs_PhotoId",
                table: "BeerLogs");

            migrationBuilder.DropColumn(
                name: "PhotoId",
                table: "Beers");

            migrationBuilder.DropColumn(
                name: "PhotoId",
                table: "BeerLogs");
        }
    }
}

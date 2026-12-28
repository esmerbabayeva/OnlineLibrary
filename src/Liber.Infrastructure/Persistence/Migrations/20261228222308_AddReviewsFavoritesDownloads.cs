using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Liber.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddReviewsFavoritesDownloads : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BookDownloads",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BookId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FirstDownloadedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastDownloadedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookDownloads", x => new { x.UserId, x.BookId });
                    table.ForeignKey(
                        name: "FK_BookDownloads_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BookDownloads_Books_BookId",
                        column: x => x.BookId,
                        principalTable: "Books",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BookStats",
                columns: table => new
                {
                    BookId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RatingCount = table.Column<int>(type: "int", nullable: false),
                    RatingSum = table.Column<int>(type: "int", nullable: false),
                    DownloadCount = table.Column<int>(type: "int", nullable: false),
                    RatingAverage = table.Column<decimal>(type: "decimal(3,2)", precision: 3, scale: 2, nullable: false, computedColumnSql: "CONVERT(decimal(3,2), CASE WHEN [RatingCount] = 0 THEN 0 ELSE CONVERT(decimal(18,4), [RatingSum]) / [RatingCount] END)", stored: true),
                    RatingScore = table.Column<decimal>(type: "decimal(6,4)", precision: 6, scale: 4, nullable: false, computedColumnSql: "CONVERT(decimal(6,4), (17.5 + [RatingSum]) / (5 + [RatingCount]))", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookStats", x => x.BookId);
                    table.ForeignKey(
                        name: "FK_BookStats_Books_BookId",
                        column: x => x.BookId,
                        principalTable: "Books",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Favorites",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BookId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Favorites", x => new { x.UserId, x.BookId });
                    table.ForeignKey(
                        name: "FK_Favorites_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Favorites_Books_BookId",
                        column: x => x.BookId,
                        principalTable: "Books",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Reviews",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BookId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Rating = table.Column<byte>(type: "tinyint", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    IsHidden = table.Column<bool>(type: "bit", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Reviews", x => x.Id);
                    table.CheckConstraint("CK_Reviews_Rating", "[Rating] BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_Reviews_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Reviews_Books_BookId",
                        column: x => x.BookId,
                        principalTable: "Books",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BookDownloads_BookId",
                table: "BookDownloads",
                column: "BookId");

            migrationBuilder.CreateIndex(
                name: "IX_BookDownloads_FirstDownloadedUtc",
                table: "BookDownloads",
                column: "FirstDownloadedUtc");

            migrationBuilder.CreateIndex(
                name: "IX_BookStats_DownloadCount",
                table: "BookStats",
                column: "DownloadCount");

            migrationBuilder.CreateIndex(
                name: "IX_BookStats_RatingScore",
                table: "BookStats",
                column: "RatingScore");

            migrationBuilder.CreateIndex(
                name: "IX_Favorites_BookId",
                table: "Favorites",
                column: "BookId");

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_BookId_UserId",
                table: "Reviews",
                columns: new[] { "BookId", "UserId" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_CreatedUtc",
                table: "Reviews",
                column: "CreatedUtc");

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_UserId",
                table: "Reviews",
                column: "UserId");

            migrationBuilder.Sql("""
                INSERT INTO BookStats (BookId, RatingCount, RatingSum, DownloadCount)
                SELECT Id, RatingCount, ROUND(RatingAverage * RatingCount, 0), DownloadCount FROM Books
                """);

            migrationBuilder.DropIndex(
                name: "IX_Books_DownloadCount",
                table: "Books");

            migrationBuilder.DropIndex(
                name: "IX_Books_RatingScore",
                table: "Books");

            migrationBuilder.DropColumn(
                name: "DownloadCount",
                table: "Books");

            migrationBuilder.DropColumn(
                name: "RatingAverage",
                table: "Books");

            migrationBuilder.DropColumn(
                name: "RatingCount",
                table: "Books");

            migrationBuilder.DropColumn(
                name: "RatingScore",
                table: "Books");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DownloadCount",
                table: "Books",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "RatingAverage",
                table: "Books",
                type: "decimal(3,2)",
                precision: 3,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "RatingCount",
                table: "Books",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "RatingScore",
                table: "Books",
                type: "decimal(6,4)",
                precision: 6,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.Sql("""
                UPDATE b SET DownloadCount = s.DownloadCount, RatingCount = s.RatingCount, RatingAverage = s.RatingAverage, RatingScore = s.RatingScore
                FROM Books b JOIN BookStats s ON s.BookId = b.Id
                """);

            migrationBuilder.DropTable(
                name: "BookDownloads");

            migrationBuilder.DropTable(
                name: "BookStats");

            migrationBuilder.DropTable(
                name: "Favorites");

            migrationBuilder.DropTable(
                name: "Reviews");

            migrationBuilder.CreateIndex(
                name: "IX_Books_DownloadCount",
                table: "Books",
                column: "DownloadCount");

            migrationBuilder.CreateIndex(
                name: "IX_Books_RatingScore",
                table: "Books",
                column: "RatingScore");
        }
    }
}

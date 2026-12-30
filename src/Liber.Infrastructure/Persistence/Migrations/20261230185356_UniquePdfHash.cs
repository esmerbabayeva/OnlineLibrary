using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Liber.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UniquePdfHash : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Books_PdfSha256",
                table: "Books",
                column: "PdfSha256",
                unique: true,
                filter: "[IsDeleted] = 0 AND [Status] <> 3");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Books_PdfSha256",
                table: "Books");
        }
    }
}

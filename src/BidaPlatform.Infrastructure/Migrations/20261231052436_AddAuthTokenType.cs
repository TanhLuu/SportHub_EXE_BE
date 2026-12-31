using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BidaPlatform.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAuthTokenType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Tokens are stored as SHA-256 hashes from now on, so the old plain-text rows
            // can never match again. Everyone signs in once more.
            migrationBuilder.Sql("DELETE FROM auth_token;");

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "venues",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "Pending",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50);

            migrationBuilder.AddColumn<string>(
                name: "Type",
                table: "auth_token",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Refresh");

            migrationBuilder.CreateIndex(
                name: "IX_auth_token_RefreshToken",
                table: "auth_token",
                column: "RefreshToken");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_auth_token_RefreshToken",
                table: "auth_token");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "auth_token");

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "venues",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldDefaultValue: "Pending");
        }
    }
}

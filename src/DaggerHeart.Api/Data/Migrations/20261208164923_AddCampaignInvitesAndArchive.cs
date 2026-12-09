using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DaggerHeart.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCampaignInvitesAndArchive : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ArchivedAt",
                table: "Campaigns",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InviteCode",
                table: "Campaigns",
                type: "TEXT",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "Campaigns",
                type: "TEXT",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            // Give existing campaigns distinct invite codes and a sensible UpdatedAt before the unique index.
            // hex(randomblob(5)) yields 10 uppercase hex characters, which match the normalized code format.
            migrationBuilder.Sql("UPDATE Campaigns SET InviteCode = hex(randomblob(5)), UpdatedAt = CreatedAt;");

            migrationBuilder.CreateIndex(
                name: "IX_Campaigns_InviteCode",
                table: "Campaigns",
                column: "InviteCode",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Campaigns_InviteCode",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "ArchivedAt",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "InviteCode",
                table: "Campaigns");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "Campaigns");
        }
    }
}

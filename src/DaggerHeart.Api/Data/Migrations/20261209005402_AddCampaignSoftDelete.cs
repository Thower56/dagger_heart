using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DaggerHeart.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCampaignSoftDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt",
                table: "Campaigns",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "Campaigns");
        }
    }
}

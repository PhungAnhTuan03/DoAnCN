using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebTimViecThongMinh.Data.Migrations
{
    /// <inheritdoc />
    public partial class HiringWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "InterviewAt",
                table: "apply_Jobs",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Stage",
                table: "apply_Jobs",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "HiringNotices",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Recipient = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ApplicationId = table.Column<int>(type: "int", nullable: false),
                    Stage = table.Column<int>(type: "int", nullable: true),
                    Message = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsRead = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HiringNotices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HiringNotices_apply_Jobs_ApplicationId",
                        column: x => x.ApplicationId,
                        principalTable: "apply_Jobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HiringNotices_ApplicationId",
                table: "HiringNotices",
                column: "ApplicationId");

            migrationBuilder.CreateIndex(
                name: "IX_HiringNotices_Recipient_Id",
                table: "HiringNotices",
                columns: new[] { "Recipient", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HiringNotices");

            migrationBuilder.DropColumn(
                name: "InterviewAt",
                table: "apply_Jobs");

            migrationBuilder.DropColumn(
                name: "Stage",
                table: "apply_Jobs");
        }
    }
}

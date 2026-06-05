using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using WebTimViecThongMinh.Data;

#nullable disable

namespace WebTimViecThongMinh.Migrations
{
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20260605160000_AddSavedJobs")]
    public partial class AddSavedJobs : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "saved_Jobs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ApplicationUserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    PostJobId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_saved_Jobs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_saved_Jobs_AspNetUsers_ApplicationUserId",
                        column: x => x.ApplicationUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_saved_Jobs_post_Jobs_PostJobId",
                        column: x => x.PostJobId,
                        principalTable: "post_Jobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_saved_Jobs_ApplicationUserId_PostJobId",
                table: "saved_Jobs",
                columns: new[] { "ApplicationUserId", "PostJobId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_saved_Jobs_PostJobId",
                table: "saved_Jobs",
                column: "PostJobId");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "saved_Jobs");
        }
    }
}

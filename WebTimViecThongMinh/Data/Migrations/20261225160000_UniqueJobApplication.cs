using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace WebTimViecThongMinh.Data.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261225160000_UniqueJobApplication")]
public class UniqueJobApplication : Migration
{
    private const string IndexName = "IX_apply_Jobs_applicationUserId_post_JobId";

    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.CreateIndex(IndexName, "apply_Jobs", new[] { "applicationUserId", "post_JobId" },
            unique: true, filter: "[applicationUserId] IS NOT NULL");

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropIndex(IndexName, "apply_Jobs");
}

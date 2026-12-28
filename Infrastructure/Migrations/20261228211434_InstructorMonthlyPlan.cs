using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MuzikKursu.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InstructorMonthlyPlan : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "InstructorMonths",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    InstructorId = table.Column<int>(type: "INTEGER", nullable: false),
                    Month = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    PlannedLessons = table.Column<int>(type: "INTEGER", nullable: false),
                    CompletedLessons = table.Column<int>(type: "INTEGER", nullable: false),
                    RateCents = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstructorMonths", x => x.Id);
                    table.CheckConstraint("CK_InstructorMonth_Count", "PlannedLessons >= 0 AND PlannedLessons <= 1000 AND CompletedLessons >= 0 AND CompletedLessons <= PlannedLessons");
                    table.CheckConstraint("CK_InstructorMonth_Rate", "RateCents >= 0");
                    table.ForeignKey(
                        name: "FK_InstructorMonths_Instructors_InstructorId",
                        column: x => x.InstructorId,
                        principalTable: "Instructors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InstructorMonths_InstructorId_Month",
                table: "InstructorMonths",
                columns: new[] { "InstructorId", "Month" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InstructorMonths");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndustrialPlanGenerator.Data.Postgres.Migrations
{
    /// <inheritdoc />
    public partial class AddPlanAssignmentSoftDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "IsDeleted",
                table: "plan_assignments",
                newName: "is_deleted");

            migrationBuilder.AlterColumn<bool>(
                name: "is_deleted",
                table: "plan_assignments",
                type: "boolean",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "boolean");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "is_deleted",
                table: "plan_assignments",
                newName: "IsDeleted");

            migrationBuilder.AlterColumn<bool>(
                name: "IsDeleted",
                table: "plan_assignments",
                type: "boolean",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldDefaultValue: false);
        }
    }
}

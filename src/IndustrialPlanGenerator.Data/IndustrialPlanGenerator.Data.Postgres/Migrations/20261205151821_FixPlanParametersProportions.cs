using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndustrialPlanGenerator.Data.Postgres.Migrations
{
    /// <inheritdoc />
    public partial class FixPlanParametersProportions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_plan_parameters_corrective_proportion",
                table: "plan_parameters");

            migrationBuilder.DropCheckConstraint(
                name: "ck_plan_parameters_predictive_proportion",
                table: "plan_parameters");

            migrationBuilder.DropCheckConstraint(
                name: "ck_plan_parameters_preventive_proportion",
                table: "plan_parameters");

            migrationBuilder.DropCheckConstraint(
                name: "ck_plan_parameters_system_coverage",
                table: "plan_parameters");

            migrationBuilder.AlterColumn<double>(
                name: "system_coverage",
                table: "plan_parameters",
                type: "numeric(5,4)",
                nullable: false,
                oldClrType: typeof(double),
                oldType: "numeric(5,2)");

            migrationBuilder.AlterColumn<double>(
                name: "preventive_proportion",
                table: "plan_parameters",
                type: "numeric(5,4)",
                nullable: false,
                oldClrType: typeof(double),
                oldType: "numeric(5,2)");

            migrationBuilder.AlterColumn<double>(
                name: "predictive_proportion",
                table: "plan_parameters",
                type: "numeric(5,4)",
                nullable: false,
                oldClrType: typeof(double),
                oldType: "numeric(5,2)");

            migrationBuilder.AlterColumn<double>(
                name: "corrective_proportion",
                table: "plan_parameters",
                type: "numeric(5,4)",
                nullable: false,
                oldClrType: typeof(double),
                oldType: "numeric(5,2)");

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "plan_assignments",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddCheckConstraint(
                name: "ck_plan_parameters_corrective_proportion",
                table: "plan_parameters",
                sql: "corrective_proportion >= 0 AND corrective_proportion <= 1");

            migrationBuilder.AddCheckConstraint(
                name: "ck_plan_parameters_predictive_proportion",
                table: "plan_parameters",
                sql: "predictive_proportion >= 0 AND predictive_proportion <= 1");

            migrationBuilder.AddCheckConstraint(
                name: "ck_plan_parameters_preventive_proportion",
                table: "plan_parameters",
                sql: "preventive_proportion >= 0 AND preventive_proportion <= 1");

            migrationBuilder.AddCheckConstraint(
                name: "ck_plan_parameters_system_coverage",
                table: "plan_parameters",
                sql: "system_coverage >= 0 AND system_coverage <= 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_plan_parameters_corrective_proportion",
                table: "plan_parameters");

            migrationBuilder.DropCheckConstraint(
                name: "ck_plan_parameters_predictive_proportion",
                table: "plan_parameters");

            migrationBuilder.DropCheckConstraint(
                name: "ck_plan_parameters_preventive_proportion",
                table: "plan_parameters");

            migrationBuilder.DropCheckConstraint(
                name: "ck_plan_parameters_system_coverage",
                table: "plan_parameters");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "plan_assignments");

            migrationBuilder.AlterColumn<double>(
                name: "system_coverage",
                table: "plan_parameters",
                type: "numeric(5,2)",
                nullable: false,
                oldClrType: typeof(double),
                oldType: "numeric(5,4)");

            migrationBuilder.AlterColumn<double>(
                name: "preventive_proportion",
                table: "plan_parameters",
                type: "numeric(5,2)",
                nullable: false,
                oldClrType: typeof(double),
                oldType: "numeric(5,4)");

            migrationBuilder.AlterColumn<double>(
                name: "predictive_proportion",
                table: "plan_parameters",
                type: "numeric(5,2)",
                nullable: false,
                oldClrType: typeof(double),
                oldType: "numeric(5,4)");

            migrationBuilder.AlterColumn<double>(
                name: "corrective_proportion",
                table: "plan_parameters",
                type: "numeric(5,2)",
                nullable: false,
                oldClrType: typeof(double),
                oldType: "numeric(5,4)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_plan_parameters_corrective_proportion",
                table: "plan_parameters",
                sql: "corrective_proportion >= 0 AND corrective_proportion <= 100");

            migrationBuilder.AddCheckConstraint(
                name: "ck_plan_parameters_predictive_proportion",
                table: "plan_parameters",
                sql: "predictive_proportion >= 0 AND predictive_proportion <= 100");

            migrationBuilder.AddCheckConstraint(
                name: "ck_plan_parameters_preventive_proportion",
                table: "plan_parameters",
                sql: "preventive_proportion >= 0 AND preventive_proportion <= 100");

            migrationBuilder.AddCheckConstraint(
                name: "ck_plan_parameters_system_coverage",
                table: "plan_parameters",
                sql: "system_coverage >= 0 AND system_coverage <= 100");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EmployeeLeaveManagement.Repository.Migrations
{
    /// <inheritdoc />
    public partial class AddYearToEmployeeVacationBalance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EmployeeVacationBalances_EmployeeId_VacationTypeId",
                table: "EmployeeVacationBalances");

            migrationBuilder.AddColumn<int>(
                name: "Year",
                table: "EmployeeVacationBalances",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeVacationBalances_EmployeeId_VacationTypeId_Year",
                table: "EmployeeVacationBalances",
                columns: new[] { "EmployeeId", "VacationTypeId", "Year" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EmployeeVacationBalances_EmployeeId_VacationTypeId_Year",
                table: "EmployeeVacationBalances");

            migrationBuilder.DropColumn(
                name: "Year",
                table: "EmployeeVacationBalances");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeVacationBalances_EmployeeId_VacationTypeId",
                table: "EmployeeVacationBalances",
                columns: new[] { "EmployeeId", "VacationTypeId" },
                unique: true);
        }
    }
}

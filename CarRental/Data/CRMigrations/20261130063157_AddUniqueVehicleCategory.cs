using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CarRental.Data.CRMigrations
{
    /// <inheritdoc />
    public partial class AddUniqueVehicleCategory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Vehicles_VehicleCategory_VehicleCategoryID",
                table: "Vehicles");

            migrationBuilder.DropPrimaryKey(
                name: "PK_VehicleCategory",
                table: "VehicleCategory");

            migrationBuilder.RenameTable(
                name: "VehicleCategory",
                newName: "VehicleCategories");

            migrationBuilder.AddPrimaryKey(
                name: "PK_VehicleCategories",
                table: "VehicleCategories",
                column: "ID");

            migrationBuilder.CreateIndex(
                name: "IX_VehicleCategories_Name",
                table: "VehicleCategories",
                column: "Name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Vehicles_VehicleCategories_VehicleCategoryID",
                table: "Vehicles",
                column: "VehicleCategoryID",
                principalTable: "VehicleCategories",
                principalColumn: "ID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Vehicles_VehicleCategories_VehicleCategoryID",
                table: "Vehicles");

            migrationBuilder.DropPrimaryKey(
                name: "PK_VehicleCategories",
                table: "VehicleCategories");

            migrationBuilder.DropIndex(
                name: "IX_VehicleCategories_Name",
                table: "VehicleCategories");

            migrationBuilder.RenameTable(
                name: "VehicleCategories",
                newName: "VehicleCategory");

            migrationBuilder.AddPrimaryKey(
                name: "PK_VehicleCategory",
                table: "VehicleCategory",
                column: "ID");

            migrationBuilder.AddForeignKey(
                name: "FK_Vehicles_VehicleCategory_VehicleCategoryID",
                table: "Vehicles",
                column: "VehicleCategoryID",
                principalTable: "VehicleCategory",
                principalColumn: "ID");
        }
    }
}

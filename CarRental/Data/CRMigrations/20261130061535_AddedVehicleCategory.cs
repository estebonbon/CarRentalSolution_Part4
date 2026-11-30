using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CarRental.Data.CRMigrations
{
    /// <inheritdoc />
    public partial class AddedVehicleCategory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "VehicleCategoryID",
                table: "Vehicles",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "VehicleCategory",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VehicleCategory", x => x.ID);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Vehicles_VehicleCategoryID",
                table: "Vehicles",
                column: "VehicleCategoryID");

            migrationBuilder.AddForeignKey(
                name: "FK_Vehicles_VehicleCategory_VehicleCategoryID",
                table: "Vehicles",
                column: "VehicleCategoryID",
                principalTable: "VehicleCategory",
                principalColumn: "ID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Vehicles_VehicleCategory_VehicleCategoryID",
                table: "Vehicles");

            migrationBuilder.DropTable(
                name: "VehicleCategory");

            migrationBuilder.DropIndex(
                name: "IX_Vehicles_VehicleCategoryID",
                table: "Vehicles");

            migrationBuilder.DropColumn(
                name: "VehicleCategoryID",
                table: "Vehicles");
        }
    }
}

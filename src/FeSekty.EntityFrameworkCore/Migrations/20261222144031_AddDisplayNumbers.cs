using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FeSekty.Migrations
{
    /// <inheritdoc />
    public partial class AddDisplayNumbers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence<int>(
                name: "AppComplaintNumbers",
                startValue: 101L);

            migrationBuilder.CreateSequence<int>(
                name: "AppRideNumbers",
                startValue: 1001L);

            migrationBuilder.CreateSequence<int>(
                name: "AppRideRequestNumbers",
                startValue: 1001L);

            migrationBuilder.AddColumn<int>(
                name: "Number",
                table: "AppRides",
                type: "int",
                nullable: false,
                defaultValueSql: "NEXT VALUE FOR [AppRideNumbers]");

            migrationBuilder.AddColumn<int>(
                name: "Number",
                table: "AppRideJoinRequests",
                type: "int",
                nullable: false,
                defaultValueSql: "NEXT VALUE FOR [AppRideRequestNumbers]");

            migrationBuilder.AddColumn<int>(
                name: "Number",
                table: "AppComplaints",
                type: "int",
                nullable: false,
                defaultValueSql: "NEXT VALUE FOR [AppComplaintNumbers]");

            // Existing rows get their numbers in the order they were created.
            NumberByCreationTime(migrationBuilder, "AppRides", 1000);
            NumberByCreationTime(migrationBuilder, "AppRideJoinRequests", 1000);
            NumberByCreationTime(migrationBuilder, "AppComplaints", 100);
        }

        private static void NumberByCreationTime(MigrationBuilder migrationBuilder, string table, int offset)
        {
            migrationBuilder.Sql($@"
;WITH Ordered AS (
    SELECT [Number], ROW_NUMBER() OVER (ORDER BY [CreationTime], [Id]) AS RowNumber FROM [{table}]
)
UPDATE Ordered SET [Number] = RowNumber + {offset};");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Number",
                table: "AppRides");

            migrationBuilder.DropColumn(
                name: "Number",
                table: "AppRideJoinRequests");

            migrationBuilder.DropColumn(
                name: "Number",
                table: "AppComplaints");

            migrationBuilder.DropSequence(
                name: "AppComplaintNumbers");

            migrationBuilder.DropSequence(
                name: "AppRideNumbers");

            migrationBuilder.DropSequence(
                name: "AppRideRequestNumbers");
        }
    }
}

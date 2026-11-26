using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MediCare.Data.Migrations
{
    /// <inheritdoc />
    public partial class RepairDoctorAvailabilityDefaults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE [Doctors] SET [AvailableDays] = N'Sunday,Monday,Tuesday,Wednesday,Thursday' WHERE [AvailableDays] IS NULL OR LTRIM(RTRIM([AvailableDays])) = N'';");
            migrationBuilder.Sql("UPDATE [Doctors] SET [StartTime] = '09:00:00' WHERE [StartTime] = '00:00:00';");
            migrationBuilder.Sql("UPDATE [Doctors] SET [EndTime] = '17:00:00' WHERE [EndTime] = '00:00:00';");

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "admin-uid",
                columns: new[] { "ConcurrencyStamp", "SecurityStamp" },
                values: new object[] { "30458906-9aab-44c7-9866-d623fe06d851", "89e5d5ff-5634-41cc-b23d-a9fe852e729a" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE [Doctors] SET [AvailableDays] = N'';");
            migrationBuilder.Sql("UPDATE [Doctors] SET [StartTime] = '00:00:00' WHERE [StartTime] = '09:00:00';");
            migrationBuilder.Sql("UPDATE [Doctors] SET [EndTime] = '00:00:00' WHERE [EndTime] = '17:00:00';");

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "admin-uid",
                columns: new[] { "ConcurrencyStamp", "SecurityStamp" },
                values: new object[] { "e131edcf-548b-40a8-87e3-f473636453f6", "b3ee4ce5-bc65-49b6-a1b2-5d687d3ef52e" });
        }
    }
}

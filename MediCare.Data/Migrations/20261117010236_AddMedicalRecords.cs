using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MediCare.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMedicalRecords : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Doctors_MedicalSpecializations_SpecializationId",
                table: "Doctors");

            migrationBuilder.DropPrimaryKey(
                name: "PK_MedicalSpecializations",
                table: "MedicalSpecializations");

            migrationBuilder.RenameTable(
                name: "MedicalSpecializations",
                newName: "MedicalSpecialization");

            migrationBuilder.AddPrimaryKey(
                name: "PK_MedicalSpecialization",
                table: "MedicalSpecialization",
                column: "Id");

            migrationBuilder.CreateTable(
                name: "MedicalRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PatientId = table.Column<int>(type: "int", nullable: false),
                    DoctorId = table.Column<int>(type: "int", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    FilePath = table.Column<string>(type: "nvarchar(1024)", maxLength: 1024, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MedicalRecords", x => x.Id);
                });

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "admin-uid",
                columns: new[] { "ConcurrencyStamp", "SecurityStamp" },
                values: new object[] { "711dad49-6efb-47f2-b9e7-dbf064a003d4", "b6faf937-692c-4972-9bd2-9caa3966d99d" });

            migrationBuilder.AddForeignKey(
                name: "FK_Doctors_MedicalSpecialization_SpecializationId",
                table: "Doctors",
                column: "SpecializationId",
                principalTable: "MedicalSpecialization",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Doctors_MedicalSpecialization_SpecializationId",
                table: "Doctors");

            migrationBuilder.DropTable(
                name: "MedicalRecords");

            migrationBuilder.DropPrimaryKey(
                name: "PK_MedicalSpecialization",
                table: "MedicalSpecialization");

            migrationBuilder.RenameTable(
                name: "MedicalSpecialization",
                newName: "MedicalSpecializations");

            migrationBuilder.AddPrimaryKey(
                name: "PK_MedicalSpecializations",
                table: "MedicalSpecializations",
                column: "Id");

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: "admin-uid",
                columns: new[] { "ConcurrencyStamp", "SecurityStamp" },
                values: new object[] { "fe5d9d0d-3483-4419-9b49-b59e9dd74a49", "418a2fda-2fb3-408d-afd3-987c2d7a1ffd" });

            migrationBuilder.AddForeignKey(
                name: "FK_Doctors_MedicalSpecializations_SpecializationId",
                table: "Doctors",
                column: "SpecializationId",
                principalTable: "MedicalSpecializations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}

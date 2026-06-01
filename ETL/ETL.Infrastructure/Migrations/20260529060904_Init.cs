using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ETL.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Init : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "Core");

            migrationBuilder.EnsureSchema(
                name: "Audit");

            migrationBuilder.EnsureSchema(
                name: "Staging");

            migrationBuilder.CreateTable(
                name: "Countries",
                schema: "Core",
                columns: table => new
                {
                    Id = table.Column<short>(type: "smallint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(16)", maxLength: 10, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CanonicalName = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Countries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProcessedFiles",
                schema: "Audit",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValueSql: "NEWSEQUENTIALID()"),
                    ProcessExecutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Hash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    TotalRecords = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    ImportedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProcessedFiles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProcessExecutions",
                schema: "Audit",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Key = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    HeartbeatAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CleanedByExecutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RecoveredByExecutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ErrorType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ErrorMessage = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProcessExecutions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CovidCases",
                schema: "Core",
                columns: table => new
                {
                    ReportDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CountryId = table.Column<short>(type: "smallint", nullable: false),
                    ProcessedFileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConfirmedCases = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    Deaths = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    Population = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    PandemicDay = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)0),
                    PandemicWeek = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)0),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CovidCases", x => new { x.ReportDate, x.CountryId });
                    table.ForeignKey(
                        name: "FK_CovidCases_Countries_CountryId",
                        column: x => x.CountryId,
                        principalSchema: "Core",
                        principalTable: "Countries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CovidCases_ProcessedFiles_ProcessedFileId",
                        column: x => x.ProcessedFileId,
                        principalSchema: "Audit",
                        principalTable: "ProcessedFiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RawCovidCases",
                schema: "Staging",
                columns: table => new
                {
                    ProcessedFileId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BatchDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReportDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CountryId = table.Column<short>(type: "smallint", nullable: false),
                    ConfirmedCases = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    Deaths = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    Population = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    PandemicDay = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)0),
                    PandemicWeek = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)0),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.ForeignKey(
                        name: "FK_RawCovidCases_Countries_CountryId",
                        column: x => x.CountryId,
                        principalSchema: "Core",
                        principalTable: "Countries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RawCovidCases_ProcessedFiles_ProcessedFileId",
                        column: x => x.ProcessedFileId,
                        principalSchema: "Audit",
                        principalTable: "ProcessedFiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProcessEvents",
                schema: "Audit",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProcessExecutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProcessEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProcessEvents_ProcessExecutions_ProcessExecutionId",
                        column: x => x.ProcessExecutionId,
                        principalSchema: "Audit",
                        principalTable: "ProcessExecutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Countries_CanonicalName",
                schema: "Core",
                table: "Countries",
                column: "CanonicalName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Countries_Code",
                schema: "Core",
                table: "Countries",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CovidCases_CountryId",
                schema: "Core",
                table: "CovidCases",
                column: "CountryId");

            migrationBuilder.CreateIndex(
                name: "IX_CovidCases_PandemicDay",
                schema: "Core",
                table: "CovidCases",
                column: "PandemicDay");

            migrationBuilder.CreateIndex(
                name: "IX_CovidCases_PandemicWeek",
                schema: "Core",
                table: "CovidCases",
                column: "PandemicWeek");

            migrationBuilder.CreateIndex(
                name: "IX_CovidCases_ProcessedFileId",
                schema: "Core",
                table: "CovidCases",
                column: "ProcessedFileId");

            migrationBuilder.CreateIndex(
                name: "IX_CovidCases_ReportDate",
                schema: "Core",
                table: "CovidCases",
                column: "ReportDate");

            migrationBuilder.CreateIndex(
                name: "IX_ProcessedFiles_Hash",
                schema: "Audit",
                table: "ProcessedFiles",
                column: "Hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProcessedFiles_ImportedAt",
                schema: "Audit",
                table: "ProcessedFiles",
                column: "ImportedAt");

            migrationBuilder.CreateIndex(
                name: "IX_ProcessedFiles_Name",
                schema: "Audit",
                table: "ProcessedFiles",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_ProcessedFiles_ProcessExecutionId",
                schema: "Audit",
                table: "ProcessedFiles",
                column: "ProcessExecutionId");

            migrationBuilder.CreateIndex(
                name: "IX_ProcessEvents_CreatedAt",
                schema: "Audit",
                table: "ProcessEvents",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_ProcessEvents_ProcessExecutionId",
                schema: "Audit",
                table: "ProcessEvents",
                column: "ProcessExecutionId");

            migrationBuilder.CreateIndex(
                name: "IX_ProcessEvents_Type",
                schema: "Audit",
                table: "ProcessEvents",
                column: "Type");

            migrationBuilder.CreateIndex(
                name: "IX_ProcessExecutions_CleanedByExecutionId",
                schema: "Audit",
                table: "ProcessExecutions",
                column: "CleanedByExecutionId");

            migrationBuilder.CreateIndex(
                name: "IX_ProcessExecutions_Key_Status_CleanedByExecutionId",
                schema: "Audit",
                table: "ProcessExecutions",
                columns: new[] { "Key", "Status", "CleanedByExecutionId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProcessExecutions_Key_Status_HeartbeatAt",
                schema: "Audit",
                table: "ProcessExecutions",
                columns: new[] { "Key", "Status", "HeartbeatAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ProcessExecutions_Key_Status_RecoveredByExecutionId",
                schema: "Audit",
                table: "ProcessExecutions",
                columns: new[] { "Key", "Status", "RecoveredByExecutionId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProcessExecutions_Key_Status_Type",
                schema: "Audit",
                table: "ProcessExecutions",
                columns: new[] { "Key", "Status", "Type" });

            migrationBuilder.CreateIndex(
                name: "IX_ProcessExecutions_RecoveredByExecutionId",
                schema: "Audit",
                table: "ProcessExecutions",
                column: "RecoveredByExecutionId");

            migrationBuilder.CreateIndex(
                name: "UX_ProcessExecution_Cleanup",
                schema: "Audit",
                table: "ProcessExecutions",
                columns: new[] { "Key", "Status" },
                unique: true,
                filter: "\n                [Status] = 'Running'\n                AND [Type] = 'Cleanup'\n            ");

            migrationBuilder.CreateIndex(
                name: "UX_ProcessExecution_Processing",
                schema: "Audit",
                table: "ProcessExecutions",
                columns: new[] { "Key", "Type" },
                unique: true,
                filter: "\n                [Status] = 'Running'\n                AND [Type] IN (\n                    'Execute',\n                    'Recovery'\n                )\n            ");

            migrationBuilder.CreateIndex(
                name: "IX_RawCovidCases_BatchId",
                schema: "Staging",
                table: "RawCovidCases",
                column: "BatchId");

            migrationBuilder.CreateIndex(
                name: "IX_RawCovidCases_CountryId",
                schema: "Staging",
                table: "RawCovidCases",
                column: "CountryId");

            migrationBuilder.CreateIndex(
                name: "IX_RawCovidCases_ProcessedFileId",
                schema: "Staging",
                table: "RawCovidCases",
                column: "ProcessedFileId");

            migrationBuilder.CreateIndex(
                name: "IX_RawCovidCases_ReportDate",
                schema: "Staging",
                table: "RawCovidCases",
                column: "ReportDate");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CovidCases",
                schema: "Core");

            migrationBuilder.DropTable(
                name: "ProcessEvents",
                schema: "Audit");

            migrationBuilder.DropTable(
                name: "RawCovidCases",
                schema: "Staging");

            migrationBuilder.DropTable(
                name: "ProcessExecutions",
                schema: "Audit");

            migrationBuilder.DropTable(
                name: "Countries",
                schema: "Core");

            migrationBuilder.DropTable(
                name: "ProcessedFiles",
                schema: "Audit");
        }
    }
}

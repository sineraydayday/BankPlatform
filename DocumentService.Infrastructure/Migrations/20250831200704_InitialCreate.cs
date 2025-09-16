using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DocumentService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "DOC_USER");

            migrationBuilder.CreateTable(
                name: "DOCUMENTS",
                schema: "DOC_USER",
                columns: table => new
                {
                    ID = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CustomerId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    FILE_NAME = table.Column<string>(type: "NVARCHAR2(255)", maxLength: 255, nullable: false),
                    FileType = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    FileSize = table.Column<long>(type: "NUMBER(19)", nullable: false),
                    FILE_PATH = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: false),
                    Type = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    UPLOADED_BY = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    UPLOADED_AT = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DOCUMENTS", x => x.ID);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DOCUMENTS",
                schema: "DOC_USER");
        }
    }
}

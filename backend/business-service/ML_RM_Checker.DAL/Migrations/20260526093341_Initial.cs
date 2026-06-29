using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814

namespace ML_RM_Checker.DAL.Migrations
{
    public partial class Initial : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OldRawMatSpecifications",
                columns: table => new
                {
                    IdGraveyard = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    OriginRMSSId = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Supplier = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SupplierPartCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    NIR = table.Column<bool>(type: "boolean", nullable: false),
                    IdIon = table.Column<bool>(type: "boolean", nullable: false),
                    CFOtest = table.Column<bool>(type: "boolean", nullable: false),
                    MaxCFO = table.Column<int>(type: "integer", nullable: true),
                    vRMSS = table.Column<int>(type: "integer", nullable: false),
                    inUse = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OldRawMatSpecifications", x => x.IdGraveyard);
                });

            migrationBuilder.CreateTable(
                name: "RawMatBatches",
                columns: table => new
                {
                    BatchId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    NameFound = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SupplierFound = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SupplierPartCodeFound = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    NirOK = table.Column<bool>(type: "boolean", nullable: true),
                    idIonOK = table.Column<bool>(type: "boolean", nullable: true),
                    CFOFound = table.Column<int>(type: "integer", nullable: true),
                    StatusForLibetation = table.Column<bool>(type: "boolean", nullable: false),
                    Stock = table.Column<int>(type: "integer", nullable: false),
                    RMSSId = table.Column<int>(type: "integer", nullable: false),
                    vRMSSused = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RawMatBatches", x => x.BatchId);
                });

            migrationBuilder.CreateTable(
                name: "RawMatSpecifications",
                columns: table => new
                {
                    RMSSId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Supplier = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SupplierPartCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    NIR = table.Column<bool>(type: "boolean", nullable: false),
                    IdIon = table.Column<bool>(type: "boolean", nullable: false),
                    CFOtest = table.Column<bool>(type: "boolean", nullable: false),
                    MaxCFO = table.Column<int>(type: "integer", nullable: true),
                    vRMSS = table.Column<int>(type: "integer", nullable: false),
                    inUse = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RawMatSpecifications", x => x.RMSSId);
                });

            migrationBuilder.InsertData(
                table: "RawMatBatches",
                columns: new[] { "BatchId", "CFOFound", "NameFound", "NirOK", "RMSSId", "StatusForLibetation", "Stock", "SupplierFound", "SupplierPartCodeFound", "idIonOK", "vRMSSused" },
                values: new object[] { 1, 1, "L-Arginine", true, 1, true, 100, "Merck", "A8094", null, 1 });

            migrationBuilder.InsertData(
                table: "RawMatSpecifications",
                columns: new[] { "RMSSId", "CFOtest", "IdIon", "MaxCFO", "NIR", "Name", "Supplier", "SupplierPartCode", "inUse", "vRMSS" },
                values: new object[,]
                {
                    { 1, true, false, 10, true, "L-Arginine", "Merck", "A8094", true, 1 },
                    { 2, true, false, 10, true, "Trypsin", "Thermo Fisher Scientific", "15090046", true, 1 },
                    { 3, true, false, 10, true, "Bovine Serum Albumin", "Merck/Sigma-Aldrich", "A9418", true, 1 },
                    { 4, false, true, 10000, false, "Acide acétique", "analytic-chem", "CL00.0116", true, 1 }
                });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OldRawMatSpecifications");

            migrationBuilder.DropTable(
                name: "RawMatBatches");

            migrationBuilder.DropTable(
                name: "RawMatSpecifications");
        }
    }
}

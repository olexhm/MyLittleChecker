using ML_RM_Checker.DAL.DataBase.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ML_RM_Checker.DAL.Migrations
{
    [DbContext(typeof(MlRmCheckerContext))]
    [Migration("20260526093341_Initial")]
    partial class Initial
    {
        protected override void BuildTargetModel(ModelBuilder modelBuilder)
        {
#pragma warning disable 612, 618
            modelBuilder
                .HasAnnotation("ProductVersion", "10.0.5")
                .HasAnnotation("Relational:MaxIdentifierLength", 63);

            NpgsqlModelBuilderExtensions.UseIdentityByDefaultColumns(modelBuilder);

            modelBuilder.Entity("ML_RM_Checker.DAL.Entities.OldRMSSEntity", b =>
                {
                    b.Property<int>("IdGraveyard")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("integer");

                    NpgsqlPropertyBuilderExtensions.UseIdentityByDefaultColumn(b.Property<int>("IdGraveyard"));

                    b.Property<bool>("CFOtest")
                        .HasColumnType("boolean");

                    b.Property<bool>("IdIon")
                        .HasColumnType("boolean");

                    b.Property<int?>("MaxCFO")
                        .HasColumnType("integer");

                    b.Property<bool>("NIR")
                        .HasColumnType("boolean");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(50)
                        .HasColumnType("character varying(50)");

                    b.Property<int>("OriginRMSSId")
                        .HasColumnType("integer");

                    b.Property<string>("Supplier")
                        .IsRequired()
                        .HasMaxLength(50)
                        .HasColumnType("character varying(50)");

                    b.Property<string>("SupplierPartCode")
                        .IsRequired()
                        .HasMaxLength(50)
                        .HasColumnType("character varying(50)");

                    b.Property<bool>("inUse")
                        .HasColumnType("boolean");

                    b.Property<int>("vRMSS")
                        .HasColumnType("integer");

                    b.HasKey("IdGraveyard");

                    b.ToTable("OldRawMatSpecifications");
                });

            modelBuilder.Entity("ML_RM_Checker.DAL.Entities.RMSSEntity", b =>
                {
                    b.Property<int>("RMSSId")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("integer");

                    NpgsqlPropertyBuilderExtensions.UseIdentityByDefaultColumn(b.Property<int>("RMSSId"));

                    b.Property<bool>("CFOtest")
                        .HasColumnType("boolean");

                    b.Property<bool>("IdIon")
                        .HasColumnType("boolean");

                    b.Property<int?>("MaxCFO")
                        .HasColumnType("integer");

                    b.Property<bool>("NIR")
                        .HasColumnType("boolean");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(50)
                        .HasColumnType("character varying(50)");

                    b.Property<string>("Supplier")
                        .IsRequired()
                        .HasMaxLength(50)
                        .HasColumnType("character varying(50)");

                    b.Property<string>("SupplierPartCode")
                        .IsRequired()
                        .HasMaxLength(50)
                        .HasColumnType("character varying(50)");

                    b.Property<bool>("inUse")
                        .HasColumnType("boolean");

                    b.Property<int>("vRMSS")
                        .HasColumnType("integer");

                    b.HasKey("RMSSId");

                    b.ToTable("RawMatSpecifications");

                    b.HasData(
                        new
                        {
                            RMSSId = 1,
                            CFOtest = true,
                            IdIon = false,
                            MaxCFO = 10,
                            NIR = true,
                            Name = "L-Arginine",
                            Supplier = "Merck",
                            SupplierPartCode = "A8094",
                            inUse = true,
                            vRMSS = 1
                        },
                        new
                        {
                            RMSSId = 2,
                            CFOtest = true,
                            IdIon = false,
                            MaxCFO = 10,
                            NIR = true,
                            Name = "Trypsin",
                            Supplier = "Thermo Fisher Scientific",
                            SupplierPartCode = "15090046",
                            inUse = true,
                            vRMSS = 1
                        },
                        new
                        {
                            RMSSId = 3,
                            CFOtest = true,
                            IdIon = false,
                            MaxCFO = 10,
                            NIR = true,
                            Name = "Bovine Serum Albumin",
                            Supplier = "Merck/Sigma-Aldrich",
                            SupplierPartCode = "A9418",
                            inUse = true,
                            vRMSS = 1
                        },
                        new
                        {
                            RMSSId = 4,
                            CFOtest = false,
                            IdIon = true,
                            MaxCFO = 10000,
                            NIR = false,
                            Name = "Acide acétique",
                            Supplier = "analytic-chem",
                            SupplierPartCode = "CL00.0116",
                            inUse = true,
                            vRMSS = 1
                        });
                });

            modelBuilder.Entity("ML_RM_Checker.DAL.Entities.RawMatBatchEntity", b =>
                {
                    b.Property<int>("BatchId")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("integer");

                    NpgsqlPropertyBuilderExtensions.UseIdentityByDefaultColumn(b.Property<int>("BatchId"));

                    b.Property<int?>("CFOFound")
                        .HasColumnType("integer");

                    b.Property<string>("NameFound")
                        .IsRequired()
                        .HasMaxLength(50)
                        .HasColumnType("character varying(50)");

                    b.Property<bool?>("NirOK")
                        .HasColumnType("boolean");

                    b.Property<int>("RMSSId")
                        .HasColumnType("integer");

                    b.Property<bool>("StatusForLiberation")
                        .HasColumnName("StatusForLibetation")
                        .HasColumnType("boolean");

                    b.Property<int>("Stock")
                        .HasColumnType("integer");

                    b.Property<string>("SupplierFound")
                        .IsRequired()
                        .HasMaxLength(50)
                        .HasColumnType("character varying(50)");

                    b.Property<string>("SupplierPartCodeFound")
                        .IsRequired()
                        .HasMaxLength(50)
                        .HasColumnType("character varying(50)");

                    b.Property<bool?>("idIonOK")
                        .HasColumnType("boolean");

                    b.Property<int>("vRMSSused")
                        .HasColumnType("integer");

                    b.HasKey("BatchId");

                    b.ToTable("RawMatBatches");

                    b.HasData(
                        new
                        {
                            BatchId = 1,
                            CFOFound = 1,
                            NameFound = "L-Arginine",
                            NirOK = true,
                            RMSSId = 1,
                            StatusForLiberation = true,
                            Stock = 100,
                            SupplierFound = "Merck",
                            SupplierPartCodeFound = "A8094",
                            vRMSSused = 1
                        });
                });
#pragma warning restore 612, 618
        }
    }
}

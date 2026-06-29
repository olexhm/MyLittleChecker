using Microsoft.EntityFrameworkCore;
using ML_RM_Checker.DAL.Entities;
using ML_RM_Checker.DAL.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace ML_RM_Checker.DAL.DataBase.Configuration
{
    public class RMSSConfiguration : IEntityTypeConfiguration<RMSSEntity>
    {

        public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<RMSSEntity> builder)
        {
            builder.HasKey(rmss => rmss.RMSSId);
            builder.Property(rmss => rmss.RMSSId).ValueGeneratedOnAdd().IsRequired();
            builder.Property(rmss => rmss.Name).IsRequired().HasMaxLength(50);
            builder.Property(rmss => rmss.Supplier).IsRequired().HasMaxLength(50);
            builder.Property(rmss => rmss.SupplierPartCode).IsRequired().HasMaxLength(50);
            builder.Property(rmss => rmss.NIR).IsRequired();
            builder.Property(rmss => rmss.IdIon).IsRequired();
            builder.Property(rmss => rmss.CFOtest).IsRequired();
            builder.Property(rmss => rmss.MaxCFO);
            builder.Property(rmss => rmss.vRMSS).IsRequired();
            builder.Property(rmss => rmss.inUse).IsRequired();

            List<RMSSEntity> rMSSes = new List<RMSSEntity>()
            {
                new RMSSEntity {
                    RMSSId = 1,
                    Name = "L-Arginine",
                    Supplier = "Merck",
                    SupplierPartCode = "A8094",
                    NIR = true,
                    IdIon = false,
                    CFOtest = true,
                    MaxCFO = 10,
                    vRMSS = 1,
                    inUse = true
                },
                new RMSSEntity {
                    RMSSId = 2,
                    Name = "Trypsin",
                    Supplier = "Thermo Fisher Scientific",
                    SupplierPartCode = "15090046",
                    NIR = true,
                    IdIon = false,
                    CFOtest = true,
                    MaxCFO = 10,
                    vRMSS = 1,
                    inUse = true
                },
                new RMSSEntity {
                    RMSSId = 3,
                    Name = "Bovine Serum Albumin",
                    Supplier = "Merck/Sigma-Aldrich",
                    SupplierPartCode = "A9418",
                    NIR = true,
                    IdIon = false,
                    CFOtest = true,
                    MaxCFO = 10,
                    vRMSS = 1,
                    inUse = true
                },
                new RMSSEntity {
                    RMSSId = 4,
                    Name = "Acide acétique",
                    Supplier = "analytic-chem",
                    SupplierPartCode = "CL00.0116",
                    NIR = false,
                    IdIon = true,
                    CFOtest = false,
                    MaxCFO = 10000,
                    vRMSS = 1,
                    inUse = true
                },
            };
            builder.HasData(rMSSes);
        }
    }
}

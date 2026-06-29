using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using ML_RM_Checker.DAL.Entities;
using ML_RM_Checker.DAL.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;





namespace ML_RM_Checker.DAL.DataBase.Configuration
{
    public class RawMatBatchConfiguration : IEntityTypeConfiguration<RawMatBatchEntity>
    {
        public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<RawMatBatchEntity> builder)
        {
            builder.HasKey(rmb => rmb.BatchId);
            builder.Property(rmb => rmb.BatchId).ValueGeneratedOnAdd().IsRequired();
            builder.Property(rmb => rmb.NameFound).IsRequired().HasMaxLength(50);
            builder.Property(rmb => rmb.SupplierFound).IsRequired().HasMaxLength(50);
            builder.Property(rmb => rmb.SupplierPartCodeFound).IsRequired().HasMaxLength(50);
            builder.Property(rmb => rmb.NirOK);
            builder.Property(rmb => rmb.idIonOK);
            builder.Property(rmb => rmb.CFOFound);
            builder.Property(rmb => rmb.StatusForLiberation).HasColumnName("StatusForLibetation").IsRequired();
            builder.Property(rmb => rmb.Stock).IsRequired();
            builder.Property(rmb => rmb.RMSSId).IsRequired();
            builder.Property(rmb => rmb.vRMSSused).IsRequired();


            List<RawMatBatchEntity> rmb = new List<RawMatBatchEntity>()
            {
                new RawMatBatchEntity {
                    BatchId = 1,
                    RMSSId = 1,
                    NameFound = "L-Arginine",
                    SupplierFound = "Merck",
                    SupplierPartCodeFound = "A8094",
                    NirOK = true,
                    CFOFound = 1,
                    Stock = 100,
                    StatusForLiberation = true,
                    vRMSSused = 1
                },
            };
            builder.HasData(rmb);
        }
    }
}

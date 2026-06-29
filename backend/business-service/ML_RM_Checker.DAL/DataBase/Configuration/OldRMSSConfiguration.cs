using Microsoft.EntityFrameworkCore;
using ML_RM_Checker.DAL.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace ML_RM_Checker.DAL.DataBase.Configuration
{
    public class OldRMSSConfiguration : IEntityTypeConfiguration<OldRMSSEntity>
    {

        public int IdGraveyard { get; set; }
        public int OriginRMSSId { get; set; }
        public void Configure(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<OldRMSSEntity> builder)
        {
            builder.HasKey(rmss => rmss.IdGraveyard);
            builder.Property(rmss => rmss.IdGraveyard).ValueGeneratedOnAdd().IsRequired();
            builder.Property(rmss => rmss.Name).IsRequired();
            builder.Property(rmss => rmss.Name).IsRequired().HasMaxLength(50);
            builder.Property(rmss => rmss.Supplier).IsRequired().HasMaxLength(50);
            builder.Property(rmss => rmss.SupplierPartCode).IsRequired().HasMaxLength(50);
            builder.Property(rmss => rmss.NIR).IsRequired();
            builder.Property(rmss => rmss.IdIon).IsRequired();
            builder.Property(rmss => rmss.CFOtest).IsRequired();
            builder.Property(rmss => rmss.MaxCFO);
            builder.Property(rmss => rmss.vRMSS).IsRequired();
            builder.Property(rmss => rmss.inUse).IsRequired();
        }
    }
}

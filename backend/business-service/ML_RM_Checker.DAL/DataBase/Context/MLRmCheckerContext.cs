using Microsoft.EntityFrameworkCore;
using ML_RM_Checker.DAL.Entities;

namespace ML_RM_Checker.DAL.DataBase.Context
{
    public class MlRmCheckerContext(DbContextOptions<MlRmCheckerContext> options) : DbContext(options)
    {
        public DbSet<RMSSEntity> RawMatSpecifications => Set<RMSSEntity>();
        public DbSet<RawMatBatchEntity> RawMatBatches => Set<RawMatBatchEntity>();
        public DbSet<OldRMSSEntity> OldRawMatSpecifications => Set<OldRMSSEntity>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(MlRmCheckerContext).Assembly);
        }
    }
}

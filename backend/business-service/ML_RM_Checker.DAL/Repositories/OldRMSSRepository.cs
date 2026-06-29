using ML_RM_Checker.DAL.DataBase.Context;
using ML_RM_Checker.DAL.Entities;
using ML_RM_Checker.DAL.Models;
using ML_RM_Checker.DAL.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace ML_RM_Checker.DAL.Repositories
{
    public class OldRMSSRepository(MlRmCheckerContext context) : IOldRMSSRepository
    {
        public OldRMSSEntity Create(OldRMSSEntity entity)
        {
            throw new NotImplementedException();
        }

        public bool Delete(int key)
        {
            throw new NotImplementedException();
        }

        public List<OldRMSSEntity> GetByFilter(RMSSFilter filter)
        {
            IQueryable<OldRMSSEntity> query = context.OldRawMatSpecifications;

            query = query.OrderBy(RMSS => RMSS.OriginRMSSId);

            if (filter?.RMSSId != null)
                query = query.Where(RMSS => RMSS.OriginRMSSId.Equals(filter.RMSSId));

            if (filter?.Name != null)
                query = query.Where(RMSS => RMSS.Name.Contains(filter.Name));

            if (filter?.Supplier != null)
                query = query.Where(RMSS => RMSS.Supplier.Contains(filter.Supplier));

            if (filter?.SupplierPartCode != null)
                query = query.Where(RMSS => RMSS.SupplierPartCode.Contains(filter.SupplierPartCode));

            if (filter?.vRMSS != null)
                query = query.Where(RMSS => RMSS.vRMSS.Equals(filter.vRMSS));

            if (filter?.inUse != null)
                query = query.Where(RMSS => RMSS.inUse == filter.inUse);

            return query.ToList();
        }

        public OldRMSSEntity? GetById(int id)
        {
            return context
                .OldRawMatSpecifications
                .SingleOrDefault(rmss => rmss.OriginRMSSId == id);
        }

        public bool Update(int key, OldRMSSEntity entity)
        {
            throw new NotImplementedException();
        }
    }
}

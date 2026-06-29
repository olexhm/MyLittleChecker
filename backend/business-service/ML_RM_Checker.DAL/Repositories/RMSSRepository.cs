using Microsoft.EntityFrameworkCore;
using ML_RM_Checker.DAL.DataBase.Context;
using ML_RM_Checker.DAL.Entities;
using ML_RM_Checker.DAL.Models;
using ML_RM_Checker.DAL.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace ML_RM_Checker.DAL.Repositories
{
    public class RMSSRepository(MlRmCheckerContext context) : IRMSSRepository
    {
        public OldRMSSEntity ConvertToOld(RMSSEntity entity)
        {
            return new OldRMSSEntity
            {
                OriginRMSSId = entity.RMSSId,
                Name = entity.Name,
                Supplier = entity.Supplier,
                SupplierPartCode = entity.SupplierPartCode,
                NIR = entity.NIR,
                IdIon = entity.IdIon,
                CFOtest = entity.CFOtest,
                MaxCFO = entity.MaxCFO,
                vRMSS = entity.vRMSS,
                inUse = false
            };
        }

        public RMSSEntity Create(RMSSEntity entity)
        {
            RMSSEntity rmss = context
                    .RawMatSpecifications
                    .Add(entity)
                    .Entity;

            context.SaveChanges();

            return rmss;
        }

        public bool Delete(int key)
        {

            RMSSEntity rmss = context
                .RawMatSpecifications
                .Single(rmss => rmss.RMSSId == key);

            OldRMSSEntity oldRMSS = ConvertToOld(rmss);
            context.OldRawMatSpecifications.Add(oldRMSS);

            context.RawMatSpecifications.Remove(rmss);
            context.SaveChanges();

            return true;
        }


        public List<RMSSEntity> GetByFilter(RMSSFilter filter)
        {
            IQueryable<RMSSEntity> query = context.RawMatSpecifications;

            query = query.OrderBy(RMSS => RMSS.RMSSId);

            if (filter?.RMSSId != null)
                query = query.Where(RMSS => RMSS.RMSSId.Equals(filter.RMSSId));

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

        public RMSSEntity? GetById(int id)
        {
            return context
            .RawMatSpecifications
            .SingleOrDefault(rmss => rmss.RMSSId == id);
        }


        public bool Update(int key, RMSSEntity entity)
        {
            RMSSEntity rmss = GetById(key);

            OldRMSSEntity oldRMSS = ConvertToOld(rmss);
            context.OldRawMatSpecifications.Add(oldRMSS);

            rmss.Name = entity.Name;
            rmss.Supplier = entity.Supplier;
            rmss.SupplierPartCode = entity.SupplierPartCode;
            rmss.NIR = entity.NIR;
            rmss.IdIon = entity.IdIon;
            rmss.CFOtest = entity.CFOtest;
            rmss.MaxCFO = entity.MaxCFO;
            rmss.vRMSS = entity.vRMSS;
            rmss.inUse = entity.inUse;

            context.SaveChanges();

            return true;

        }
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using ML_RM_Checker.DAL.DataBase.Context;
using ML_RM_Checker.DAL.Entities;
using ML_RM_Checker.DAL.Models;
using ML_RM_Checker.DAL.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;

namespace ML_RM_Checker.DAL.Repositories
{
    public class RawMatBatchRepository(MlRmCheckerContext context) : IRawMatBatchRepository
    {


        public RawMatBatchEntity Create(RawMatBatchEntity entity)
        {
            RawMatBatchEntity rmb = context
                .RawMatBatches
                .Add(entity)
                .Entity;

            context.SaveChanges();

            return rmb;
        }

        public bool Delete(int key)
        {
            RawMatBatchEntity rmb = context
                .RawMatBatches
                .Single(rmb => rmb.BatchId == key);

            context.RawMatBatches.Remove(rmb);
            context.SaveChanges();

            return true;
        }

        public List<RawMatBatchEntity> GetByFilter(RawMatBatchFilter filter)
        {

            IQueryable<RawMatBatchEntity> query = context.RawMatBatches;

            query = query.OrderBy(RMB => RMB.BatchId);

            if (filter?.RMSSId != null)
                query = query.Where(RMB => RMB.RMSSId.Equals(filter.RMSSId));

            if (filter?.NameFound != null)
                query = query.Where(RMB => RMB.NameFound.Contains(filter.NameFound));

            if (filter?.SupplierFound != null)
                query = query.Where(RMB => RMB.SupplierFound.Contains(filter.SupplierFound));

            if (filter?.BatchId != null)
                query = query.Where(RMB => RMB.BatchId.Equals(filter.BatchId));

            if (filter?.EffectiveStatusForLiberation != null)
                query = query.Where(RMB => RMB.StatusForLiberation == filter.EffectiveStatusForLiberation);

            if (filter?.MinStock != null)
                query = query.Where(RMB => RMB.Stock >= filter.MinStock);

            if (filter?.MaxStock != null)
                query = query.Where(RMB => RMB.Stock <= filter.MaxStock);

            return query.ToList();
        }

        public RawMatBatchEntity? GetById(int id)
        {
            return context
                .RawMatBatches
                .SingleOrDefault(p => p.BatchId == id);
        }
        

        public bool Update(int key, RawMatBatchEntity entity)
        {

            RawMatBatchEntity rmb = GetById(key)!;

            rmb.NameFound = entity.NameFound;
            rmb.SupplierFound = entity.SupplierFound;
            rmb.SupplierPartCodeFound = entity.SupplierPartCodeFound;
            rmb.NirOK = entity.NirOK;
            rmb.idIonOK = entity.idIonOK;
            rmb.CFOFound = entity.CFOFound;
            rmb.StatusForLiberation = entity.StatusForLiberation;
            rmb.RMSSId = entity.RMSSId;
            rmb.vRMSSused = entity.vRMSSused;

            context.SaveChanges();

            return true;
        }

        public bool Adjust(int key, RawMatBatchEntity entity)
        {
            RawMatBatchEntity rmb = GetById(key)!;

            rmb.Stock = entity.Stock;

            context.SaveChanges();

            return true;
        }
    }
}

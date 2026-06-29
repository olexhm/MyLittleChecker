using ML_RM_Checker.BLL.DTO.RMDTO;
using ML_RM_Checker.BLL.Mappers;
using ML_RM_Checker.DAL.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace ML_RM_Checker.BLL.Mappers
{
    public static class RawMatBatchMapper
    {

        public static RawMatBatchDTO ToDTO(this RawMatBatchEntity entity)
        {
            return new RawMatBatchDTO
            {
                BatchId = entity.BatchId,
                NameFound = entity.NameFound,
                SupplierFound = entity.SupplierFound,
                SupplierPartCodeFound = entity.SupplierPartCodeFound,
                NirOK = entity.NirOK,
                idIonOK = entity.idIonOK,
                CFOFound = entity.CFOFound,
                StatusForLiberation = entity.StatusForLiberation,
                Stock = entity.Stock,
                RMSSId = entity.RMSSId,
                vRMSSused = entity.vRMSSused,
            };
        }

        public static RawMatBatchEntity ToEntity(this RawMatBatchDTO dto)
        {
            return new RawMatBatchEntity
            {
                BatchId = dto.BatchId,
                NameFound = dto.NameFound,
                SupplierFound = dto.SupplierFound,
                SupplierPartCodeFound = dto.SupplierPartCodeFound,
                NirOK = dto.NirOK,
                idIonOK = dto.idIonOK,
                CFOFound = dto.CFOFound,
                StatusForLiberation = dto.StatusForLiberation,
                Stock = dto.Stock,
                RMSSId = dto.RMSSId,
                vRMSSused = dto.vRMSSused,
            };
        }
    }
}

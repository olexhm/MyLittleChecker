using ML_RM_Checker.BLL.DTO.RMSSDTO;
using ML_RM_Checker.DAL.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace ML_RM_Checker.BLL.Mappers
{

    public static class RMSSmapper
    {
        public static RMSSDTOrg ToDTO(this RMSSEntity entity)
        {
            return new RMSSDTOrg
            {
                RMSSId = entity.RMSSId,
                Name = entity.Name,
                Supplier = entity.Supplier,
                SupplierPartCode = entity.SupplierPartCode,
                NIR = entity.NIR,
                IdIon = entity.IdIon,
                CFOtest = entity.CFOtest,
                MaxCFO = entity.MaxCFO,
                vRMSS = entity.vRMSS,
                inUse = entity.inUse

            };
        }

        public static RMSSEntity ToEntity(this RMSSDTOrg dto)
        {
            return new RMSSEntity
            {
                RMSSId = dto.RMSSId,
                Name = dto.Name,
                Supplier = dto.Supplier,
                SupplierPartCode = dto.SupplierPartCode,
                NIR = dto.NIR,
                IdIon = dto.IdIon,
                CFOtest = dto.CFOtest,
                MaxCFO = dto.MaxCFO,
                vRMSS = dto.vRMSS,
                inUse = dto.inUse
            };
        }
    }
}

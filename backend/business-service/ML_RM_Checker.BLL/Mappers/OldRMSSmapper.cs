using ML_RM_Checker.BLL.DTO.RMSSDTO.RMSSDTO;
using ML_RM_Checker.DAL.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace ML_RM_Checker.BLL.Mappers
{
    public static class OldRMSSmapper
    {
        public static OldRMSSDTO ToDTO(this OldRMSSEntity entity)
        {
            return new OldRMSSDTO
            {
                IdGraveyard = entity.IdGraveyard,
                OriginRMSSId = entity.OriginRMSSId,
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

        public static OldRMSSEntity ToEntity(this OldRMSSDTO dto)
        {
            return new OldRMSSEntity
            {
                IdGraveyard = dto.IdGraveyard,
                OriginRMSSId = dto.OriginRMSSId,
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

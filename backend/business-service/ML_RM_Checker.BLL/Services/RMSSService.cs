using ML_RM_Checker.BLL.DTO.RMSSDTO;
using ML_RM_Checker.BLL.Mappers;
using ML_RM_Checker.BLL.Services.Interfaces;
using ML_RM_Checker.DAL.Entities;
using ML_RM_Checker.DAL.Models;
using ML_RM_Checker.DAL.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;
using ML_RM_Checker.BLL.Exceptions;

namespace ML_RM_Checker.BLL.Services
{
    public class RMSSService(IRMSSRepository rmssRepo) : IRMSSService
    {
        public RMSSDTOrg Create(RMSSDTOrg dto)
        {
            dto.vRMSS = 1;
            dto.inUse = true;
            return rmssRepo
                .Create(dto.ToEntity())
                .ToDTO();
        }

        public bool Delete(int key)
        {
            RMSSDTOrg? query = GetById(key);

            if (query is null)
            {
                return false;
            }

            return rmssRepo
                .Delete(key);
        }

        public List<RMSSDTOrg> GetByFilter(RMSSFilter? filter)
        {

            IEnumerable<RMSSDTOrg> query = rmssRepo
                .GetByFilter(filter)
                .Select(x => x.ToDTO());
            return query.ToList();
        }

        public RMSSDTOrg? GetById(int key)
        {
            RMSSDTOrg? query = rmssRepo
                .GetById(key)?
                .ToDTO();

            return query;
        }


        public bool Update(int key, RMSSDTOrg dto, CreateUpdateRMSSDTO upDto)
        {
            RMSSEntity? rMSStemp = rmssRepo.GetById(key);
            if (rMSStemp is null)
            {
                throw new RMSSNotFound(key);
            }

            dto.RMSSId = key;
            dto.vRMSS = rMSStemp.vRMSS + 1;
            return rmssRepo.Update(key, dto.ToEntity());
        }
    }
}

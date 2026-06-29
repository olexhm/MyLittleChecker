using ML_RM_Checker.BLL.Mappers;
using ML_RM_Checker.DAL.Entities;
using ML_RM_Checker.BLL.Services.Interfaces;
using ML_RM_Checker.DAL.Models;
using ML_RM_Checker.DAL.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;
using ML_RM_Checker.BLL.DTO.RMSSDTO.RMSSDTO;
using ML_RM_Checker.BLL.DTO.RMSSDTO;

namespace ML_RM_Checker.BLL.Services
{
    public class OldRMSSService(IOldRMSSRepository OldrmssRepo) : IOldRMSSService
    {
        public OldRMSSDTO Create(OldRMSSDTO dto)
        {
            throw new NotImplementedException();
        }

        public bool Delete(int key)
        {
            throw new NotImplementedException();
        }

        public List<OldRMSSDTO> GetByFilter(RMSSFilter? filter)
        {
            IEnumerable<OldRMSSDTO> query = OldrmssRepo
                .GetByFilter(filter)
                .Select(x => x.ToDTO());
            return query.ToList();
        }

        public OldRMSSDTO? GetById(int key)
        {
            OldRMSSDTO? query = OldrmssRepo
                .GetById(key)?
                .ToDTO();

            return query;
        }

        public bool Update(int key, OldRMSSDTO dto, CreateUpdateRMSSDTO upDto)
        {
            throw new NotImplementedException();
        }
    }
}

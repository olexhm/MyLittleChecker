using ML_RM_Checker.BLL.DTO.RMSSDTO;
using ML_RM_Checker.BLL.DTO.RMSSDTO.RMSSDTO;
using ML_RM_Checker.DAL.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace ML_RM_Checker.BLL.Services.Interfaces
{
    public interface IOldRMSSService : IService<int, OldRMSSDTO, RMSSFilter, CreateUpdateRMSSDTO>
    {
    }
}

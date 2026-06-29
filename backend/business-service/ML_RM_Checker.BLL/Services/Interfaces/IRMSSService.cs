using ML_RM_Checker.BLL.DTO.RMSSDTO;
using ML_RM_Checker.DAL.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace ML_RM_Checker.BLL.Services.Interfaces
{
    public interface IRMSSService : IService<int, RMSSDTOrg, RMSSFilter, CreateUpdateRMSSDTO>
    {
    }
}

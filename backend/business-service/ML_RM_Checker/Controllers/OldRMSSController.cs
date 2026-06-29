using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ML_RM_Checker.BLL.DTO.RMSSDTO.RMSSDTO;
using ML_RM_Checker.BLL.Services;
using ML_RM_Checker.BLL.Services.Interfaces;
using ML_RM_Checker.DAL.Models;
using MyLittleChecker.Shared.Constants;

namespace ML_RM_Checker.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OldRMSSController(IOldRMSSService oldRmssService) : ControllerBase
    {
        [HttpGet("GetByFilter")]
        [Authorize(Policy = AuthorizationConstants.BusinessUserPolicy)]
        public ActionResult<List<OldRMSSDTO>> GetByFilter([FromQuery] RMSSFilter? filter)
        {
            IEnumerable<OldRMSSDTO> results = oldRmssService.GetByFilter(filter);
            return Ok(results);
        }

        [HttpGet("GetOneById/{id}")]
        [Authorize(Policy = AuthorizationConstants.BusinessUserPolicy)]
        public ActionResult<OldRMSSDTO> GetById(int id)
        {
            OldRMSSDTO? result = oldRmssService.GetById(id);
            if (result == null)
                return NotFound();
            return Ok(result);
        }
    }
}

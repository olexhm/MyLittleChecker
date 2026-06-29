using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ML_RM_Checker.BLL.DTO.RMSSDTO;
using ML_RM_Checker.BLL.Services;
using ML_RM_Checker.BLL.Services.Interfaces;
using ML_RM_Checker.DAL.Models;
using MyLittleChecker.Shared.Constants;

namespace ML_RM_Checker.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class RMSSController(IRMSSService rmssService) : ControllerBase
    {

        [HttpGet("GetByFilter")]
        [Authorize(Policy = AuthorizationConstants.BusinessUserPolicy)]
        public ActionResult<List<RMSSDTOrg>> GetByFilter([FromQuery] RMSSFilter? filter)
        {
            IEnumerable<RMSSDTOrg> results = rmssService.GetByFilter(filter);
            return Ok(results);
        }

        [HttpGet("GetOneById/{id}")]
        [Authorize(Policy = AuthorizationConstants.BusinessUserPolicy)]
        public ActionResult<RMSSDTOrg> GetById(int id)
        {
            RMSSDTOrg? result = rmssService.GetById(id);
            if (result == null)
                return NotFound();
            return Ok(result);
        }

        [HttpPost("Create_RMSS")]
        [Authorize(Policy = AuthorizationConstants.AdminOnlyPolicy)]
        public ActionResult<CreateUpdateRMSSDTO> Create([FromForm] CreateUpdateRMSSDTO dto)
        {
            if (dto == null)
            {
                return BadRequest();
            }

            RMSSDTOrg rmss = new RMSSDTOrg
            {
                Name = dto.Name,
                Supplier = dto.Supplier,
                SupplierPartCode = dto.SupplierPartCode,
                NIR = dto.NIR,
                IdIon = dto.IdIon,
                CFOtest = dto.CFOtest,
                MaxCFO = dto.MaxCFO,
                vRMSS = 1,
                inUse = dto.inUse
            };
            rmssService.Create(rmss);
            return Created();
        }
        [HttpDelete("Delete_RMSS/{id:int}")]
        [Authorize(Policy = AuthorizationConstants.AdminOnlyPolicy)]
        public ActionResult<RMSSDTOrg> Delete([FromRoute] int id)
        {
            if (!rmssService.Delete(id))
            {
                return NotFound("ErrorNotFound");
            }
            return Ok();
        }

        [HttpPatch("Update_RMSS/{id:int}")]
        [Authorize(Policy = AuthorizationConstants.AdminOnlyPolicy)]
        public ActionResult<RMSSDTOrg> Update([FromRoute] int id, RMSSDTOrg rmss, [FromQuery] CreateUpdateRMSSDTO rMSSUpdateDTO)
        {
            if (!rmssService.Update(id, rmss, rMSSUpdateDTO))
            {
                return NotFound("ErrorNotFound");
            }
            return Ok();
        }
    }
}

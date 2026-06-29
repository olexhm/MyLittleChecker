using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using ML_RM_Checker.BLL.DTO.RMDTO;
using ML_RM_Checker.BLL.DTO.RMSSDTO;
using ML_RM_Checker.BLL.Services;
using ML_RM_Checker.BLL.Services.Interfaces;
using ML_RM_Checker.DAL.Entities;
using ML_RM_Checker.DAL.Models;
using MyLittleChecker.Shared.Constants;

namespace ML_RM_Checker.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class RawMatBatchController(IRawMatBatchService rmbService,IRMSSService rMSSService) : ControllerBase
    {
        [HttpGet("GetByFilter")]
        [Authorize(Policy = AuthorizationConstants.BusinessUserPolicy)]
        public ActionResult<List<RawMatBatchDTO>> GetByFilter([FromQuery] RawMatBatchFilter? filter)
        {
            IEnumerable<RawMatBatchDTO> results = rmbService.GetByFilter(filter);
            return Ok(results);
        }

        [HttpGet("GetById/{id}")]
        [Authorize(Policy = AuthorizationConstants.BusinessUserPolicy)]
        public ActionResult<RawMatBatchDTO> GetById(int id)
        {
            RawMatBatchDTO? result = rmbService.GetById(id);
            if (result == null)
                return NotFound();
            return Ok(result);
        }


        [HttpPost("Create_RMB")]
        [Authorize(Policy = AuthorizationConstants.AdminOnlyPolicy)]
        public ActionResult<RawMatBatchDTO> Create([FromQuery] CreateRawMatBatchDTO dto)
        {
            try 
            { 
                RMSSDTOrg? rMSStempTest = rMSSService.GetById((int)dto.RMSSId!); 
            }
            catch 
            {
                return BadRequest("RMSS is required for checking. If you provided it, check that it exists.");
            }
            RMSSDTOrg? rMSStemp = rMSSService.GetById((int)dto.RMSSId);


        RawMatBatchDTO rmb = new RawMatBatchDTO
            {
                RMSSId = dto.RMSSId,
                NameFound = dto.NameFound,
                SupplierFound = dto.SupplierFound,
                SupplierPartCodeFound = dto.SupplierPartCodeFound,
                NirOK = dto.NirOK,
                idIonOK = dto.idIonOK,
                CFOFound = dto.CFOFound,
                Stock = dto.Stock,
            };
            rmbService.Create(rmb);
            return Created();
        }

        [HttpDelete("Delete_RMB/{id:int}")]
        [Authorize(Policy = AuthorizationConstants.AdminOnlyPolicy)]
        public ActionResult<RawMatBatchDTO> Delete([FromRoute] int id)
        {
            if (!rmbService.Delete(id))
            {
                return NotFound("ErrorNotFound");
            }
            return Ok();
        }

        [HttpPatch("Update_RMB/{id:int}")]
        [Authorize(Policy = AuthorizationConstants.AdminOnlyPolicy)]
        public ActionResult<RawMatBatchDTO> Update([FromRoute] int id, [FromQuery] RMUpdateDTO rMUpdateDTO)
        {
            RawMatBatchDTO rmb = new RawMatBatchDTO();

            if (!rmbService.Update(id, rmb, rMUpdateDTO))
            {
                return NotFound($"Batch with id {id} not found.");
            }
            return Ok();
        }

        [HttpPatch("Adjust_RMB/{id:int}")]
        [Authorize(Policy = AuthorizationConstants.AdminOnlyPolicy)]
        public ActionResult<RMAdjustDTO> Adjust([FromRoute] int id, [FromQuery] RMAdjustDTO adjustDTO)
        {
            if (adjustDTO.NewStock <= 0)
            {
                return BadRequest("You need at least one gram of RM. You can't adjust this RM.");
            }

            RawMatBatchDTO rmb = new RawMatBatchDTO();

            if (!rmbService.Adjust(id, rmb, adjustDTO))
            {
                return NotFound($"Batch with id {id} not found.");
            }
            return Ok();
        }

        [HttpPatch("Consume_RMB/{id:int}")]
        [Authorize(Policy = AuthorizationConstants.BusinessUserPolicy)]
        public ActionResult<RMConsumeDTO> Consume([FromRoute] int id, [FromQuery] RMConsumeDTO rmbtoC)
        {
            if (rmbtoC.Quantity <= 0)
            {
                return BadRequest("You need at least one gram of RM. You can't consume this RM.");
            }
            RawMatBatchDTO rmb = new RawMatBatchDTO();
            if (!rmbService.Consume(id, rmb, rmbtoC))
            {
                return NotFound("ErrorNotFound");
            }
            return Ok();
        }
    }
}

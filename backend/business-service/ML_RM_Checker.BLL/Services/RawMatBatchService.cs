using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using ML_RM_Checker.BLL.DTO.RMDTO;
using ML_RM_Checker.BLL.Mappers;
using ML_RM_Checker.BLL.Services.Interfaces;
using ML_RM_Checker.DAL.Entities;
using ML_RM_Checker.DAL.Models;
using ML_RM_Checker.DAL.Repositories.Interfaces;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using ML_RM_Checker.BLL.Exceptions;

namespace ML_RM_Checker.BLL.Services
{
    public class RawMatBatchService(IRawMatBatchRepository rmbRepo, IRMSSRepository rmssRepo) : IRawMatBatchService
    {


        public RawMatBatchDTO Create(RawMatBatchDTO dtoC)
        {
            int RMSSid = dtoC.RMSSId;

            RMSSEntity? rMSStemp = rmssRepo.GetById(RMSSid);

            bool notConform = false;

            if (dtoC.NameFound != rMSStemp.Name)
            {
                notConform = true;
            }
            if (dtoC.SupplierFound != rMSStemp.Supplier)
            {
                notConform = true;
            }
            if (dtoC.SupplierPartCodeFound != rMSStemp.SupplierPartCode)
            {
                notConform = true;
            }
            if (dtoC.NirOK == false && rMSStemp.NIR == true)
            {
                notConform = true;
            }
            if (dtoC.idIonOK == false && rMSStemp.IdIon == true)
            {
                notConform = true;
            }
            if (rMSStemp.CFOtest == true && dtoC.CFOFound > rMSStemp.MaxCFO)
            {
                notConform = true;
            }
            dtoC.StatusForLiberation = !notConform;
            dtoC.vRMSSused = rMSStemp.vRMSS;

            return rmbRepo
                    .Create(dtoC.ToEntity())
                    .ToDTO();
        }

        public bool Delete(int key)
        {
            RawMatBatchDTO? query = GetById(key);

            if (query is null)
            {
                return false;
            }

            return rmbRepo
                .Delete(key);
        }

        public List<RawMatBatchDTO> GetByFilter(RawMatBatchFilter? filter)
        {
            IEnumerable<RawMatBatchDTO> query = rmbRepo
                .GetByFilter(filter)
                .Select(rmb => rmb.ToDTO());
            return query.ToList();
        }

        public RawMatBatchDTO? GetById(int key)
        {
            RawMatBatchDTO? query = rmbRepo
                    .GetById(key)?
                    .ToDTO();

            return query;
        }


        public bool Adjust(int key, RawMatBatchDTO dto,RMAdjustDTO newStock)
        {

            RawMatBatchEntity? currentBatch = rmbRepo.GetById(key);


            dto.NameFound = currentBatch!.NameFound;
            dto.SupplierFound = currentBatch.SupplierFound;
            dto.SupplierPartCodeFound = currentBatch.SupplierPartCodeFound;
            dto.NirOK = currentBatch.NirOK;
            dto.idIonOK = currentBatch.idIonOK;
            dto.CFOFound = currentBatch.CFOFound;
            dto.StatusForLiberation = currentBatch.StatusForLiberation;
            dto.RMSSId = currentBatch.RMSSId;
            dto.vRMSSused = currentBatch.vRMSSused;

            dto.Stock = newStock.NewStock;

            return rmbRepo.Adjust(key, dto.ToEntity());
        }

        public bool Consume(int key, RawMatBatchDTO dto, RMConsumeDTO dtoC)
        {
            RawMatBatchEntity? currentBatch = rmbRepo.GetById(key);

            if (currentBatch == null) throw new RMNotFound(key);

            if (currentBatch.StatusForLiberation == false) throw new RmBlockedConsume(key);

            if (currentBatch.Stock < dtoC.Quantity)
            {
                throw new RmInsufficientStockException(dtoC.Quantity, currentBatch.Stock);
            }

            dto.NameFound = currentBatch.NameFound;
            dto.SupplierFound = currentBatch.SupplierFound;
            dto.SupplierPartCodeFound = currentBatch.SupplierPartCodeFound;
            dto.NirOK = currentBatch.NirOK;
            dto.idIonOK = currentBatch.idIonOK;
            dto.CFOFound = currentBatch.CFOFound;
            dto.StatusForLiberation = currentBatch.StatusForLiberation;
            dto.RMSSId = currentBatch.RMSSId;
            dto.vRMSSused = currentBatch.vRMSSused;

            dto.Stock = currentBatch.Stock-dtoC.Quantity;

            return rmbRepo.Adjust(key, dto.ToEntity());
        }


        public bool Update(int key, RawMatBatchDTO dto, RMUpdateDTO upDto)
        {
            RawMatBatchEntity? currentBatch = rmbRepo.GetById(key);

            int RMSSid;

            if (upDto.RMSSId == null)
            {
                RMSSid = (int)currentBatch!.RMSSId!;
            }
            else
            {
                RMSSid = (int)upDto.RMSSId;
            }

            RMSSEntity? rMSStemp = rmssRepo.GetById(RMSSid);

            bool notConform = false;

            if (upDto.SupplierFound is null)
            {
                upDto.SupplierFound = currentBatch.SupplierFound;
            }
            if (upDto.NameFound is null)
            {
                upDto.NameFound = currentBatch.NameFound;
            }
            if (upDto.SupplierPartCodeFound is null)
            {
                upDto.SupplierPartCodeFound = currentBatch.SupplierPartCodeFound;
            }
            if (upDto.NirOK is null)
            {
                upDto.NirOK = currentBatch.NirOK;
            }
            if (upDto.idIonOK is null)
            {
                upDto.idIonOK = currentBatch.idIonOK;
            }
            if (upDto.CFOFound is null)
            {
                upDto.CFOFound = currentBatch.CFOFound;
            }
            


            if (upDto.NameFound != rMSStemp.Name)
            {
                notConform = true;
            }

            if (upDto.SupplierFound != rMSStemp.Supplier)
            {
                notConform = true;
            }

            if (upDto.SupplierPartCodeFound != rMSStemp.SupplierPartCode)
            {
                notConform = true;
            }

            if (upDto.NirOK == false && rMSStemp.NIR == true)
            {
                notConform = true;
            }

            if (upDto.idIonOK == false && rMSStemp.IdIon == true)
            {
                notConform = true;
            }

            if (rMSStemp.CFOtest == true && upDto.CFOFound > rMSStemp.MaxCFO)
            {
                notConform = true;

            }
            dto.RMSSId = RMSSid;
            dto.NameFound = upDto.NameFound;
            dto.SupplierFound = upDto.SupplierFound;
            dto.SupplierPartCodeFound = upDto.SupplierPartCodeFound;
            dto.NirOK = upDto.NirOK;
            dto.idIonOK = upDto.idIonOK;
            dto.CFOFound = upDto.CFOFound;
            dto.Stock = currentBatch.Stock;

            dto.StatusForLiberation = !notConform;
            dto.vRMSSused = rMSStemp.vRMSS;


            return rmbRepo.Update(key, dto.ToEntity());
        }
    }
}

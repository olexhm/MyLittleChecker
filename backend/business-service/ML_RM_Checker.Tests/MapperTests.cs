using ML_RM_Checker.BLL.DTO.RMDTO;
using ML_RM_Checker.BLL.DTO.RMSSDTO;
using ML_RM_Checker.BLL.DTO.RMSSDTO.RMSSDTO;
using ML_RM_Checker.BLL.Mappers;
using ML_RM_Checker.DAL.Entities;

namespace ML_RM_Checker.Tests;

public class MapperTests
{
    [Fact]
    public void RawMatBatchEntity_ToDTO_MapsAllPublicFields()
    {
        RawMatBatchEntity entity = new RawMatBatchEntity
        {
            BatchId = 12,
            NameFound = "L-Arginine",
            SupplierFound = "Merck",
            SupplierPartCodeFound = "A8094",
            NirOK = true,
            idIonOK = false,
            CFOFound = 3,
            StatusForLiberation = true,
            Stock = 45,
            RMSSId = 7,
            vRMSSused = 2
        };

        RawMatBatchDTO dto = entity.ToDTO();

        Assert.Equal(entity.BatchId, dto.BatchId);
        Assert.Equal(entity.NameFound, dto.NameFound);
        Assert.Equal(entity.SupplierFound, dto.SupplierFound);
        Assert.Equal(entity.SupplierPartCodeFound, dto.SupplierPartCodeFound);
        Assert.Equal(entity.NirOK, dto.NirOK);
        Assert.Equal(entity.idIonOK, dto.idIonOK);
        Assert.Equal(entity.CFOFound, dto.CFOFound);
        Assert.Equal(entity.StatusForLiberation, dto.StatusForLiberation);
        Assert.Equal(entity.Stock, dto.Stock);
        Assert.Equal(entity.RMSSId, dto.RMSSId);
        Assert.Equal(entity.vRMSSused, dto.vRMSSused);
    }

    [Fact]
    public void RawMatBatchDTO_ToEntity_MapsAllPublicFields()
    {
        RawMatBatchDTO dto = new RawMatBatchDTO
        {
            BatchId = 13,
            NameFound = "Citric Acid",
            SupplierFound = "Sigma",
            SupplierPartCodeFound = "C1909",
            NirOK = null,
            idIonOK = true,
            CFOFound = null,
            StatusForLiberation = false,
            Stock = 100,
            RMSSId = 8,
            vRMSSused = 4
        };

        RawMatBatchEntity entity = dto.ToEntity();

        Assert.Equal(dto.BatchId, entity.BatchId);
        Assert.Equal(dto.NameFound, entity.NameFound);
        Assert.Equal(dto.SupplierFound, entity.SupplierFound);
        Assert.Equal(dto.SupplierPartCodeFound, entity.SupplierPartCodeFound);
        Assert.Equal(dto.NirOK, entity.NirOK);
        Assert.Equal(dto.idIonOK, entity.idIonOK);
        Assert.Equal(dto.CFOFound, entity.CFOFound);
        Assert.Equal(dto.StatusForLiberation, entity.StatusForLiberation);
        Assert.Equal(dto.Stock, entity.Stock);
        Assert.Equal(dto.RMSSId, entity.RMSSId);
        Assert.Equal(dto.vRMSSused, entity.vRMSSused);
    }

    [Fact]
    public void RMSSEntity_ToDTO_MapsAllPublicFields()
    {
        RMSSEntity entity = new RMSSEntity
        {
            RMSSId = 21,
            Name = "Sodium Chloride",
            Supplier = "VWR",
            SupplierPartCode = "27810",
            NIR = true,
            IdIon = true,
            CFOtest = true,
            MaxCFO = 5,
            vRMSS = 3,
            inUse = true
        };

        RMSSDTOrg dto = entity.ToDTO();

        Assert.Equal(entity.RMSSId, dto.RMSSId);
        Assert.Equal(entity.Name, dto.Name);
        Assert.Equal(entity.Supplier, dto.Supplier);
        Assert.Equal(entity.SupplierPartCode, dto.SupplierPartCode);
        Assert.Equal(entity.NIR, dto.NIR);
        Assert.Equal(entity.IdIon, dto.IdIon);
        Assert.Equal(entity.CFOtest, dto.CFOtest);
        Assert.Equal(entity.MaxCFO, dto.MaxCFO);
        Assert.Equal(entity.vRMSS, dto.vRMSS);
        Assert.Equal(entity.inUse, dto.inUse);
    }

    [Fact]
    public void OldRMSSDTO_ToEntity_MapsArchivedSpecificationFields()
    {
        OldRMSSDTO dto = new OldRMSSDTO
        {
            IdGraveyard = 5,
            OriginRMSSId = 21,
            Name = "Archived material",
            Supplier = "Old supplier",
            SupplierPartCode = "OLD-1",
            NIR = false,
            IdIon = true,
            CFOtest = false,
            MaxCFO = null,
            vRMSS = 1,
            inUse = false
        };

        OldRMSSEntity entity = dto.ToEntity();

        Assert.Equal(dto.IdGraveyard, entity.IdGraveyard);
        Assert.Equal(dto.OriginRMSSId, entity.OriginRMSSId);
        Assert.Equal(dto.Name, entity.Name);
        Assert.Equal(dto.Supplier, entity.Supplier);
        Assert.Equal(dto.SupplierPartCode, entity.SupplierPartCode);
        Assert.Equal(dto.NIR, entity.NIR);
        Assert.Equal(dto.IdIon, entity.IdIon);
        Assert.Equal(dto.CFOtest, entity.CFOtest);
        Assert.Equal(dto.MaxCFO, entity.MaxCFO);
        Assert.Equal(dto.vRMSS, entity.vRMSS);
        Assert.Equal(dto.inUse, entity.inUse);
    }
}

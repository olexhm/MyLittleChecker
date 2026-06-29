namespace ML_RM_Checker.BLL.Exceptions;

public class RMSSNotFound: RMExceptions
{
    public RMSSNotFound(int key)
        : base($"RMSS with id {key} not found.", 404)
    {
    }
}

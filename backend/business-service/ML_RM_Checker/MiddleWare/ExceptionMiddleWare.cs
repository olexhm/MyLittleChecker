using ML_RM_Checker.BLL.Exceptions;

namespace ML_RM_Checker.MiddleWare
{
    public class ExceptionMiddleWare
    {
        private readonly RequestDelegate _next;
        public ExceptionMiddleWare(
            RequestDelegate next)
        { _next = next; }
        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (RMExceptions e)
            {
                var response = new
                {
                    e.Message,
                    e.StatusCode
                };

                context.Response.StatusCode = e.StatusCode;
                await context.Response.WriteAsJsonAsync(response);
            }
            
        }
    }
}

using System;
using System.Collections.Generic;
using System.Text;

namespace ML_RM_Checker.BLL.Exceptions
{
    public class RMExceptions : Exception
    {
        public int StatusCode { get; set; }

        public RMExceptions() : base("An error occurred or the request cannot be completed.")
        {
            StatusCode = 400;
        }

        public RMExceptions(string message, int statusCode = 400) : base(message)
        {
            StatusCode = statusCode;
        }
    }
}

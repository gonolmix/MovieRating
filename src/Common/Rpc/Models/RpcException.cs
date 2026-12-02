using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MovieRating.Common.Rpc.Models
{
    public class RpcException : Exception
    {
        public string Code { get; }

        public RpcException(string code, string message) : base(message)
        {
            Code = code;
        }
    }
}

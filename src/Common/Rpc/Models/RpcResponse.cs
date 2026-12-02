using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace MovieRating.Common.Rpc.Models
{
    public class RpcResponse
    {
        public string Id { get; set; } = string.Empty;
        public bool Success { get; set; }
        public JsonElement? Result { get; set; }
        public RpcError? Error { get; set; }
    }
}

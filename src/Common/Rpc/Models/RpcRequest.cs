using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace MovieRating.Common.Rpc.Models
{
    public class RpcRequest
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Method { get; set; } = string.Empty;
        public JsonElement? Params { get; set; }
    }
}

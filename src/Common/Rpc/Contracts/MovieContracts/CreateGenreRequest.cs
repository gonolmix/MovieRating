using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MovieRating.Common.Rpc.Contracts.MovieContracts
{
    public class CreateGenreRequest
    {
        public string Name { get; set; } = string.Empty;
    }
}

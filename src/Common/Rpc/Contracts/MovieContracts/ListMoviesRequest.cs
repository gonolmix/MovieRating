using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MovieRating.Common.Rpc.Contracts.MovieContracts
{
    public class ListMoviesRequest
    {
        public int Page { get; set; } = 1; 
        public int PageSize { get; set; } = 50;
    }
}

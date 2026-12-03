using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MovieRating.Common.Rpc.Contracts.ReviewContracts
{
    public class GetMovieRatingRequest
    {
        public int MovieId { get; set; }
    }
}

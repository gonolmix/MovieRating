using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MovieRating.Common.Rpc.Contracts.ReviewContracts
{
    public class MovieRatingDto
    {
        public int MovieId { get; set; }
        public double AverageScore { get; set; }
        public int ReviewsCount { get; set; }
    }
}

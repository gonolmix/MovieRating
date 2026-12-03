using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MovieRating.Common.Rpc.Contracts.ReviewContracts
{
    public class RatingDistributionDto
    {
        public int Score { get; set; }
        public int Count { get; set; }
    }
}

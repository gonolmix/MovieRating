using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MovieRating.Common.Rpc.Contracts.ReviewContracts
{
    public class TopReviewerDto
    {
        public int UserId { get; set; }
        public int ReviewsCount { get; set; }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MovieRating.Common.Rpc.Contracts.ReviewContracts
{
    public class CreateReviewRequest
    {
        public int MovieId { get; set; }
        public int UserId { get; set; }
        public int Score { get; set; }
        public string Comment { get; set; } = string.Empty;
    }
}

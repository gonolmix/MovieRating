using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MovieRating.Common.Rpc.Contracts.ReviewContracts
{
    public class MonthlyActivityDto
    {
        public string Month { get; set; } = string.Empty; // формат "2026-11"
        public int ReviewsCount { get; set; }
        public double AverageScore { get; set; }
    }
}

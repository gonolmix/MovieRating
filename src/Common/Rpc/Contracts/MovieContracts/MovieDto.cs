using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MovieRating.Common.Rpc.Contracts.MovieContracts
{
    public class MovieDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int ReleaseYear { get; set; }
        public string DirectorName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public List<string> Genres { get; set; } = new(); // Список названий жанров
    }
}

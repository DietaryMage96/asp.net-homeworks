using Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Dll.Repository
{
    public interface IMovieSuggestionRepository : IRepository<MovieSuggestion, int>
    {
        Task<List<MovieSuggestion>> GetByUserIdAsync(string userId);
        Task<int> SaveChangesAsync();
    }
}

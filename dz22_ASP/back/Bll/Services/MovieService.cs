using AutoMapper;
using Bll.DTO;
using BLL.DTO;
using Dll.Filters;
using Dll.Repository;
using Domain.Models;
using System.Linq.Expressions;
using static System.Net.WebRequestMethods;
using System.Linq.Expressions;

namespace Bll.Services
{
    public class MovieService
    {
        private readonly IMovieRepository _movieRepository;
        private readonly IMovieSessionRepository _sessionRepository;
        private readonly IMapper _mapper;

        public MovieService(
            IMovieRepository movieRepository,
            IMovieSessionRepository sessionRepository,
            IMapper mapper)
        {
            _movieRepository = movieRepository;
            _sessionRepository = sessionRepository;
            _mapper = mapper;
        }

        public async Task<MovieDto?> CreateAsync(CreateMovieDto dto)
        {
            if (dto == null) return null;

            var title = dto.Title.Trim();
            if (await _movieRepository.ExistsByTitleAsync(title))
            {
                return null;
            }

            var movie = _mapper.Map<Movie>(dto);
            movie.Title = title;
            movie.ShortDescription = (dto.ShortDescription ?? string.Empty).Trim();
            movie.IsPublished = false;

            await _movieRepository.Add(movie);
            await _movieRepository.SaveChangesAsync();

            return _mapper.Map<MovieDto>(movie);
        }

        public async Task<MovieDto?> GetByIdAsync(int id, bool includeUnpublished = false)
        {
            var movie = await _movieRepository.GetByIdAsync(id);
            if (movie == null || (!includeUnpublished && !movie.IsPublished))
            {
                return null;
            }

            return _mapper.Map<MovieDto>(movie);
        }

        public async Task<List<MovieDto>> GetAllAsync()
        {
            var movies = await _movieRepository.GetAllAsync();
            return _mapper.Map<List<MovieDto>>(movies);
        }

        public async Task<MovieDto?> UpdateAsync(int id, UpdateMovieDto dto)
        {
            if (dto == null) return null;

            var movie = await _movieRepository.GetByIdAsync(id);
            if (movie == null) return null;

            var currentTier = movie.RequiredTier;

            _mapper.Map(dto, movie);
            movie.Title = dto.Title.Trim();
            movie.ShortDescription = (dto.ShortDescription ?? string.Empty).Trim();
            movie.RequiredTier = currentTier;

            await _movieRepository.Update(movie);
            await _movieRepository.SaveChangesAsync();

            return _mapper.Map<MovieDto>(movie);
        }

        public async Task<ServiceResult<bool>> DeleteAsync(int id)
        {
            var movie = await _movieRepository.GetByIdAsync(id);
            if (movie == null)
            {
                return ServiceResult<bool>.Fail(404, $"Movie with id '{id}' was not found.");
            }

            var hasFutureSessions = await _sessionRepository.HasFutureSessionsAsync(id, DateTime.Now);
            if (hasFutureSessions)
            {
                return ServiceResult<bool>.Fail(409, "Cannot delete movie because it has upcoming sessions.");
            }

            var hasAnySessions = await _sessionRepository.HasAnySessionsAsync(id);
            if (hasAnySessions)
            {
                return ServiceResult<bool>.Fail(409, "Cannot delete movie because it has past sessions.");
            }

            await _movieRepository.Delete(movie);
            await _movieRepository.SaveChangesAsync();

            return ServiceResult<bool>.Ok(true, "Movie deleted.");
        }

        public async Task<PagedResult<MovieDto>> SearchMovieByFilterAsync(MovieFilter filter)
        {
            const int maxPageSize = 50;

            var page = filter.Page < 1 ? 1 : filter.Page;
            var pageSize = filter.PageSize < 1
                ? 10
                : (filter.PageSize > maxPageSize ? maxPageSize : filter.PageSize);

            var name = filter.Name?.Trim();
            var genre = filter.Genre?.Trim();
            var descr = filter.Descr?.Trim();
            var country = filter.Country?.Trim();
            var key = filter.Key?.Trim();

            Expression<Func<Movie, bool>> predicate = m =>
                (!filter.Id.HasValue || m.Id == filter.Id.Value) &&
                (string.IsNullOrEmpty(name) || m.Title.Contains(name)) &&
                (string.IsNullOrEmpty(genre) || (m.Genre != null && m.Genre.Contains(genre))) &&
                (!filter.Year.HasValue || m.ReleaseYear == filter.Year.Value) &&
                (string.IsNullOrEmpty(descr) || (m.Description != null && m.Description.Contains(descr))) &&
                (string.IsNullOrEmpty(country) || (m.Country != null && m.Country.Contains(country))) &&
                (string.IsNullOrEmpty(key) ||
                    m.Title.Contains(key) ||
                    (m.Description != null && m.Description.Contains(key)));

            var (movies, totalCount) = await _movieRepository.SearchByFilterAsync(predicate, page, pageSize);

            return new PagedResult<MovieDto>
            {
                Items = _mapper.Map<List<MovieDto>>(movies),
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }

        public async Task<bool> PublishAsync(int id)
        {
            var movie = await _movieRepository.GetByIdAsync(id);
            if (movie == null) return false;

            movie.IsPublished = true;
            await _movieRepository.Update(movie);
            await _movieRepository.SaveChangesAsync();
            return true;
        }

        public async Task<bool> UnpublishAsync(int id)
        {
            var movie = await _movieRepository.GetByIdAsync(id);
            if (movie == null) return false;

            movie.IsPublished = false;
            await _movieRepository.Update(movie);
            await _movieRepository.SaveChangesAsync();
            return true;
        }

        public async Task<List<MovieDto>> GetAvailableAsync(SubscriptionTier userTier)
        {
            var movies = await _movieRepository.GetAllAsync();
            var available = movies
                .Where(m => m.IsPublished && m.RequiredTier <= userTier)
                .ToList();

            return _mapper.Map<List<MovieDto>>(available);
        }

        public async Task<List<MovieDto>> GetDraftsAsync()
        {
            var drafts = await _movieRepository.GetDraftsAsync();
            return _mapper.Map<List<MovieDto>>(drafts);
        }
    }
}

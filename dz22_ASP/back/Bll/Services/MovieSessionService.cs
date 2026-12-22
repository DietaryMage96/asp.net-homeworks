using AutoMapper;
using Bll.DTO;
using Dll.Filters;
using Dll.Repository;
using Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Bll.Services
{
    public class MovieSessionService
    {
        private readonly IMovieSessionRepository _sessionRepository;
        private readonly IMovieRepository _movieRepository;
        private readonly IMapper _mapper;

        public MovieSessionService(
            IMovieSessionRepository sessionRepository,
            IMovieRepository movieRepository,
            IMapper mapper)
        {
            _sessionRepository = sessionRepository;
            _movieRepository = movieRepository;
            _mapper = mapper;
        }

        public async Task<ServiceResult<List<MovieSessionDto>>> GetByFilterAsync(MovieSessionFilter filter)
        {
            if (filter.MaxPrice.HasValue && filter.MaxPrice.Value < 0)
            {
                return ServiceResult<List<MovieSessionDto>>.Fail(400, "Max price cannot be negative.");
            }

            var sessions = await _sessionRepository.GetByFilterAsync(filter);
            return ServiceResult<List<MovieSessionDto>>.Ok(_mapper.Map<List<MovieSessionDto>>(sessions));
        }

        public async Task<List<MovieSessionDto>> GetUpcomingByMovieIdAsync(int movieId)
        {
            var sessions = await _sessionRepository.GetUpcomingByMovieIdAsync(movieId, DateTime.Now);
            return _mapper.Map<List<MovieSessionDto>>(sessions);
        }

        public async Task<MovieSessionDto?> GetByIdAsync(int id)
        {
            var session = await _sessionRepository.GetByIdAsync(id);
            return session == null ? null : _mapper.Map<MovieSessionDto>(session);
        }

        public async Task<ServiceResult<MovieSessionDto>> CreateAsync(CreateMovieSessionDto dto)
        {
            if (dto == null)
            {
                return ServiceResult<MovieSessionDto>.Fail(400, "Session data is required.");
            }

            var movieTitle = await _movieRepository.GetTitleByIdAsync(dto.MovieId);
            if (movieTitle == null)
            {
                return ServiceResult<MovieSessionDto>.Fail(404, $"Movie with id '{dto.MovieId}' was not found.");
            }

            if (dto.StartsAt <= DateTime.Now)
            {
                return ServiceResult<MovieSessionDto>.Fail(400, "Session start time must be in the future.");
            }

            var session = _mapper.Map<MovieSession>(dto);
            await _sessionRepository.Add(session);
            await _sessionRepository.SaveChangesAsync();

            var resultDto = _mapper.Map<MovieSessionDto>(session);
            resultDto.MovieTitle = movieTitle;

            return ServiceResult<MovieSessionDto>.Ok(resultDto, "Session created successfully.", 201);
        }

        public async Task<ServiceResult<MovieSessionDto>> UpdateAsync(int id, UpdateMovieSessionDto dto)
        {
            if (dto == null)
            {
                return ServiceResult<MovieSessionDto>.Fail(400, "Session data is required.");
            }

            var session = await _sessionRepository.GetByIdAsync(id);
            if (session == null)
            {
                return ServiceResult<MovieSessionDto>.Fail(404, $"Session with id '{id}' was not found.");
            }

            var movieTitle = await _movieRepository.GetTitleByIdAsync(dto.MovieId);
            if (movieTitle == null)
            {
                return ServiceResult<MovieSessionDto>.Fail(404, $"Movie with id '{dto.MovieId}' was not found.");
            }

            if (dto.StartsAt != session.StartsAt && dto.StartsAt <= DateTime.Now)
            {
                return ServiceResult<MovieSessionDto>.Fail(400, "New session start time must be in the future.");
            }

            if (session.MovieId != dto.MovieId)
            {
                session.Movie = null!;
            }

            _mapper.Map(dto, session);
            await _sessionRepository.Update(session);
            await _sessionRepository.SaveChangesAsync();

            var resultDto = _mapper.Map<MovieSessionDto>(session);
            resultDto.MovieTitle = movieTitle;

            return ServiceResult<MovieSessionDto>.Ok(resultDto, "Session updated successfully.");
        }

        public async Task<ServiceResult<bool>> DeleteAsync(int id)
        {
            var session = await _sessionRepository.GetByIdAsync(id);
            if (session == null)
            {
                return ServiceResult<bool>.Fail(404, $"Session with id '{id}' was not found.");
            }

            await _sessionRepository.Delete(session);
            await _sessionRepository.SaveChangesAsync();

            return ServiceResult<bool>.Ok(true, "Session deleted successfully.");
        }
    }
}

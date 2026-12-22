using AutoMapper;
using Bll.DTO;
using Dll.Repository;
using Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace Bll.Services
{
    public class MovieSuggestionService
    {
        private readonly IMovieSuggestionRepository _suggestionRepository;
        private readonly IMapper _mapper;

        public MovieSuggestionService(
            IMovieSuggestionRepository suggestionRepository,
            IMapper mapper)
        {
            _suggestionRepository = suggestionRepository;
            _mapper = mapper;
        }

        public async Task<List<MovieSuggestionDto>> GetAllAsync()
        {
            var items = await _suggestionRepository.GetAllAsync();
            return _mapper.Map<List<MovieSuggestionDto>>(items);
        }

        public async Task<List<MovieSuggestionDto>> GetMyAsync(string userId)
        {
            var items = await _suggestionRepository.GetByUserIdAsync(userId);
            return _mapper.Map<List<MovieSuggestionDto>>(items);
        }

        public async Task<ServiceResult<MovieSuggestionDto>> CreateAsync(
            string userId,
            string? userName,
            CreateMovieSuggestionDto dto)
        {
            if (dto == null)
            {
                return ServiceResult<MovieSuggestionDto>.Fail(400, "Suggestion data is required.");
            }

            var trimmedTitle = (dto.Title ?? string.Empty).Trim();
            if (trimmedTitle.Length < 2 || trimmedTitle.Length > 100)
            {
                return ServiceResult<MovieSuggestionDto>.Fail(
                    400,
                    "Title must be between 2 and 100 characters after trimming.");
            }

            var suggestion = new MovieSuggestion
            {
                Title = trimmedTitle,
                Status = MovieSuggestionStatus.Pending,
                UserId = userId,
                CreatedAtUtc = DateTime.UtcNow
            };

            await _suggestionRepository.Add(suggestion);
            await _suggestionRepository.SaveChangesAsync();

            var resultDto = _mapper.Map<MovieSuggestionDto>(suggestion);
            resultDto.CreatedByUserName = userName ?? string.Empty;

            return ServiceResult<MovieSuggestionDto>.Ok(resultDto, "Suggestion submitted successfully.", 201);
        }

        public async Task<ServiceResult<MovieSuggestionDto>> UpdateStatusAsync(
            int id,
            string reviewerUserId,
            string? reviewerUserName,
            UpdateMovieSuggestionStatusDto dto)
        {
            if (dto == null ||
                (dto.Status != MovieSuggestionStatus.Approved && dto.Status != MovieSuggestionStatus.Rejected))
            {
                return ServiceResult<MovieSuggestionDto>.Fail(
                    400,
                    "Status must be either 'Approved' or 'Rejected'.");
            }

            var suggestion = await _suggestionRepository.GetByIdAsync(id);
            if (suggestion == null)
            {
                return ServiceResult<MovieSuggestionDto>.Fail(
                    404,
                    $"Movie suggestion with id '{id}' was not found.");
            }

            if (suggestion.Status != MovieSuggestionStatus.Pending)
            {
                return ServiceResult<MovieSuggestionDto>.Fail(
                    409,
                    $"A decision has already been made for this suggestion (current status: {suggestion.Status}).");
            }

            suggestion.Status = dto.Status;
            suggestion.ReviewedByUserId = reviewerUserId;
            suggestion.ReviewedAtUtc = DateTime.UtcNow;

            await _suggestionRepository.Update(suggestion);
            await _suggestionRepository.SaveChangesAsync();

            var resultDto = _mapper.Map<MovieSuggestionDto>(suggestion);
            resultDto.ReviewedByUserName = reviewerUserName;

            return ServiceResult<MovieSuggestionDto>.Ok(resultDto, $"Suggestion {dto.Status.ToString().ToLower()}.");
        }
    }
}

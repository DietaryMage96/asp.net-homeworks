using AutoMapper;
using Bll.DTO;
using BLL.DTO;
using Dll.Repository;
using Domain.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using System.Text.Json.Serialization;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json.Serialization;

namespace Bll.Services
{
    public class TmdbService(
        IHttpClientFactory httpClientFactory,
        IMovieRepository movieRepository,
        IConfiguration configuration,
        IMapper mapper,
        ILogger<TmdbService> logger)
    {
        private const string PosterBaseUrl = "https://image.tmdb.org/t/p/w500";

        public async Task<ServiceResult<List<TmdbMovieDto>>> SearchMoviesAsync(string query)
        {
            var trimmed = (query ?? "").Trim();
            if (trimmed.Length < 2)
                return ServiceResult<List<TmdbMovieDto>>.Fail(400, "Query must be at least 2 characters.");

            var apiKey = configuration["TMDB:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                logger.LogError("TMDB:ApiKey is missing.");
                return ServiceResult<List<TmdbMovieDto>>.Fail(500, "TMDB API key is not configured.");
            }

            try
            {
                var client = httpClientFactory.CreateClient("Tmdb");
                var url = $"search/movie?api_key={Uri.EscapeDataString(apiKey)}&query={Uri.EscapeDataString(trimmed)}";
                var response = await client.GetAsync(url);

                if (!response.IsSuccessStatusCode)
                {
                    logger.LogError("TMDB search error: {StatusCode} for {Query}", (int)response.StatusCode, trimmed);
                    return ServiceResult<List<TmdbMovieDto>>.Fail(502, "TMDB service returned an error.");
                }

                var json = await response.Content.ReadAsStringAsync();
                var data = JsonSerializer.Deserialize<TmdbSearchResponse>(json);

                var movies = (data?.Results ?? new()).Select(m => new TmdbMovieDto
                {
                    TmdbId = m.Id,
                    Title = m.Title ?? "",
                    Year = ParseYear(m.ReleaseDate),
                    Description = m.Overview ?? "",
                    PosterUrl = string.IsNullOrEmpty(m.PosterPath) ? "" : PosterBaseUrl + m.PosterPath
                }).ToList();

                return ServiceResult<List<TmdbMovieDto>>.Ok(movies);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                logger.LogError(ex, "TMDB search failed for {Query}", trimmed);
                return ServiceResult<List<TmdbMovieDto>>.Fail(502, "TMDB service is unavailable.");
            }
        }

        public async Task<ServiceResult<TmdbImportResultDto>> ImportMovieAsync(int tmdbId, string? adminUserId)
        {
            if (tmdbId <= 0)
                return ServiceResult<TmdbImportResultDto>.Fail(400, "Invalid TmdbId.");

            var existing = await movieRepository.GetByTmdbIdAsync(tmdbId);
            if (existing != null)
            {
                return ServiceResult<TmdbImportResultDto>.Ok(
                    new TmdbImportResultDto { AlreadyImported = true, Movie = mapper.Map<MovieDto>(existing) },
                    "Movie already imported.");
            }

            var apiKey = configuration["TMDB:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                logger.LogError("TMDB:ApiKey is missing.");
                return ServiceResult<TmdbImportResultDto>.Fail(500, "TMDB API key is not configured.");
            }

            try
            {
                var client = httpClientFactory.CreateClient("Tmdb");
                var response = await client.GetAsync($"movie/{tmdbId}?api_key={Uri.EscapeDataString(apiKey)}");

                if (!response.IsSuccessStatusCode)
                {
                    logger.LogError("TMDB import error: {StatusCode} for {TmdbId}", (int)response.StatusCode, tmdbId);
                    return ServiceResult<TmdbImportResultDto>.Fail(502, "Could not fetch movie from TMDB.");
                }

                var json = await response.Content.ReadAsStringAsync();
                var m = JsonSerializer.Deserialize<TmdbMovieDetails>(json);
                if (m == null || string.IsNullOrWhiteSpace(m.Title))
                    return ServiceResult<TmdbImportResultDto>.Fail(502, "Invalid data from TMDB.");

                var overview = m.Overview ?? "";
                var movie = new Movie
                {
                    TmdbId = m.Id,
                    Title = m.Title.Trim(),
                    Description = overview,
                    ShortDescription = overview.Length > 300 ? overview[..297] + "..." : overview,
                    DurationMinutes = m.Runtime > 0 ? m.Runtime : 90,
                    ReleaseYear = ParseYear(m.ReleaseDate) ?? 0,
                    Rating = Math.Round(m.VoteAverage, 1),
                    Genre = m.Genres?.FirstOrDefault()?.Name ?? "Unknown",
                    Country = m.ProductionCountries?.FirstOrDefault()?.Name ?? "Unknown",
                    PosterUrl = string.IsNullOrEmpty(m.PosterPath) ? "" : PosterBaseUrl + m.PosterPath,
                    FilmUrl = "",
                    IsPublished = true,
                    RequiredTier = SubscriptionTier.Free,
                    UserId = adminUserId,
                    Comments = new List<MovieComment>()
                };

                await movieRepository.Add(movie);
                await movieRepository.SaveChangesAsync();

                return ServiceResult<TmdbImportResultDto>.Ok(
                    new TmdbImportResultDto { AlreadyImported = false, Movie = mapper.Map<MovieDto>(movie) },
                    "Movie imported successfully.",
                    201);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                logger.LogError(ex, "TMDB import failed for {TmdbId}", tmdbId);
                return ServiceResult<TmdbImportResultDto>.Fail(502, "TMDB service is unavailable.");
            }
        }

        private static int? ParseYear(string? date) =>
            date is { Length: >= 4 } && int.TryParse(date[..4], out var year) ? year : null;

        private class TmdbSearchResponse
        {
            [JsonPropertyName("results")]
            public List<TmdbMovieItem> Results { get; set; } = new();
        }

        private class TmdbMovieItem
        {
            [JsonPropertyName("id")] public int Id { get; set; }
            [JsonPropertyName("title")] public string? Title { get; set; }
            [JsonPropertyName("release_date")] public string? ReleaseDate { get; set; }
            [JsonPropertyName("overview")] public string? Overview { get; set; }
            [JsonPropertyName("poster_path")] public string? PosterPath { get; set; }
        }

        private class TmdbMovieDetails : TmdbMovieItem
        {
            [JsonPropertyName("runtime")] public int Runtime { get; set; }
            [JsonPropertyName("vote_average")] public double VoteAverage { get; set; }
            [JsonPropertyName("genres")] public List<TmdbName>? Genres { get; set; }
            [JsonPropertyName("production_countries")] public List<TmdbName>? ProductionCountries { get; set; }
        }

        private class TmdbName
        {
            [JsonPropertyName("name")] public string Name { get; set; } = "";
        }
    }
}

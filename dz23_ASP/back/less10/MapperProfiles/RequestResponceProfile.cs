using AutoMapper;
using Bll.DTO;
using BLL.DTO;
using Domain.Models;
using less10.Contracts;
using less10.DTOs;

namespace less10.MapperProfiles
{
    public class RequestResponceProfile : Profile
    {
        public RequestResponceProfile()
        {
            CreateMap<CreateMovieRequest, CreateMovieDto>();
            CreateMap<UpdateMovieRequest, UpdateMovieDto>();
            CreateMap<MovieDto, MovieResponse>();

            CreateMap<IdentityRegisterRequest, RegisterUserDto>();
            CreateMap<LoginRequest, LoginUserDto>();
            CreateMap<UserDto, UserResponse>();

            CreateMap<CreateMovieCommentRequest, CreateMovieCommentDto>();
            CreateMap<UpdateMovieCommentRequest, UpdateMovieCommentDto>();
            CreateMap<MovieCommentDto, MovieCommentResponse>();

            CreateMap<IdentityLoginRequest, LoginUserDto>();

            CreateMap<LoginResponce, LoginResponceDTO>().ReverseMap();

            CreateMap<ChangePasswordRequest, ChangePasswordDto>().ReverseMap();

            CreateMap<SubscriptionPlanDto, SubscriptionPlanResponse>();
            CreateMap<UserSubscriptionDto, UserSubscriptionResponse>();

            CreateMap<ClubMemberProfileDto, ClubMemberProfileResponse>();

            CreateMap<CreateMovieSessionRequest, CreateMovieSessionDto>();
            CreateMap<UpdateMovieSessionRequest, UpdateMovieSessionDto>();
            CreateMap<MovieSessionDto, MovieSessionResponse>();

            CreateMap<CreateMovieSuggestionRequest, CreateMovieSuggestionDto>();
            CreateMap<UpdateMovieSuggestionStatusRequest, UpdateMovieSuggestionStatusDto>();
            CreateMap<MovieSuggestionDto, MovieSuggestionResponse>();

            CreateMap<UserProfileDto, UserProfileResponse>();
            CreateMap<UpdateProfileRequest, UpdateProfileDto>();
            CreateMap<AdminUserDto, AdminUserResponse>();

            CreateMap<TmdbMovieDto, TmdbMovieResponse>();
        }
    }
}

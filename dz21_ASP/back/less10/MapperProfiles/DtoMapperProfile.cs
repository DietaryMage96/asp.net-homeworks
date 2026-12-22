using AutoMapper;
using Bll.DTO;
using BLL.DTO;
using Domain.Models;
using less10.DTOs;

namespace less10.MapperProfiles
{
    public class DtoMapperProfile : Profile
    {
        public DtoMapperProfile()
        {
            CreateMap<CreateMovieDto, Movie>();
            CreateMap<UpdateMovieDto, Movie>();
            CreateMap<Movie, MovieDto>();

            CreateMap<RegisterUserDto, User>()
                 .ForMember(dest => dest.UserName, opt => opt.MapFrom(src => src.Login.Trim()))
                 .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.Email.Trim()))
                 .ForMember(dest => dest.DisplayName, opt => opt.MapFrom(src => src.DisplayName.Trim()))
                 .ForMember(dest => dest.City, opt => opt.MapFrom(src => src.City.Trim()))
                 .ForMember(dest => dest.FavoriteGenre, opt => opt.MapFrom(src => src.FavoriteGenre.Trim()));

            CreateMap<User, ClubMemberProfileDto>();

            CreateMap<User, UserDto>()
                .ForMember(dest => dest.Login, opt => opt.MapFrom(src => src.UserName ?? string.Empty));

            CreateMap<CreateMovieCommentDto, MovieComment>();
            CreateMap<UpdateMovieCommentDto, MovieComment>();
            CreateMap<MovieComment, MovieCommentDto>();

            CreateMap<SubscriptionPlan, SubscriptionPlanDto>();

            CreateMap<CreateMovieSessionDto, MovieSession>()
                .ForMember(dest => dest.HallName, opt => opt.MapFrom(src => src.HallName.Trim()));

            CreateMap<UpdateMovieSessionDto, MovieSession>()
                .ForMember(dest => dest.HallName, opt => opt.MapFrom(src => src.HallName.Trim()));

            CreateMap<MovieSession, MovieSessionDto>()
                .ForMember(dest => dest.MovieTitle, opt => opt.MapFrom(src => src.Movie != null ? src.Movie.Title : string.Empty));

            CreateMap<CreateMovieSuggestionDto, MovieSuggestion>()
                .ForMember(dest => dest.Title, opt => opt.MapFrom(src => src.Title.Trim()));

            CreateMap<MovieSuggestion, MovieSuggestionDto>()
                .ForMember(dest => dest.CreatedByUserName, opt => opt.MapFrom(src => src.User != null ? src.User.UserName ?? string.Empty : string.Empty))
                .ForMember(dest => dest.ReviewedByUserName, opt => opt.MapFrom(src => src.ReviewedByUser != null ? src.ReviewedByUser.UserName : null));


            CreateMap<User, UserProfileDto>()
                .ForMember(dest => dest.Login, opt => opt.MapFrom(src => src.UserName ?? string.Empty))
                .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.Email ?? string.Empty));

            CreateMap<User, AdminUserDto>()
                .ForMember(dest => dest.Login, opt => opt.MapFrom(src => src.UserName ?? string.Empty))
                .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.Email ?? string.Empty));
        }
    }
}

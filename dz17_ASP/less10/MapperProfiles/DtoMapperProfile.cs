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

            CreateMap<CreateMovieCommentDto, MovieComment>();
            CreateMap<UpdateMovieCommentDto, MovieComment>();
            CreateMap<MovieComment, MovieCommentDto>();

            CreateMap<SubscriptionPlan, SubscriptionPlanDto>();
        }
    }
}

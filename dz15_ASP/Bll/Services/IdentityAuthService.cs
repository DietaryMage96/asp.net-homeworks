using AutoMapper;
using Bll.DTO;
using BLL.DTO;
using Dll.Repository;
using Domain.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace Bll.Services
{
    public class IdentityAuthService
    {
        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;
        private readonly JwtTokenService _jwtTokenService;
        private readonly IRefreshTokenRepository _refreshTokenRepository;
        private readonly IMapper _mapper;
        public IdentityAuthService(
            UserManager<User> userManager,
            SignInManager<User> signInManager,
            IMapper mapper,
            JwtTokenService jwtTokenService,
            IRefreshTokenRepository refreshTokenRepository)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _mapper = mapper;
            _jwtTokenService = jwtTokenService;
            _refreshTokenRepository = refreshTokenRepository;
        }

        public async Task<bool> CreateAsync(RegisterUserDto dto)
        {
            if (dto == null) return false;

            var existingUser = await _userManager.FindByNameAsync(dto.Login)
                       ?? await _userManager.FindByEmailAsync(dto.Login);
            if (existingUser != null) return false;

            var user = _mapper.Map<User>(dto);

            user.UserName = dto.Login;
            user.Email = dto.Login;
            user.DisplayName = dto.Name ?? dto.Login;
            user.PhotoPath ??= string.Empty;

            var result = await _userManager.CreateAsync(user, dto.Pass);
            if (!result.Succeeded) return false;

            await _userManager.AddToRoleAsync(user, "User");
            return result.Succeeded;
        }

        public async Task<LoginResponceDTO> LoginAsync(LoginUserDto loginDto)
        {
            var user = await _userManager.FindByEmailAsync(loginDto.Login)
               ?? await _userManager.FindByNameAsync(loginDto.Login);
            if (user == null)
            {
                return null;
            }

            var result = await _signInManager.CheckPasswordSignInAsync(user, loginDto.Pass, true);
            if (!result.Succeeded)
            {
                return null;
            }

            return await CreateSessionAsync(user);
        }

        //public async Task<UserDto?> LoginAsyncOld(LoginUserDto request)
        //{
        //    if (request == null) return null;

        //    var user = await _userManager.FindByNameAsync(request.Login);
        //    if (user == null) return null;

        //    bool isPasswordValid = await _userManager.CheckPasswordAsync(user, request.Pass);
        //    if (!isPasswordValid) return null;

        //    return _mapper.Map<UserDto>(user);
        //}

        public async Task<UserDto?> GetByIdAsync(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return null;

            return _mapper.Map<UserDto>(user);
        }

        public async Task<List<UserDto>> GetAllAsync()
        {
            var users = await _userManager.Users.ToListAsync();
            return _mapper.Map<List<UserDto>>(users);
        }

        public async Task<bool> ValidateUserCredentialsAsync(LoginUserDto loginDto)
        {
            if (loginDto == null) return false;

            var user = await _userManager.FindByNameAsync(loginDto.Login);
            if (user == null) return false;

            //return await _userManager.CheckPasswordAsync(user, loginDto.Pass);
            var result = await _signInManager.CheckPasswordSignInAsync(user, loginDto.Pass, false);
            return result.Succeeded;
        }

        public async Task<bool> ChangePasswordAsync(string userId, ChangePasswordDto changePasswordDto)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return false;
            var result = await _userManager.ChangePasswordAsync(user, changePasswordDto.CurrentPassword, changePasswordDto.NewPassword);
            return result.Succeeded;
        }

        private async Task<LoginResponceDTO> CreateSessionAsync(User user)
        {
            var roles = await _userManager.GetRolesAsync(user);
            var claims = await _userManager.GetClaimsAsync(user);
            var responce = _jwtTokenService.CreateToken(user, roles.FirstOrDefault() ?? "User", claims);
            var refreshToken = _jwtTokenService.GenerateRefreshToken();
            var session = new RefreshToken
            {
                TokenHash = _jwtTokenService.HashRefreshToken(refreshToken),
                ExpiresAtUtc = DateTime.UtcNow.AddDays(7),
                UserId = user.Id,
                SecurityStamp = await _userManager.GetSecurityStampAsync(user)
            };
            await _refreshTokenRepository.AddAsync(session);
            responce.RefreshToken = refreshToken;
            responce.RefreshTokenExpiresAtUtc = session.ExpiresAtUtc;
            return responce;
        }
        public async Task<LoginResponceDTO?> RefreshTokenAsync(string refreshToken)
        {
            var hashedToken = _jwtTokenService.HashRefreshToken(refreshToken);

            var existingToken = await _refreshTokenRepository.GetByHashAsync(hashedToken);
            if (existingToken == null || existingToken.RevokeAtUtc != null || existingToken.ExpiresAtUtc <= DateTime.UtcNow)
            {
                return null;
            }

            var user = await _userManager.FindByIdAsync(existingToken.UserId);
            if (user == null)
            {
                return null;
            }

            var stamp = await _userManager.GetSecurityStampAsync(user);
            if(stamp != existingToken.SecurityStamp)
            {
                return null;
            }
            if(await _userManager.IsLockedOutAsync(user))
            {
                return null;
            }
            if(await _signInManager.CanSignInAsync(user) == false)
            {
                return null;
            }
            var newRefreshToken = _jwtTokenService.GenerateRefreshToken();
            var newHashedToken = _jwtTokenService.HashRefreshToken(newRefreshToken);

            var tokenRotated = await _refreshTokenRepository.RotateToken(hashedToken, newHashedToken);
            if (!tokenRotated)
            {
                return null;
            }

            var roles = await _userManager.GetRolesAsync(user);
            var claims = await _userManager.GetClaimsAsync(user);
            var responce = _jwtTokenService.CreateToken(user, roles.FirstOrDefault() ?? "User", claims);
            responce.RefreshToken = newRefreshToken;
            responce.RefreshTokenExpiresAtUtc = existingToken.ExpiresAtUtc;

            return responce;
        }

        public async Task LogoutAsync(string token)
        {
            var hashedToken = _jwtTokenService.HashRefreshToken(token);
            await _refreshTokenRepository.RevokeAsync(hashedToken);
        }
    }
}

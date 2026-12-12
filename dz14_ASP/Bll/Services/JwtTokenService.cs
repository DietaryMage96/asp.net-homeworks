using Bll.DTO;
using BLL.DTO;
using Domain.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Bll.Services
{
    public class JwtTokenService(IConfiguration configuration)
    {
        public LoginResponceDTO CreateToken(User user, string role, IEnumerable<Claim>? userClaims = null)
        {
            var expires = DateTime.UtcNow.AddMinutes(int.Parse(configuration["Jwt:expiresMinutes"]));
            var claims = new List<Claim>
            {
                new("MyClaim", "DATA"),
                new(JwtRegisteredClaimNames.Sub, user.Id),
                new(JwtRegisteredClaimNames.UniqueName, user.UserName ?? string.Empty),
                new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new(ClaimTypes.Role, role)
            };
            if (userClaims != null)
            {
                claims.AddRange(userClaims);
            }
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["JWT:key"]!));
            var credential = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: configuration["Jwt:issuer"],
                audience: configuration["Jwt:audience"],
                claims: claims,
                expires: expires,
                signingCredentials: credential
                );

            var tokenString = new JwtSecurityTokenHandler().WriteToken(token);
            return new LoginResponceDTO() { AccessToken = tokenString, ExpiresAtUtc = expires};
        }

        public string GenerateRefreshToken()
        {
            var randomBytes = new byte[32];
            using (var rng = System.Security.Cryptography.RandomNumberGenerator.Create())
            {
                rng.GetBytes(randomBytes);
            }
            return Convert.ToHexString(randomBytes);
        }

        public string HashRefreshToken(string refreshToken)
        {
            using (var sha256 = System.Security.Cryptography.SHA256.Create())
            {
                var bytes = Encoding.UTF8.GetBytes(refreshToken);
                var hash = sha256.ComputeHash(bytes);
                return Convert.ToHexString(hash);
            }
        }
    }
}

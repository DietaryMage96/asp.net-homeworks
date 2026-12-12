using Dll.Context;
using Domain.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace Dll.Repository
{
    public class RefreshTokenRepository(AppDbContext context) : IRefreshTokenRepository
    {
        public Task AddAsync(RefreshToken refreshToken)
        {
            context.Add(refreshToken);
            return context.SaveChangesAsync();
        }

        public async Task<RefreshToken?> GetByHashAsync(string hash) => await context.RefreshTokens.FirstOrDefaultAsync(x => x.TokenHash == hash);
        public async Task RevokeAsync(string hash)    
        {
            var refreshToken = await context.RefreshTokens.FirstOrDefaultAsync(x => x.TokenHash == hash);
            if (refreshToken != null)
            {
                refreshToken.RevokeAtUtc = DateTime.UtcNow;
                await context.SaveChangesAsync();
            }
        }

        public async Task<bool> RotateToken(string oldTokenHash, string newHash)
        {
            var count = await context.RefreshTokens.Where(x => x.TokenHash == oldTokenHash
                && x.RevokeAtUtc == null
                && x.ExpiresAtUtc > DateTime.UtcNow).ExecuteUpdateAsync(x => x.SetProperty(y => y.TokenHash, newHash));

            return count > 0;
        }
    }
}

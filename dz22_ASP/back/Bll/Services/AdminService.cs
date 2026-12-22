using AutoMapper;
using Bll.DTO;
using Domain.Models;
using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace Bll.Services
{
    public class AdminService(
        UserManager<User> userManager,
        RoleManager<IdentityRole> roleManager,
        IMapper mapper)
    {
        public async Task<List<AdminUserDto>> GetAllUsersAsync()
        {
            var users = await userManager.Users.ToListAsync();
            var list = new List<AdminUserDto>();

            foreach (var user in users)
            {
                var dto = mapper.Map<AdminUserDto>(user);
                dto.Roles = (await userManager.GetRolesAsync(user)).ToList();
                dto.IsLockedOut = await userManager.IsLockedOutAsync(user);
                list.Add(dto);
            }

            return list;
        }

        public async Task<List<AdminUserDto>> SearchUsersAsync(string query)
        {
            var q = (query ?? "").Trim().ToLower();
            var users = await userManager.Users
                .Where(u =>
                    (u.UserName != null && u.UserName.ToLower().Contains(q)) ||
                    (u.Email != null && u.Email.ToLower().Contains(q)) ||
                    u.DisplayName.ToLower().Contains(q))
                .ToListAsync();

            var list = new List<AdminUserDto>();
            foreach (var user in users)
            {
                var dto = mapper.Map<AdminUserDto>(user);
                dto.Roles = (await userManager.GetRolesAsync(user)).ToList();
                dto.IsLockedOut = await userManager.IsLockedOutAsync(user);
                list.Add(dto);
            }

            return list;
        }

        public async Task<AdminUserDto?> GetUserByIdAsync(string id)
        {
            var user = await userManager.FindByIdAsync(id);
            if (user == null) return null;

            var dto = mapper.Map<AdminUserDto>(user);
            dto.Roles = (await userManager.GetRolesAsync(user)).ToList();
            dto.IsLockedOut = await userManager.IsLockedOutAsync(user);
            return dto;
        }

        public async Task<string?> AddRoleAsync(string userId, string roleName)
        {
            var user = await userManager.FindByIdAsync(userId);
            if (user == null) return "User not found";

            var role = roleName.Trim();
            if (!await roleManager.RoleExistsAsync(role)) return "Role not found";

            var result = await userManager.AddToRoleAsync(user, role);
            if (!result.Succeeded) return "Could not add role";

            return null;
        }

        public async Task<string?> RemoveRoleAsync(string userId, string roleName)
        {
            var user = await userManager.FindByIdAsync(userId);
            if (user == null) return "User not found";

            var role = roleName.Trim();
            if (!await userManager.IsInRoleAsync(user, role)) return "User does not have this role";

            var result = await userManager.RemoveFromRoleAsync(user, role);
            if (!result.Succeeded) return "Could not remove role";

            return null;
        }
        public async Task<string?> LockUserAsync(string userId, string currentAdminId, int? days = null)
        {
            var user = await userManager.FindByIdAsync(userId);
            if (user == null) return "User not found";

            if (user.Id == currentAdminId) return "You cannot lock yourself";

            await userManager.SetLockoutEnabledAsync(user, true);

            var lockoutEnd = days.HasValue && days.Value > 0
                ? DateTime.UtcNow.AddDays(days.Value)
                : DateTime.MaxValue;

            var result = await userManager.SetLockoutEndDateAsync(user, lockoutEnd);
            if (!result.Succeeded) return "Could not lock user";

            return null;
        }

        public async Task<string?> UnlockUserAsync(string userId)
        {
            var user = await userManager.FindByIdAsync(userId);
            if (user == null) return "User not found";

            var result = await userManager.SetLockoutEndDateAsync(user, null);
            if (!result.Succeeded) return "Could not unlock user";

            await userManager.ResetAccessFailedCountAsync(user);
            return null;
        }
    }
}

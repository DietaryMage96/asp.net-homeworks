using Bll.DTO;
using Domain.Models;
using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Text;

namespace Bll.Services
{
    public class IdentitySeeder(RoleManager<IdentityRole> roleManager, UserManager<User> userManager)
    {
        public async Task SeedRolesAsync()
        {
            if (!await roleManager.RoleExistsAsync("User"))
            {
                await roleManager.CreateAsync(new IdentityRole("User"));
            }

            if (!await roleManager.RoleExistsAsync("Manager"))
            {
                await roleManager.CreateAsync(new IdentityRole("Manager"));
            }

            if (!await roleManager.RoleExistsAsync("Admin"))
            {
                await roleManager.CreateAsync(new IdentityRole("Admin"));
            }

            if (!await roleManager.RoleExistsAsync("Artur"))
            {
                await roleManager.CreateAsync(new IdentityRole("Artur"));
            }

            if (await userManager.FindByNameAsync("Admin") == null)
            {
                var admin = new User
                {
                    UserName = "admin",
                    Email = "admin@example.com",
                    EmailConfirmed = true,
                    DisplayName = "Administrator",
                    PhotoPath = string.Empty
                };

                var result = await userManager.CreateAsync(admin, "Admin123!");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(admin, "Admin");
                    await userManager.AddClaimAsync(admin, new Claim("permission", "movies.publish"));
                }
            }

            if (await userManager.FindByNameAsync("Manager") == null)
            {
                var admin = new User
                {
                    UserName = "Manager",
                    Email = "Manager@example.com",
                    EmailConfirmed = true,
                    DisplayName = "Manager",
                    PhotoPath = string.Empty
                };

                var result = await userManager.CreateAsync(admin, "Manager123!");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(admin, "Manager");
                    await userManager.AddClaimAsync(admin, new Claim("permission", "movies.publish"));
                }
            }
        }
    }
}

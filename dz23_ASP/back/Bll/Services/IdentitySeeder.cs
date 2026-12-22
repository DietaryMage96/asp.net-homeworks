using Bll.DTO;
using Dll.Context;
using Domain.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Text;

namespace Bll.Services
{
    public class IdentitySeeder(RoleManager<IdentityRole> roleManager, UserManager<User> userManager, AppDbContext context)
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

        public async Task SeedSubscriptionPlansAsync()
        {
            if (!await context.SubscriptionPlans.AnyAsync())
            {
                context.SubscriptionPlans.AddRange(
                    new SubscriptionPlan
                    {
                        Name = "Free",
                        Description = "Access to free films in the catalog",
                        Tier = SubscriptionTier.Free,
                        Price = 0m,
                        DurationDays = 0
                    },
                    new SubscriptionPlan
                    {
                        Name = "Standard",
                        Description = "Access to free and standard content for 30 days",
                        Tier = SubscriptionTier.Standard,
                        Price = 149m,
                        DurationDays = 30
                    },
                    new SubscriptionPlan
                    {
                        Name = "Premium",
                        Description = "Full access to all premieres and exclusives for 30 days",
                        Tier = SubscriptionTier.Premium,
                        Price = 249m,
                        DurationDays = 30
                    }
                );

                await context.SaveChangesAsync();
            }
        }
    }
}

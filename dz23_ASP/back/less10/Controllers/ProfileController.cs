using AutoMapper;
using Bll.DTO;
using Bll.Services;
using FluentValidation;
using less10.Contracts;
using less10.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Serilog;
using System.Security.Claims;

namespace less10.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ProfileController(IdentityAuthService _identityAuthService, IMapper mapper) : ControllerBase
    {
        [HttpGet("GetUser")]
        public async Task<IActionResult> GetCurrentUser()
        {
            var userId = User.FindFirst("sub")?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var user = await _identityAuthService.GetProfileWithRolesAsync(userId);
            if (user == null) return NotFound();

            return Ok(mapper.Map<UserProfileResponse>(user));
        }

        [HttpPut("UpdateProfile")]
        public async Task<IActionResult> UpdateProfile(
            [FromBody] UpdateProfileRequest request,
            [FromServices] IValidator<UpdateProfileRequest> validator)
        {
            var userId = User.FindFirst("sub")?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var validationResult = await validator.ValidateAsync(request);
            if (!validationResult.IsValid) return BadRequest(validationResult.Errors);

            var dto = mapper.Map<UpdateProfileDto>(request);
            var updated = await _identityAuthService.UpdateProfileAsync(userId, dto);
            if (updated == null) return BadRequest("Could not update profile");

            return Ok(mapper.Map<UserProfileResponse>(updated));
        }

        [HttpPut("ChangePassword")]
        public async Task<IActionResult> ChangePassword(
            [FromBody] ChangePasswordRequest request,
            [FromServices] IValidator<ChangePasswordRequest> validator)
        {
            var userId = User.FindFirst("sub")?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var validationResult = await validator.ValidateAsync(request);
            if (!validationResult.IsValid)
            {
                Log.Warning("Invalid password data sent by {UserName}", User.Identity?.Name);
                return BadRequest(validationResult.Errors);
            }

            var changePasswordDto = mapper.Map<ChangePasswordDto>(request);
            var result = await _identityAuthService.ChangePasswordAsync(userId, changePasswordDto);
            if (!result)
            {
                Log.Warning("Password change failed for {UserName}", User.Identity?.Name);
                return BadRequest("Wrong current password or invalid new password");
            }

            return Ok("Password changed");
        }
    }
}

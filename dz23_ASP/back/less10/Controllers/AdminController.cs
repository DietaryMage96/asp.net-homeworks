using AutoMapper;
using Bll.Services;
using FluentValidation;
using less10.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace less10.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class AdminController(
        AdminService _adminService,
        IValidator<AssignRoleRequest> _roleValidator,
        IMapper _mapper) : ControllerBase
    {
        [HttpGet("users")]
        public async Task<ActionResult<List<AdminUserResponse>>> GetAllUsers()
        {
            var users = await _adminService.GetAllUsersAsync();
            return Ok(_mapper.Map<List<AdminUserResponse>>(users));
        }

        [HttpGet("users/search")]
        public async Task<ActionResult<List<AdminUserResponse>>> SearchUsers([FromQuery] string query = "")
        {
            var users = await _adminService.SearchUsersAsync(query);
            return Ok(_mapper.Map<List<AdminUserResponse>>(users));
        }

        [HttpGet("users/{id}")]
        public async Task<ActionResult<AdminUserResponse>> GetUserById(string id)
        {
            var user = await _adminService.GetUserByIdAsync(id);
            if (user == null) return NotFound("User not found");

            return Ok(_mapper.Map<AdminUserResponse>(user));
        }

        [HttpPost("users/{id}/roles")]
        public async Task<IActionResult> AddRole(string id, [FromBody] AssignRoleRequest request)
        {
            var validation = await _roleValidator.ValidateAsync(request);
            if (!validation.IsValid) return BadRequest(validation.Errors);

            var error = await _adminService.AddRoleAsync(id, request.RoleName);
            if (error != null) return BadRequest(error);

            return Ok("Role assigned");
        }

        [HttpDelete("users/{id}/roles/{roleName}")]
        public async Task<IActionResult> RemoveRole(string id, string roleName)
        {
            var error = await _adminService.RemoveRoleAsync(id, roleName);
            if (error != null) return BadRequest(error);

            return Ok("Role removed");
        }

        [HttpPut("users/{id}/lock")]
        public async Task<IActionResult> LockUser(string id, [FromQuery] int? days = null)
        {
            var currentAdminId = User.FindFirst("sub")?.Value ?? "";
            var error = await _adminService.LockUserAsync(id, currentAdminId, days);
            if (error != null) return BadRequest(error);

            return Ok("User locked");
        }

        [HttpPut("users/{id}/unlock")]
        public async Task<IActionResult> UnlockUser(string id)
        {
            var error = await _adminService.UnlockUserAsync(id);
            if (error != null) return BadRequest(error);

            return Ok("User unlocked");
        }
    }
}

//    using AutoMapper;
//    using Bll.Services;
//    using BLL.DTO;
//    using Domain.Models;
//    using FluentValidation;
//    using less10.Contracts;
//    using less10.DTOs;
//    using Microsoft.AspNetCore.Mvc;

//    namespace less10.Controllers
//    {
//    [Route("api/[controller]")]
//    [ApiController]
//    public class UserController(
//    UserService _userService,
//    IValidator<RegisterRequest> _registerValidator,
//    IValidator<Contracts.LoginRequest> _loginValidator,
//    IMapper _mapper) : ControllerBase
//    {
//        [HttpGet]
//        public async Task<ActionResult<List<UserResponse>>> GetAll()
//        {
//            var dtos = await _userService.GetAllAsync();
//            var response = _mapper.Map<List<UserResponse>>(dtos);
//            return Ok(response);
//        }

//        [HttpPost("register")]
//        public async Task<IActionResult> Register([FromBody] RegisterRequest data)
//        {
//            var validationResult = await _registerValidator.ValidateAsync(data);
//            if (!validationResult.IsValid) return BadRequest(validationResult.Errors);

//            var dto = _mapper.Map<RegisterUserDto>(data);

//            bool isCreated = await _userService.CreateAsync(dto);
//            if (!isCreated) return BadRequest("User already exists or creation failed");

//            return Ok("User created successfully");
//        }

//        [HttpGet("{id:int}")]
//        public async Task<ActionResult<UserResponse>> GetById(string id)
//        {
//            var dto = await _userService.GetByIdAsync(id);
//            if (dto == null) return NotFound("User not found");

//            var response = _mapper.Map<UserResponse>(dto);
//            return Ok(response);
//        }

//        [HttpPost("login")]
//        public async Task<IActionResult> Login([FromBody] LoginRequest data)
//        {
//            var validationResult = await _loginValidator.ValidateAsync(data);
//            if (!validationResult.IsValid) return BadRequest(validationResult.Errors);

//            var dto = _mapper.Map<LoginUserDto>(data);

//            var userDto = await _userService.LoginAsync(dto);
//            if (userDto == null) return Unauthorized("Invalid login or pass");

//            var response = _mapper.Map<UserResponse>(userDto);
//            return Ok(response);
//        }
//    }
//}


// Identity

using AutoMapper;
using Bll.DTO;
using Bll.Services;
using BLL.DTO;
using FluentValidation;
using less10.Contracts;
using less10.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using FluentValidation;

namespace less10.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]

    public class UserController(
        IdentityAuthService _authService,
        IValidator<IdentityRegisterRequest> _registerValidator,
        IValidator<IdentityLoginRequest> _loginValidator,
        IMapper _mapper) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<List<UserResponse>>> GetAll()
        {
            var dtos = await _authService.GetAllAsync();
            var response = _mapper.Map<List<UserResponse>>(dtos);
            return Ok(response);
        }

        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<ActionResult<ClubMemberProfileResponse>> Register([FromBody] IdentityRegisterRequest data)
        {
            var validationResult = await _registerValidator.ValidateAsync(data);
            if (!validationResult.IsValid)
            {
                return BadRequest(new
                {
                    message = "Registration validation failed.",
                    errors = validationResult.Errors.Select(e => e.ErrorMessage).ToList()
                });
            }

            var dto = _mapper.Map<RegisterUserDto>(data);
            var result = await _authService.RegisterMemberAsync(dto);

            if (!result.Succeeded || result.Data == null)
            {
                return StatusCode(result.StatusCode, new
                {
                    message = result.Message,
                    errors = result.Errors
                });
            }

            var response = _mapper.Map<ClubMemberProfileResponse>(result.Data);
            return StatusCode(StatusCodes.Status201Created, response);
        }


        [AllowAnonymous]
        [HttpGet("{id}")]
        public async Task<ActionResult<ClubMemberProfileResponse>> GetById(string id)
        {
            var profile = await _authService.GetProfileByIdAsync(id);
            if (profile == null)
            {
                return NotFound(new { message = $"Member with id '{id}' was not found." });
            }

            return Ok(_mapper.Map<ClubMemberProfileResponse>(profile));
        }

        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<ActionResult<LoginResponceDTO>> Login([FromBody] IdentityLoginRequest data)
        {
            var validationResult = await _loginValidator.ValidateAsync(data);
            if (!validationResult.IsValid)
            {
                return BadRequest(validationResult.Errors);
            }

            var loginDto = _mapper.Map<LoginUserDto>(data);
            var loginResponce = await _authService.LoginAsync(loginDto);

            if (loginResponce == null)
            {
                return Unauthorized("Invalid email or password");
            }

            return Ok(loginResponce);
        }

        [AllowAnonymous]
        [HttpPost("refresh-token")]
        public async Task<ActionResult<LoginResponceDTO>> RefreshToken(
            [FromBody] RefreshTokenRequest data,
            [FromServices] IValidator<RefreshTokenRequest> validator)
        {
            var validationResult = validator.Validate(data);

            if (!validationResult.IsValid)
            {
                return BadRequest(validationResult.Errors);
            }

            var loginResponce = await _authService.RefreshTokenAsync(data.RefreshToken);
            if (loginResponce == null)
            {
                return Unauthorized(new { message = "Invalid or expired refresh token." });
            }

            return Ok(loginResponce);
        }

        [AllowAnonymous]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout(
            [FromBody] RefreshTokenRequest data,
            [FromServices] IValidator<RefreshTokenRequest> validator)
        {
            var validationResult = await validator.ValidateAsync(data);
            if (!validationResult.IsValid)
            {
                return BadRequest(validationResult.Errors);
            }

            await _authService.LogoutAsync(data.RefreshToken);
            return Ok(new { message = "Logged out successfully." });
        }

        [AllowAnonymous]
        [HttpPut("change-password")]
        public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordByLoginRequest request,
        [FromServices] IValidator<ChangePasswordByLoginRequest> validator)
        {
            var validationResult = await validator.ValidateAsync(request);
            if (!validationResult.IsValid)
            {
                return BadRequest(new
                {
                    message = "Password change validation failed.",
                    errors = validationResult.Errors.Select(e => e.ErrorMessage).ToList()
                });
            }

            var result = await _authService.ChangePasswordByLoginAsync(
                request.Login, request.CurrentPassword, request.NewPassword);

            if (!result.Succeeded)
            {
                return StatusCode(result.StatusCode, new
                {
                    message = result.Message,
                    errors = result.Errors
                });
            }

            return Ok(new { message = result.Message });
        }
    }
}
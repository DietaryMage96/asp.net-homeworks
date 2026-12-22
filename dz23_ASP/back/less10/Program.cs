using Bll.Services;
using Dll.Context;
using Dll.Repository;
using Domain.Models;
using FluentValidation;
using less10.MapperProfiles;
using less10.Validator;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Serilog;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Bll.Commands.SubscriptionCommands;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddDbContext<AppDbContext>(op => op.UseSqlServer(builder.Configuration.GetConnectionString("def")));

builder.Services.AddIdentityCore<User>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequiredLength = 6;

    options.Lockout.AllowedForNewUsers = true;
    options.SignIn.RequireConfirmedEmail = false;
    options.User.AllowedUserNameCharacters =
        "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+";

    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(1);
    options.Lockout.MaxFailedAccessAttempts = 3;
    options.Lockout.AllowedForNewUsers = true;
})
    .AddRoles<IdentityRole>()
    .AddSignInManager()
    .AddEntityFrameworkStores<AppDbContext>();

builder.Services.AddTransient<IUserRepository, UserRepository>();
builder.Services.AddTransient<UserService>();
builder.Services.AddTransient<JwtTokenService>();
builder.Services.AddScoped<IMovieRepository, MovieRepository>();
builder.Services.AddScoped<MovieService>();
builder.Services.AddScoped<IMovieCommentRepository, MovieCommentRepository>();
builder.Services.AddScoped<MovieCommentService>();
builder.Services.AddScoped<IdentityAuthService>();
builder.Services.AddScoped<IdentitySeeder>();
builder.Services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
builder.Services.AddScoped<RefreshTokenValidator>();
builder.Services.AddScoped<StripePaymentService>();
builder.Services.AddScoped<IMovieSessionRepository, MovieSessionRepository>();
builder.Services.AddScoped<MovieSessionService>();
builder.Services.AddScoped<IMovieSuggestionRepository, MovieSuggestionRepository>();
builder.Services.AddScoped<MovieSuggestionService>();
builder.Services.AddScoped<AdminService>();

builder.Services.AddHttpClient("Tmdb", client =>
{
    client.BaseAddress = new Uri("https://api.themoviedb.org/3/");
    client.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddScoped<TmdbService>();

builder.Services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
builder.Services.AddScoped<SubscriptionAccessService>();
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(SubscribeCommand).Assembly));

builder.Services.AddValidatorsFromAssemblyContaining<IdentityRegisterRequestValidator>();
builder.Services.AddValidatorsFromAssemblyContaining<ChangePasswordValidator>();
builder.Services.AddValidatorsFromAssemblyContaining<RefreshTokenValidator>();

builder.Services.AddAutoMapper(opt => {
    opt.AddProfile<RequestResponceProfile>();
    opt.AddProfile<DtoMapperProfile>();
});

builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["JWT:issuer"],
            ValidAudience = builder.Configuration["JWT:audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["JWT:key"]!)),
            RoleClaimType = ClaimTypes.Role,


            NameClaimType = JwtRegisteredClaimNames.UniqueName
        };
    });

builder.Services.AddAuthorization(option =>
{
    option.AddPolicy("ManageCatalog", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireRole("Admin", "Manager");
        policy.RequireClaim("sub");
    });

    option.AddPolicy("UserPolicy", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireRole("User");
        policy.RequireClaim("sub");
    });

    option.AddPolicy("DeleteMovie", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireRole("Admin");
        policy.RequireClaim("sub");
    });

    option.AddPolicy("PublishMovie", policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireRole("Admin", "Manager");
        policy.RequireClaim("permission", "movies.publish");
        policy.RequireClaim("sub");
    });
});
builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        In = ParameterLocation.Header,
        Description = "Please enter a valid token",
        Type = SecuritySchemeType.Http,
        BearerFormat = "JWT",
        Scheme = "Bearer"
    });
    c.AddSecurityRequirement(option => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", option)] = []
    });
});



builder.Services.AddSerilog((context, configuration) =>
{
    configuration.ReadFrom.Configuration(builder.Configuration)
    .ReadFrom.Services(context)
    .Enrich.FromLogContext();
});



var app = builder.Build();

app.UseCors();

app.MapOpenApi();
app.UseSwagger();
app.UseSwaggerUI();

app.UseSerilogRequestLogging(option =>
{
    option.EnrichDiagnosticContext =(diagnosticContext, httpContext) =>
    {
        var userId = httpContext.User.FindFirst("sub")?.Value ?? "Anonymous";
        diagnosticContext.Set("UserId", userId);
        diagnosticContext.Set("TraceId", httpContext.TraceIdentifier);
    };
});

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();


app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var seeder = services.GetRequiredService<IdentitySeeder>();

    await seeder.SeedRolesAsync();
    await seeder.SeedSubscriptionPlansAsync();
}

app.Run();

using ApplicationCore.Interfaces;
using ApplicationCore.Services;
using FluentValidation;
using Infrastructure.Autorization;
using Infrastructure.Contexts;
using Infrastructure.Repositories;
using Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Text;
using WebApp.Handling;
using WebApp.Validators;

const string PROFILE_LOCAL = "local";

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<JwtOptions>(
    builder.Configuration.GetSection(JwtOptions.SECTIONNAME));

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    JwtOptions jwt = builder.Configuration.GetSection(JwtOptions.SECTIONNAME).Get<JwtOptions>()!;

    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidIssuer = jwt.Issuer,
        ValidateAudience = true,
        ValidAudience = jwt.Audience,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SecretKey)),
        ClockSkew = TimeSpan.Zero
    };
});

if (builder.Environment.IsProduction() == false)
{
    builder.Services.AddSwaggerGen(sgo =>
    {
        OpenApiSecurityScheme securityScheme = new OpenApiSecurityScheme()
        {
            Name = "Authorization",
            Description = "Enter 'Bearer {token}'",
            In = ParameterLocation.Header,
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
        };

        sgo.AddSecurityDefinition("bearer", securityScheme);
        sgo.AddSecurityRequirement(doc => new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("bearer", doc)] = []
        });
    });
}

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddLogging();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddAuthorization();

if (builder.Environment.EnvironmentName == PROFILE_LOCAL)
    builder.Configuration.AddUserSecrets<Program>();

builder.Services.AddDbContext<IUnitOfWork, PostgresContext>(options =>
{
    options.UseNpgsql(builder.Configuration.GetConnectionString("Postgres"));
});

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<IUserLookup, UserLookupService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<IPasswordHasher, PasswordHasher>();
builder.Services.AddScoped<IIJwtTokenGenerator, JwtTokenGenerator>();
builder.Services.AddScoped<IWorkstationRepository, WorkstationRepository>();
builder.Services.AddScoped<WorkstationService>();
builder.Services.AddScoped<IWsHistoryRepository, WsHistoryRepository>();
builder.Services.AddScoped<WsHistoryService>();
builder.Services.AddScoped<INonPaperMediaRepository, NonPaperMediaRepository>();
builder.Services.AddScoped<IManufacturerRepository, ManufacturerRepository>();
builder.Services.AddScoped<IModelRepository, ModelRepository>();
builder.Services.AddScoped<INonPaperMediaService, NonPaperMediaService>();
builder.Services.AddScoped<NonPaperMediaService>();
builder.Services.AddValidatorsFromAssemblyContaining<RegisterValidator>();

var app = builder.Build();

if (app.Environment.IsDevelopment() || app.Environment.EnvironmentName == PROFILE_LOCAL)
{
    app.MapOpenApi();
    app.UseSwaggerUI();
    app.UseSwagger();
}

app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

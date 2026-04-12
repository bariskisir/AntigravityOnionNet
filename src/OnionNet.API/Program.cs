using System.Text;
using OnionNet.API.GrpcServices;
using OnionNet.API.Middleware;
using OnionNet.API.WebSockets;
using OnionNet.API.WebSockets.Services;
using OnionNet.Application.Interfaces;
using OnionNet.Application.Services;
using OnionNet.Application.Settings;
using OnionNet.Domain.Interfaces;
using OnionNet.Infrastructure.Data;
using OnionNet.Infrastructure.Logging;
using OnionNet.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

namespace OnionNet.API
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // ── IOptions configuration ──────────────────────────────────────
            builder.Services.Configure<JwtSettings>(
                builder.Configuration.GetSection(JwtSettings.SectionName));
            builder.Services.Configure<DatabaseSettings>(
                builder.Configuration.GetSection(DatabaseSettings.SectionName));

            // ── Database (EF Core + SQLite) ─────────────────────────────────
            var connectionString = builder.Configuration
                .GetSection(DatabaseSettings.SectionName)
                .Get<DatabaseSettings>()?.ConnectionString ?? "Data Source=onionnet.db";

            builder.Services.AddDbContext<AppDbContext>(options =>
            {
                options.UseSqlite(connectionString);
            });

            // ── Repository & Unit of Work ───────────────────────────────────
            builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
            builder.Services.AddScoped<IUserRepository, UserRepository>();
            builder.Services.AddScoped<INoteRepository, NoteRepository>();
            builder.Services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();

            // ── Application Services ────────────────────────────────────────
            builder.Services.AddScoped<IAuthService, AuthService>();
            builder.Services.AddScoped<INoteService, NoteService>();

            // ── JWT Authentication ──────────────────────────────────────────
            var jwtSettings = builder.Configuration
                .GetSection(JwtSettings.SectionName)
                .Get<JwtSettings>()!;

            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtSettings.Issuer,
                    ValidAudience = jwtSettings.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(jwtSettings.Secret)),
                    ClockSkew = TimeSpan.Zero
                };
            });

            builder.Services.AddAuthorization();

            // ── Controllers ─────────────────────────────────────────────────
            builder.Services.AddControllers();

            // ── Swagger / OpenAPI ───────────────────────────────────────────
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "OnionNet API",
                    Version = "v1",
                    Description = "A .NET 10 Onion Architecture Web API with JWT authentication, gRPC, and WebSocket support."
                });

                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Enter your JWT token"
                });

                options.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference
                            {
                                Type = ReferenceType.SecurityScheme,
                                Id = "Bearer"
                            }
                        },
                        Array.Empty<string>()
                    }
                });
            });

            // ── gRPC ────────────────────────────────────────────────────────
            builder.Services.AddGrpc();

            // ── WebSocket ───────────────────────────────────────────────────
            builder.Services.AddSingleton<WebSocketMessageProcessor>();
            builder.Services.AddSingleton<NotificationWebSocketHandler>();

            // ── SQLite Logger Provider ──────────────────────────────────────
            builder.Services.AddSingleton<ILoggerProvider, SqliteLoggerProvider>();

            var app = builder.Build();

            // ── Auto-migrate database ───────────────────────────────────────
            using (var scope = app.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                dbContext.Database.Migrate();
            }

            // ── Middleware pipeline ─────────────────────────────────────────
            app.UseMiddleware<ExceptionHandlingMiddleware>();

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI(options =>
                {
                    options.SwaggerEndpoint("/swagger/v1/swagger.json", "OnionNet API v1");
                    options.RoutePrefix = "swagger";
                });
            }

            app.UseWebSockets();
            app.Map("/ws/notifications", async context =>
            {
                var handler = context.RequestServices.GetRequiredService<NotificationWebSocketHandler>();
                await handler.HandleAsync(context);
            });

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllers();
            app.MapGrpcService<AuthGrpcService>();
            app.MapGrpcService<NotesGrpcService>();

            app.Run();
        }
    }
}

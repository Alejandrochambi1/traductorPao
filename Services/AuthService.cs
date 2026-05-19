using Api_TutorIdiomas.Models;
using Api_TutorIdiomas.Models.DTOs;
using Api_TutorIdiomas.Repositories;
using Api_TutorIdiomas.Settings;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Api_TutorIdiomas.Services
{
    public interface IAuthService
    {
        Task<AuthResponse> RegisterAsync(RegisterRequest request);
        Task<AuthResponse> LoginAsync(LoginRequest request);
        Task<AuthResponse> RefreshAsync(string refreshToken);
        Task RevokeAsync(string refreshToken);
        Task<User?> GetUserByIdAsync(Guid id);  // ← NUEVO
    }

    public class AuthService : IAuthService
    {
        private readonly IUserRepository _userRepo;
        private readonly IRefreshTokenRepository _refreshTokenRepo;
        private readonly TokenService _tokenService;
        private readonly JwtSettings _jwt;

        public AuthService(
            IUserRepository userRepo,
            IRefreshTokenRepository refreshTokenRepo,
            TokenService tokenService,
            IOptions<JwtSettings> jwt)
        {
            _userRepo = userRepo;
            _refreshTokenRepo = refreshTokenRepo;
            _tokenService = tokenService;
            _jwt = jwt.Value;
        }

        public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
        {
            // Validaciones
            if (request.Password != request.ConfirmPassword)
                throw new ArgumentException("Las contraseñas no coinciden");

            var existing = await _userRepo.GetByEmailAsync(request.Email);
            if (existing != null)
                throw new InvalidOperationException("El email ya está registrado");

            var user = new User
            {
                Email = request.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                Role = "User"
            };

            await _userRepo.AddAsync(user);
            await _userRepo.SaveChangesAsync();

            return await IssueTokensAsync(user);
        }

        public async Task<AuthResponse> LoginAsync(LoginRequest request)
        {
            var user = await _userRepo.GetWithTokensAsync(request.Email);
            if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
                throw new UnauthorizedAccessException("Credenciales inválidas");

            return await IssueTokensAsync(user);
        }

        public async Task<AuthResponse> RefreshAsync(string refreshToken)
        {
            var stored = await _refreshTokenRepo.GetByTokenAsync(refreshToken);
            if (stored == null || stored.IsRevoked || stored.Expires < DateTime.UtcNow)
                throw new SecurityTokenException("Token inválido o expirado");

            // Revocar el token actual
            stored.IsRevoked = true;
            await _refreshTokenRepo.SaveChangesAsync();

            // Generar nuevos tokens
            return await IssueTokensAsync(stored.User);
        }

        public async Task RevokeAsync(string refreshToken)
        {
            var stored = await _refreshTokenRepo.GetByTokenAsync(refreshToken);
            if (stored == null)
                throw new SecurityTokenException("Token no encontrado");

            stored.IsRevoked = true;
            await _refreshTokenRepo.SaveChangesAsync();
        }
        public async Task<User?> GetUserByIdAsync(Guid id)
        {
            return await _userRepo.GetByIdAsync(id);
        }

        private async Task<AuthResponse> IssueTokensAsync(User user)
        {
            var accessToken = _tokenService.GenerateAccessToken(user);
            var refreshToken = _tokenService.GenerateRefreshToken();

            var newRefreshToken = new RefreshToken
            {
                Token = refreshToken,
                Expires = DateTime.UtcNow.AddDays(_jwt.RefreshExpiryDays),
                UserId = user.Id,
                IsRevoked = false
            };

            await _refreshTokenRepo.AddAsync(newRefreshToken);
            await _refreshTokenRepo.SaveChangesAsync();

            return new AuthResponse(accessToken, refreshToken);
        }
    }
}
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using UDX.Repositorio.Repositorios;

namespace UDX.Server.Authorization
{
    public class PerfilDocenteHandler : AuthorizationHandler<PerfilDocenteRequirement>
    {
        private readonly IDocenteRepositorio _repositorio;

        public PerfilDocenteHandler(IDocenteRepositorio repositorio)
        {
            _repositorio = repositorio;
        }

        protected override async Task HandleRequirementAsync(
            AuthorizationHandlerContext context,
            PerfilDocenteRequirement requirement)
        {
            var userIdClaim = context.User.FindFirst(ClaimTypes.NameIdentifier);

            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                return;
            }

            bool tienePerfilDocente = await _repositorio.ExistePorUserIdAsync(userId);

            if (tienePerfilDocente)
            {
                context.Succeed(requirement);
            }
        }
    }
}

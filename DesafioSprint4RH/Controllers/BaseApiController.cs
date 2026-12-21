using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace Sprint4RH.Controllers
{
    public abstract class BaseApiController : ControllerBase
    {
        protected string ObterPerfilAutenticado()
        {
            return User.FindFirstValue(ClaimTypes.Role) ?? "Analista";
        }

        protected bool EhGestor() => ObterPerfilAutenticado() == "Gestor";

        // Id do usuário logado (vem do token JWT)
        protected int ObterUsuarioId() =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

        // Gestora vê tudo (null); analista vê só o que é dela (o próprio id)
        protected int? FiltroAnalista() => EhGestor() ? null : ObterUsuarioId();
    }
}
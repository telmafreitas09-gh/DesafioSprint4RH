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
    }
}
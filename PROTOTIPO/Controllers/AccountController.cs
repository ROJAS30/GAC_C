using PROTOTIPO.Models;
using PROTOTIPO.Models.ViewModel;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace PROTOTIPO.Controllers
{
    public class AccountController : Controller
    {
        private readonly AppDbContext _context;

        public AccountController(AppDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        public async Task<IActionResult> Login(LoginVM vm)
        {
            var user = _context.Usuarios
                .FirstOrDefault(x => x.Email == vm.Email && x.Password == vm.Password);

            if (user == null)
            {
                ViewBag.Error = "Credenciales incorrectas";
                return View("Index");
            }

            // Convertimos rol numérico a string
            string rol = user.IdRol switch
            {
                1 => "Admin",
                2 => "Inquilino",
                _ => "Usuario"
            };

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.Nombre),
                // Standard name identifier claim so other parts of the app can find the user id
                new Claim(ClaimTypes.NameIdentifier, user.IdUsuario.ToString()),
                new Claim(ClaimTypes.Role, rol),
                // Backward-compatible custom claim (if some code expects this)
                new Claim("UserId", user.IdUsuario.ToString())
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity));

            // =========================
            // REDIRECCIÓN POR ROL
            // =========================
            if (rol == "Admin")
                return RedirectToAction("Dashboard", "Admin");

            // 👇 INQUILINO / USUARIO
            return RedirectToAction("Index", "Inquilino");
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync();
            return RedirectToAction("Login");
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View("Index");
        }
    }
}
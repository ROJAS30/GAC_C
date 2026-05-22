using PROTOTIPO.Models;
using PROTOTIPO.Models.ViewModel;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using PROTOTIPO.Models;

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
                return View();
            }

            
            var claims = new List<Claim>
    {
        new Claim(ClaimTypes.Name, user.Nombre),
        new Claim(ClaimTypes.Role, user.IdRol.ToString()),
        new Claim("UserId", user.IdUsuario.ToString())
    };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity));

            // redirección por rol
            if (user.IdRol == 1)
                return RedirectToAction("Dashboard", "Admin");

            return RedirectToAction("Index", "Home");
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

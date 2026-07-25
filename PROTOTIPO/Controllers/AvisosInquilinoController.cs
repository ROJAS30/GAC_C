using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PROTOTIPO.Models;
using System.Security.Claims;

namespace PROTOTIPO.Controllers
{
    [Authorize(Roles = "Inquilino")]
    public class AvisosInquilinoController : Controller
    {
        private readonly AppDbContext _context;

        public AvisosInquilinoController(AppDbContext context)
        {
            _context = context;
        }

        // =========================
        // LISTADO
        // =========================
        public async Task<IActionResult> Index()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

            var condominioId = await _context.Usuarios
                .Where(u => u.IdUsuario == userId)
                .Select(u => u.IdCondominio)
                .FirstOrDefaultAsync();

            var avisos = await _context.Avisos
                .Where(a => a.IdCondominio == condominioId)
                .OrderByDescending(a => a.FechaPublicacion)
                .ToListAsync();

            return View(avisos);
        }

        // =========================
        // DETALLE
        // =========================
        public async Task<IActionResult> Details(int id)
        {
            var aviso = await _context.Avisos
                .FirstOrDefaultAsync(a => a.IdAviso == id);

            if (aviso == null)
                return NotFound();

            return View(aviso);
        }
    }
}
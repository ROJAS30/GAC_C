using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PROTOTIPO.Models;

namespace PROTOTIPO.Controllers
{
    public class AvisoesController : Controller
    {
        private readonly AppDbContext _context;

        public AvisoesController(AppDbContext context)
        {
            _context = context;
        }

        // GET: Avisoes
        public async Task<IActionResult> Index()
        {
            var avisos = _context.Avisos
                .Include(a => a.IdCondominioNavigation);

            return View(await avisos.ToListAsync());
        }

        // DETAILS
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var aviso = await _context.Avisos
                .Include(a => a.IdCondominioNavigation)
                .FirstOrDefaultAsync(m => m.IdAviso == id);

            if (aviso == null) return NotFound();

            return View(aviso);
        }

        // CREATE GET
        public IActionResult Create()
        {
            ViewData["IdCondominio"] = new SelectList(
                _context.Condominios,
                "IdCondominio",
                "Nombre"
            );

            return View();
        }

        // CREATE POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Aviso aviso)
        {
            if (ModelState.IsValid)
            {
                aviso.FechaPublicacion = DateTime.Now;

                _context.Add(aviso);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            ViewData["IdCondominio"] = new SelectList(
                _context.Condominios,
                "IdCondominio",
                "Nombre",
                aviso.IdCondominio
            );

            return View(aviso);
        }

        // EDIT GET
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var aviso = await _context.Avisos.FindAsync(id);

            if (aviso == null) return NotFound();

            ViewData["IdCondominio"] = new SelectList(
                _context.Condominios,
                "IdCondominio",
                "Nombre",
                aviso.IdCondominio
            );

            return View(aviso);
        }

        // EDIT POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Aviso aviso)
        {
            if (id != aviso.IdAviso) return NotFound();

            if (ModelState.IsValid)
            {
                _context.Update(aviso);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewData["IdCondominio"] = new SelectList(
                _context.Condominios,
                "IdCondominio",
                "Nombre",
                aviso.IdCondominio
            );

            return View(aviso);
        }

        // DELETE GET
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var aviso = await _context.Avisos
                .Include(a => a.IdCondominioNavigation)
                .FirstOrDefaultAsync(m => m.IdAviso == id);

            if (aviso == null) return NotFound();

            return View(aviso);
        }

        // DELETE POST
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var aviso = await _context.Avisos.FindAsync(id);

            if (aviso != null)
                _context.Avisos.Remove(aviso);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        private bool AvisoExists(int id)
        {
            return _context.Avisos.Any(e => e.IdAviso == id);
        }
    }
}
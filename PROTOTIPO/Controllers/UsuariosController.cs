using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PROTOTIPO.Models;

namespace PROTOTIPO.Controllers
{
    public class UsuariosController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ILogger<UsuariosController> _logger;

        public UsuariosController(AppDbContext context, ILogger<UsuariosController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: Usuarios
        public async Task<IActionResult> Index()
        {
            var usuarios = await _context.Usuarios
                .Include(u => u.IdRolNavigation)
                .Include(u => u.ContratoAlquilers)
                    .ThenInclude(c => c.IdUnidadNavigation)
                .ToListAsync();

            ViewBag.TotalResidentes = usuarios.Count;

            ViewBag.IdRol = new SelectList(
                _context.Rols,
                "IdRol",
                "Nombre"
            );

            ViewBag.IdCondominio = new SelectList(
                _context.Condominios,
                "IdCondominio",
                "Nombre"
            );

            return View(usuarios);
        }

        // GET: Usuarios/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var usuario = await _context.Usuarios
                .Include(u => u.IdCondominioNavigation)
                .Include(u => u.IdRolNavigation)
                .FirstOrDefaultAsync(m => m.IdUsuario == id);

            if (usuario == null)
            {
                return NotFound();
            }

            // If form came from Index modal, return Index view and keep modal open by ViewBag flag
            if (Request.Form.ContainsKey("FromIndex"))
            {
                var usuarios = await _context.Usuarios
                    .Include(u => u.IdRolNavigation)
                    .Include(u => u.ContratoAlquilers)
                        .ThenInclude(c => c.IdUnidadNavigation)
                    .ToListAsync();

                ViewBag.TotalResidentes = usuarios.Count;
                ViewBag.ShowResidentModal = true;
                return View("Index", usuarios);
            }

            return View(usuario);
        }

        // GET: Usuarios/Create
        public IActionResult Create()
        {
            ViewData["IdCondominio"] = new SelectList(
                _context.Condominios,
                "IdCondominio",
                "IdCondominio"
            );

            ViewData["IdRol"] = new SelectList(
                _context.Rols,
                "IdRol",
                "Nombre"
            );

            return View();
        }

        // POST: Usuarios/Create
        // POST: Usuarios/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Nombre,Email,Telefono,Password,IdRol,IdCondominio")]
    Usuario usuario)
        {
            if (ModelState.IsValid)
            {
                _context.Usuarios.Add(usuario);
                try
                {
                    await _context.SaveChangesAsync();
                    // set a success message to show on the Index view after redirect
                    TempData["SuccessMessage"] = "Residente guardado correctamente.";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException dbEx)
                {
                    // Log exception
                    _logger.LogError(dbEx, "Error saving Usuario to database");

                    // add model error and fall through to return the form with error messages
                    ModelState.AddModelError(string.Empty, "Error al guardar en la base de datos: " + dbEx.GetBaseException().Message);
                }
            }

            // If we got here, something failed — return to the Create view with validation errors.
            // Re-populate select lists so the form renders correctly.
            ViewData["IdRol"] = new SelectList(
                _context.Rols,
                "IdRol",
                "Nombre",
                usuario?.IdRol
            );

            ViewData["IdCondominio"] = new SelectList(
                _context.Condominios,
                "IdCondominio",
                "Nombre",
                usuario?.IdCondominio
            );

            // Log ModelState errors to help debugging (writes to console in dev)
            var errores = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .ToList();

            foreach (var error in errores)
            {
                Console.WriteLine(error);
            }

            return View(usuario);
        }

        // GET: Usuarios/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var usuario = await _context.Usuarios.FindAsync(id);

            if (usuario == null)
            {
                return NotFound();
            }

            ViewData["IdCondominio"] = new SelectList(
                _context.Condominios,
                "IdCondominio",
                "IdCondominio",
                usuario.IdCondominio
            );

            ViewData["IdRol"] = new SelectList(
                _context.Rols,
                "IdRol",
                "Nombre",
                usuario.IdRol
            );

            return View(usuario);
        }

        // POST: Usuarios/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("IdUsuario,Nombre,Email,Telefono,Password,IdRol,IdCondominio")]
            Usuario usuario)
        {
            if (id != usuario.IdUsuario)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(usuario);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!UsuarioExists(usuario.IdUsuario))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }

                return RedirectToAction(nameof(Index));
            }

            ViewData["IdCondominio"] = new SelectList(
                _context.Condominios,
                "IdCondominio",
                "IdCondominio",
                usuario.IdCondominio
            );

            ViewData["IdRol"] = new SelectList(
                _context.Rols,
                "IdRol",
                "Nombre",
                usuario.IdRol
            );

            return View(usuario);
        }

        // GET: Usuarios/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var usuario = await _context.Usuarios
                .Include(u => u.IdCondominioNavigation)
                .Include(u => u.IdRolNavigation)
                .FirstOrDefaultAsync(m => m.IdUsuario == id);

            if (usuario == null)
            {
                return NotFound();
            }

            return View(usuario);
        }

        // POST: Usuarios/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var usuario = await _context.Usuarios.FindAsync(id);

            if (usuario != null)
            {
                _context.Usuarios.Remove(usuario);
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        private bool UsuarioExists(int id)
        {
            return _context.Usuarios.Any(e => e.IdUsuario == id);
        }
    }
}
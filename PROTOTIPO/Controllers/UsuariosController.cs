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
        public async Task<IActionResult> Details(int? id, bool? fromIndex)
        {
            if (id == null)
                return NotFound();

            var usuario = await _context.Usuarios
                .Include(u => u.IdCondominioNavigation)
                .Include(u => u.IdRolNavigation)
                .Include(u => u.ContratoAlquilers)
                    .ThenInclude(c => c.IdUnidadNavigation)
                .FirstOrDefaultAsync(m => m.IdUsuario == id);

            if (usuario == null)
                return NotFound();

            // =====================================================
            // SI VIENE DESDE INDEX (MODAL FLOW)
            // =====================================================
            if (fromIndex == true)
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

            // =====================================================
            // DETALLE NORMAL
            // =====================================================
            var viewModel = new Usuario
            {
                IdUsuario = usuario.IdUsuario,
                Nombre = usuario.Nombre,
                Apellido = usuario.Apellido,   // NUEVO
                Cedula = usuario.Cedula,       // NUEVO
                Email = usuario.Email,
                Telefono = usuario.Telefono,
                Password = usuario.Password,
                IdRol = usuario.IdRol,
                IdCondominio = usuario.IdCondominio,
                IdRolNavigation = usuario.IdRolNavigation,
                IdCondominioNavigation = usuario.IdCondominioNavigation,
                ContratoAlquilers = usuario.ContratoAlquilers
            };

            return View(viewModel);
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
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
    [Bind("Nombre,Apellido,Cedula,Email,Telefono,Password,IdRol,IdCondominio")]
    Usuario usuario,
    int? IdSolicitud)
        {
            if (ModelState.IsValid)
            {
                _context.Usuarios.Add(usuario);

                try
                {
                    await _context.SaveChangesAsync();

                    // Marcar solicitud como procesada
                    if (IdSolicitud.HasValue)
                    {
                        var solicitud = await _context.SolicitudIngresos
                            .FirstOrDefaultAsync(s => s.IdSolicitud == IdSolicitud.Value);

                        if (solicitud != null)
                        {
                            solicitud.Estado = "procesada";
                            await _context.SaveChangesAsync();
                        }
                    }

                    TempData["SuccessMessage"] = "Residente guardado correctamente.";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException dbEx)
                {
                    _logger.LogError(dbEx, "Error saving Usuario to database");

                    ModelState.AddModelError(
                        string.Empty,
                        "Error al guardar en la base de datos: " +
                        dbEx.GetBaseException().Message
                    );
                }
            }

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
    [Bind("IdUsuario,Nombre,Apellido,Cedula,Email,Telefono,Password,IdRol,IdCondominio")]
    Usuario usuario)
        {
            if (id != usuario.IdUsuario)
                return NotFound();

            if (!ModelState.IsValid)
            {
                ViewData["IdCondominio"] = new SelectList(
                    _context.Condominios,
                    "IdCondominio",
                    "Nombre",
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

            try
            {
                var userDb = await _context.Usuarios
                    .FirstOrDefaultAsync(u => u.IdUsuario == id);

                if (userDb == null)
                    return NotFound();

                // ACTUALIZACIÓN CONTROLADA
                userDb.Nombre = usuario.Nombre;
                userDb.Apellido = usuario.Apellido;
                userDb.Cedula = usuario.Cedula;
                userDb.Email = usuario.Email;
                userDb.Telefono = usuario.Telefono;
                userDb.Password = usuario.Password;
                userDb.IdRol = usuario.IdRol;
                userDb.IdCondominio = usuario.IdCondominio;

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!UsuarioExists(usuario.IdUsuario))
                    return NotFound();
                throw;
            }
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


        [HttpGet]
        public async Task<IActionResult> ObtenerSolicitud(int id)
        {
            var solicitud = await _context.SolicitudIngresos
                .FirstOrDefaultAsync(s => s.IdSolicitud == id);

            if (solicitud == null)
                return NotFound();

            return Json(new
            {
                nombre = solicitud.NombreSolicitante,
                apellido = solicitud.Apellido,
                email = solicitud.Contacto,
                telefono = solicitud.Telefono
            });
        }
        [HttpGet]
        public async Task<IActionResult> ObtenerSolicitudesPendientes()
        {
            var solicitudes = await _context.SolicitudIngresos
                .Where(s => s.Estado == "aprobada")
                .Include(s => s.IdUnidadNavigation)
                .Select(s => new
                {
                    id = s.IdSolicitud,
                    nombre = s.NombreSolicitante,
                    apellido = s.Apellido,
                    contacto = s.Contacto,
                    telefono = s.Telefono,
                    unidad = s.IdUnidadNavigation != null
                        ? s.IdUnidadNavigation.Numero
                        : "Sin unidad"
                })
                .ToListAsync();

            return Json(solicitudes);
        }
       
    }
}
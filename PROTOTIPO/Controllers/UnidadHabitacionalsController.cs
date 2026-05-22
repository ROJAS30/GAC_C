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
    public class UnidadHabitacionalsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<UnidadHabitacionalsController> _logger;

        public UnidadHabitacionalsController(AppDbContext context, IWebHostEnvironment env, ILogger<UnidadHabitacionalsController> logger)
        {
            _context = context;
            _env = env;
            _logger = logger;
        }

        // GET: UnidadHabitacionals/EditPartial/5
        // Returns a partial view with edit form in offcanvas
        public async Task<IActionResult> EditPartial(int id)
        {
            var unidadHabitacional = await _context.UnidadHabitacionals
                .Include(u => u.IdCondominioNavigation)
                .Include(u => u.ImagenUnidads)
                .Include(u => u.ContratoAlquilers)
                    .ThenInclude(c => c.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdUnidad == id);

            if (unidadHabitacional == null)
            {
                return NotFound();
            }

            ViewData["Condominios"] = new SelectList(_context.Condominios.OrderBy(c => c.Nombre).ToList(), "IdCondominio", "Nombre", unidadHabitacional.IdCondominio);
            return PartialView("_EditPartial", unidadHabitacional);
        }

        // GET: UnidadHabitacionals/AssignPartial/5
        // Returns a partial view with a form to assign a tenant to the unidad
        public async Task<IActionResult> AssignPartial(int id)
        {
            var unidadHabitacional = await _context.UnidadHabitacionals
                .Include(u => u.IdCondominioNavigation)
                .Include(u => u.ImagenUnidads)
                .Include(u => u.ContratoAlquilers)
                    .ThenInclude(c => c.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdUnidad == id);

            if (unidadHabitacional == null)
            {
                return NotFound();
            }

            ViewData["Usuarios"] = new SelectList(_context.Usuarios.OrderBy(u => u.Nombre).ToList(), "IdUsuario", "Nombre");
            return PartialView("_AssignPartial", unidadHabitacional);
        }

        // POST: UnidadHabitacionals/Assign/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Assign(
    int id,
    int IdUsuario,
    string FechaInicio,
    string? FechaFin,
    decimal? MontoRenta)
        {
            _logger.LogInformation("Assign called for unidad {Id} with IdUsuario={IdUsuario} FechaInicio={FechaInicio} FechaFin={FechaFin} MontoRenta={Monto}", id, IdUsuario, FechaInicio, FechaFin, MontoRenta);
            var unidad = await _context.UnidadHabitacionals.FindAsync(id);

            if (unidad == null)
            {
                return Json(new
                {
                    success = false,
                    message = "Unidad no encontrada"
                });
            }

            // Validate usuario selection
            if (IdUsuario <= 0)
            {
                return Json(new { success = false, message = "Debe seleccionar un inquilino" });
            }

            // VALIDAR FECHA (aceptar yyyy-MM-dd de inputs type=date y formatos locales)
            DateTime inicioDt = default;
            var parsed = false;
            if (!string.IsNullOrWhiteSpace(FechaInicio))
            {
                // try ISO date first
                if (DateTime.TryParseExact(FechaInicio, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out inicioDt))
                {
                    parsed = true;
                }
                else if (DateTime.TryParse(FechaInicio, out inicioDt))
                {
                    parsed = true;
                }
            }

            if (!parsed)
            {
                return Json(new
                {
                    success = false,
                    message = "Fecha de inicio inválida"
                });
            }

            DateOnly fechaInicioDO = DateOnly.FromDateTime(inicioDt);

            DateOnly? fechaFinDO = null;

            if (!string.IsNullOrWhiteSpace(FechaFin)
                && DateTime.TryParse(FechaFin, out var finDt))
            {
                fechaFinDO = DateOnly.FromDateTime(finDt);
            }

            // CREAR CONTRATO
            var contrato = new ContratoAlquiler
            {
                FechaInicio = fechaInicioDO,
                FechaFin = fechaFinDO,
                MontoRenta = MontoRenta,
                Estado = "activo",
                IdUsuario = IdUsuario,
                IdUnidad = id
            };

            // perform finalize previous contratos and create new contrato in a transaction
            using (var tx = await _context.Database.BeginTransactionAsync())
            {
                try
                {
                    var activosPrev = await _context.ContratoAlquilers
                        .Where(c => c.IdUnidad == id && string.Equals(c.Estado, "activo", StringComparison.OrdinalIgnoreCase))
                        .ToListAsync();
                    if (activosPrev != null && activosPrev.Count > 0)
                    {
                        foreach (var a in activosPrev)
                        {
                            a.Estado = "finalizado";
                            if (a.FechaFin == null) a.FechaFin = DateOnly.FromDateTime(DateTime.UtcNow);
                            _context.ContratoAlquilers.Update(a);
                        }
                    }

                    _context.ContratoAlquilers.Add(contrato);

                    // ACTUALIZAR ESTADO
                    unidad.Estado = "ocupada";
                    _context.UnidadHabitacionals.Update(unidad);

                    await _context.SaveChangesAsync();

                    await tx.CommitAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Assign transaction failed for unidad {Id}", id);
                    try { await tx.RollbackAsync(); } catch { }
                    return Json(new { success = false, message = "Error guardando asignación" });
                }
            }
            // reload the updated entity so we can return authoritative values to the client
            var updated = await _context.UnidadHabitacionals
                .Include(u => u.ImagenUnidads)
                .Include(u => u.ContratoAlquilers)
                    .ThenInclude(c => c.IdUsuarioNavigation)
                .FirstOrDefaultAsync(u => u.IdUnidad == unidad.IdUnidad);

            var imgUrl = updated?.ImagenUnidads?.FirstOrDefault()?.Url;
            if (string.IsNullOrEmpty(imgUrl)) imgUrl = Url.Content("~/img/placeholder-unidad.jpg");

            var activeContrato = updated?.ContratoAlquilers?.FirstOrDefault(c => string.Equals(c.Estado, "activo", StringComparison.OrdinalIgnoreCase));
            var inquilinoName = activeContrato?.IdUsuarioNavigation?.Nombre;

            // RESPUESTA JSON con datos consistentes
            return Json(new
            {
                success = true,
                id = updated?.IdUnidad,
                numero = updated?.Numero,
                tipo = updated?.Tipo,
                estado = updated?.Estado,
                descripcion = updated?.Descripcion,
                imgUrl,
                inquilino = inquilinoName,
                usuarioName = inquilinoName
            });
        }

        // GET: UnidadHabitacionals
        public async Task<IActionResult> Index(int page = 1)
        {
            const int pageSize = 8;

            var totalCount = await _context.UnidadHabitacionals.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            if (page < 1) page = 1;
            if (page > totalPages && totalPages > 0) page = totalPages;

            var unidadesQuery = _context.UnidadHabitacionals
                .Include(u => u.IdCondominioNavigation)
                .Include(u => u.ContratoAlquilers)
                    .ThenInclude(c => c.IdUsuarioNavigation)
                .Include(u => u.ImagenUnidads)
                .OrderBy(u => u.IdUnidad);

            var unidades = await unidadesQuery
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalCount = totalCount;

            return View(unidades);
        }

        // GET: UnidadHabitacionals/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var unidadHabitacional = await _context.UnidadHabitacionals
                .Include(u => u.IdCondominioNavigation)
                .FirstOrDefaultAsync(m => m.IdUnidad == id);
            if (unidadHabitacional == null)
            {
                return NotFound();
            }

            return View(unidadHabitacional);
        }

        // POST: UnidadHabitacionals/Unassign/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Unassign(int id)
        {
            _logger.LogInformation("Unassign called for unidad {Id}", id);

            try
            {
                var unidad = await _context.UnidadHabitacionals.FindAsync(id);
                if (unidad == null)
                {
                    _logger.LogWarning("Unassign: unidad {Id} not found", id);
                    return Json(new { success = false, message = "Unidad no encontrada" });
                }

                // load active contratos directly to ensure we update tracked entities
                var activos = await _context.ContratoAlquilers
                    .Where(c => c.IdUnidad == id && string.Equals(c.Estado, "activo", StringComparison.OrdinalIgnoreCase))
                    .ToListAsync();

                if (activos != null && activos.Count > 0)
                {
                    foreach (var c in activos)
                    {
                        c.Estado = "finalizado";
                        if (c.FechaFin == null)
                        {
                            c.FechaFin = DateOnly.FromDateTime(DateTime.UtcNow);
                        }
                        _context.ContratoAlquilers.Update(c);
                    }
                }

                unidad.Estado = "disponible";
                _context.UnidadHabitacionals.Update(unidad);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Unassign completed for unidad {Id}", unidad.IdUnidad);
                return Json(new { success = true, id = unidad.IdUnidad, estado = unidad.Estado });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unassign failed for unidad {Id}", id);
                return Json(new { success = false, message = "Error al desvincular" });
            }
        }

        // GET: UnidadHabitacionals/DetailsPartial/5
        // Returns a partial view with unidad details for offcanvas/modal
        public async Task<IActionResult> DetailsPartial(int id)
        {
            var unidadHabitacional = await _context.UnidadHabitacionals
                .Include(u => u.IdCondominioNavigation)
                .Include(u => u.ImagenUnidads)
                .Include(u => u.ContratoAlquilers)
                    .ThenInclude(c => c.IdUsuarioNavigation)
                .FirstOrDefaultAsync(m => m.IdUnidad == id);

            if (unidadHabitacional == null)
            {
                return NotFound();
            }

            return PartialView("_DetailsPartial", unidadHabitacional);
        }

        // GET: UnidadHabitacionals/Create
        public IActionResult Create()
        {
            ViewData["IdCondominio"] = new SelectList(_context.Condominios, "IdCondominio", "IdCondominio");
            return View();
        }

        // POST: UnidadHabitacionals/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdUnidad,Numero,Tipo,Estado,Descripcion,IdCondominio")] UnidadHabitacional unidadHabitacional, IFormFile? ImageFile)
        {
            var isAjax = Request.Headers["X-Requested-With"] == "XMLHttpRequest" ||
                         Request.Headers["Accept"].Any(h => h != null && h.Contains("application/json"));

            if (ModelState.IsValid)
            {
                _context.Add(unidadHabitacional);
                await _context.SaveChangesAsync();

                // handle image upload
                if (ImageFile != null && ImageFile.Length > 0)
                {
                    var uploads = Path.Combine(_env.WebRootPath, "uploads", "unidades");
                    if (!Directory.Exists(uploads)) Directory.CreateDirectory(uploads);

                    var fileName = $"unidad_{unidadHabitacional.IdUnidad}_{Guid.NewGuid()}{Path.GetExtension(ImageFile.FileName)}";
                    var filePath = Path.Combine(uploads, fileName);

                    using (var stream = System.IO.File.Create(filePath))
                    {
                        await ImageFile.CopyToAsync(stream);
                    }
                    _logger.LogInformation("Saved unidad image to {Path}", filePath);

                    var img = new ImagenUnidad
                    {
                        Url = $"/uploads/unidades/{fileName}",
                        Descripcion = "Imagen principal",
                        IdUnidad = unidadHabitacional.IdUnidad
                    };

                    _context.ImagenUnidads.Add(img);
                    await _context.SaveChangesAsync();
                    _logger.LogInformation("Created ImagenUnidad record with Url {Url}", img.Url);
                }
                await _context.SaveChangesAsync();

                // if AJAX request, return JSON so client can handle without navigation
                if (isAjax)
                {
                    // reload the updated entity to return current values
                    var updated = await _context.UnidadHabitacionals
                        .Include(u => u.ImagenUnidads)
                        .Include(u => u.ContratoAlquilers)
                        .ThenInclude(c => c.IdUsuarioNavigation)
                        .FirstOrDefaultAsync(u => u.IdUnidad == unidadHabitacional.IdUnidad);

                    var imgUrl = updated?.ImagenUnidads?.FirstOrDefault()?.Url;
                    if (string.IsNullOrEmpty(imgUrl)) imgUrl = Url.Content("~/img/placeholder-unidad.jpg");

                    // try to get current tenant name
                    var contrato = updated?.ContratoAlquilers?.OrderByDescending(c => c.IdContrato).FirstOrDefault();
                    var inquilinoName = contrato?.IdUsuarioNavigation?.Nombre;

                    return Json(new
                    {
                        success = true,
                        id = updated?.IdUnidad,
                        numero = updated?.Numero,
                        tipo = updated?.Tipo,
                        estado = updated?.Estado,
                        descripcion = updated?.Descripcion,
                        imgUrl,
                        inquilino = inquilinoName
                    });
                }

                return RedirectToAction(nameof(Index));
            }
            ViewData["IdCondominio"] = new SelectList(_context.Condominios, "IdCondominio", "IdCondominio", unidadHabitacional.IdCondominio);
            return View(unidadHabitacional);
        }

        // GET: UnidadHabitacionals/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var unidadHabitacional = await _context.UnidadHabitacionals.FindAsync(id);
            if (unidadHabitacional == null)
            {
                return NotFound();
            }
            ViewData["IdCondominio"] = new SelectList(_context.Condominios, "IdCondominio", "IdCondominio", unidadHabitacional.IdCondominio);
            return View(unidadHabitacional);
        }

        // POST: UnidadHabitacionals/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("IdUnidad,Numero,Tipo,Estado,Descripcion,IdCondominio")] UnidadHabitacional unidadHabitacional, IFormFile? ImageFile)
        {
            var isAjax = Request.Headers["X-Requested-With"] == "XMLHttpRequest" ||
                         Request.Headers["Accept"].Any(h => h != null && h.Contains("application/json"));

            _logger.LogInformation("Edit POST called for id={Id} form: Numero={Numero} Estado={Estado} IdCondominio={IdCondominio}", id, unidadHabitacional?.Numero, unidadHabitacional?.Estado, unidadHabitacional?.IdCondominio);

            if (id != unidadHabitacional.IdUnidad)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(unidadHabitacional);
                    await _context.SaveChangesAsync();

                    // Ensure any active contratos are finalized if the unidad is now available
                    // or if the client indicated an unassign occurred in the UI.
                    var unassignedFlag = Request.Form["Unassigned"].FirstOrDefault();
                    if (!string.IsNullOrEmpty(unassignedFlag) && unassignedFlag == "1" ||
                        string.Equals(unidadHabitacional.Estado, "disponible", StringComparison.OrdinalIgnoreCase))
                    {
                        var unidadDb = await _context.UnidadHabitacionals
                            .Include(u => u.ContratoAlquilers)
                            .FirstOrDefaultAsync(u => u.IdUnidad == unidadHabitacional.IdUnidad);
                        if (unidadDb != null)
                        {
                            var activos = unidadDb.ContratoAlquilers?.Where(c => string.Equals(c.Estado, "activo", StringComparison.OrdinalIgnoreCase)).ToList();
                            if (activos != null && activos.Count > 0)
                            {
                                foreach (var c in activos)
                                {
                                    c.Estado = "finalizado";
                                    if (c.FechaFin == null) c.FechaFin = DateOnly.FromDateTime(DateTime.UtcNow);
                                }
                                unidadDb.Estado = "disponible";
                                _context.UnidadHabitacionals.Update(unidadDb);
                                await _context.SaveChangesAsync();
                            }
                        }
                    }



                    // handle image upload on edit - replace existing images with the new one
                    if (ImageFile != null && ImageFile.Length > 0)
                    {
                        // capture existing images before adding the new one
                        var existingImages = _context.ImagenUnidads
                            .Where(i => i.IdUnidad == unidadHabitacional.IdUnidad)
                            .ToList();

                        var uploads = Path.Combine(_env.WebRootPath, "uploads", "unidades");
                        if (!Directory.Exists(uploads)) Directory.CreateDirectory(uploads);

                        var fileName = $"unidad_{unidadHabitacional.IdUnidad}_{Guid.NewGuid()}{Path.GetExtension(ImageFile.FileName)}";
                        var filePath = Path.Combine(uploads, fileName);

                        using (var stream = System.IO.File.Create(filePath))
                        {
                            await ImageFile.CopyToAsync(stream);
                        }

                        var img = new ImagenUnidad
                        {
                            Url = $"/uploads/unidades/{fileName}",
                            Descripcion = "Imagen principal",
                            IdUnidad = unidadHabitacional.IdUnidad
                        };

                        _context.ImagenUnidads.Add(img);
                        await _context.SaveChangesAsync();
                        _logger.LogInformation("Created ImagenUnidad record with Url {Url}", img.Url);

                        // remove old image files and records (exclude the newly created one)
                        foreach (var old in existingImages)
                        {
                            try
                            {
                                var physical = Path.Combine(_env.WebRootPath, old.Url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                                if (System.IO.File.Exists(physical))
                                {
                                    System.IO.File.Delete(physical);
                                    _logger.LogInformation("Deleted old unidad image file {Path}", physical);
                                }
                            }
                            catch (Exception ex)
                            {
                                _logger.LogWarning(ex, "Failed deleting old image file for ImagenUnidad {Id}", old.IdImagenUnidad);
                            }

                            // detach and remove DB record
                            try
                            {
                                _context.ImagenUnidads.Remove(old);
                            }
                            catch (Exception ex)
                            {
                                _logger.LogWarning(ex, "Failed removing ImagenUnidad record {Id}", old.IdImagenUnidad);
                            }
                        }

                        await _context.SaveChangesAsync();
                    }
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!UnidadHabitacionalExists(unidadHabitacional.IdUnidad))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                if (isAjax)
                {
                    // reload the updated entity including related data so client can update UI correctly
                    var updated = await _context.UnidadHabitacionals
                        .Include(u => u.ImagenUnidads)
                        .Include(u => u.ContratoAlquilers)
                            .ThenInclude(c => c.IdUsuarioNavigation)
                        .FirstOrDefaultAsync(u => u.IdUnidad == unidadHabitacional.IdUnidad);

                    var imgUrl = updated?.ImagenUnidads?.FirstOrDefault()?.Url;
                    if (string.IsNullOrEmpty(imgUrl)) imgUrl = Url.Content("~/img/placeholder-unidad.jpg");

                    // prefer an active contrato when reporting the current inquilino
                    var activeContrato = updated?.ContratoAlquilers?.FirstOrDefault(c => string.Equals(c.Estado, "activo", StringComparison.OrdinalIgnoreCase));
                    var inquilinoName = activeContrato?.IdUsuarioNavigation?.Nombre;

                    _logger.LogInformation("Edit saved for unidad {Id}", unidadHabitacional.IdUnidad);
                    return Json(new
                    {
                        success = true,
                        id = updated?.IdUnidad,
                        numero = updated?.Numero,
                        tipo = updated?.Tipo,
                        estado = updated?.Estado,
                        descripcion = updated?.Descripcion,
                        imgUrl,
                        inquilino = inquilinoName
                    });
                }

                return RedirectToAction(nameof(Index));
            }
            ViewData["IdCondominio"] = new SelectList(_context.Condominios, "IdCondominio", "IdCondominio", unidadHabitacional.IdCondominio);
            if (isAjax)
            {
                // return the partial so client can replace the offcanvas with validation errors
                return PartialView("_EditPartial", unidadHabitacional);
            }
            return View(unidadHabitacional);
        }

        // GET: UnidadHabitacionals/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var unidadHabitacional = await _context.UnidadHabitacionals
                .Include(u => u.IdCondominioNavigation)
                .FirstOrDefaultAsync(m => m.IdUnidad == id);
            if (unidadHabitacional == null)
            {
                return NotFound();
            }

            return View(unidadHabitacional);
        }

        // POST: UnidadHabitacionals/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var unidadHabitacional = await _context.UnidadHabitacionals.FindAsync(id);
            if (unidadHabitacional != null)
            {
                _context.UnidadHabitacionals.Remove(unidadHabitacional);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool UnidadHabitacionalExists(int id)
        {
            return _context.UnidadHabitacionals.Any(e => e.IdUnidad == id);
        }
    }
}

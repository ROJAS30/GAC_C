using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PROTOTIPO.Helpers;
using PROTOTIPO.Models;
using PROTOTIPO.Services;
using Microsoft.Extensions.Configuration;

public class SolicitudesIngresoController : Controller
{
    private readonly AppDbContext _context;
    private readonly EmailServices _emailService;
    private readonly IConfiguration _config;

    public SolicitudesIngresoController(AppDbContext context, EmailServices emailService, IConfiguration config)
    {
        _context = context;
        _emailService = emailService;
        _config = config;
    }

    // =========================
    // LANDING FORM (PUBLICO)
    // =========================
    [HttpGet]
    public IActionResult Create()
    {
        ViewBag.Unidades = _context.UnidadHabitacionals
            .Where(u => u.Estado == "Disponible")
            .ToList();

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SolicitudIngreso model)
    {
        if (!ModelState.IsValid)
        {
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return Json(new { success = false, message = "Datos inválidos" });

            ViewBag.Unidades = _context.UnidadHabitacionals
                .Where(u => u.Estado == "Disponible")
                .ToList();

            return View(model);
        }

        var form = HttpContext.Request.Form;
        var telefonoForm = form["Telefono"].FirstOrDefault();
        model.Telefono = telefonoForm;
        // Normalizar contacto: prefer model.Contacto, luego form["Contacto"], luego telefono
        if (string.IsNullOrWhiteSpace(model.Contacto))
        {
            var contacto = form["Contacto"].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(contacto))
            {
                var email = form["Email"].FirstOrDefault();
                contacto = !string.IsNullOrWhiteSpace(email) ? email : telefonoForm;
            }

            model.Contacto = contacto;
        }

        // Validación adicional: nombre y al menos contacto o teléfono
        if (string.IsNullOrWhiteSpace(model.NombreSolicitante) ||
     string.IsNullOrWhiteSpace(model.Apellido) ||
     string.IsNullOrWhiteSpace(model.Contacto))
        {
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return Json(new { success = false, message = "Complete los campos obligatorios: nombre, apellido y contacto." });

            ModelState.AddModelError("", "Complete los campos obligatorios: nombre, apellido y contacto.");
            ViewBag.Unidades = _context.UnidadHabitacionals
                .Where(u => u.Estado == "Disponible")
                .ToList();

            return View(model);
        }

        model.Fecha = DateTime.Now;
        model.Estado = "pendiente";

        _context.SolicitudIngresos.Add(model);
        await _context.SaveChangesAsync();

        var trabaja = form["Trabaja"].FirstOrDefault() == "true";

        if (trabaja)
        {
            var referenciaLaboral = new ReferenciaLaboral
            {
                IdSolicitud = model.IdSolicitud,
                Trabaja = true,
                TipoTrabajo = form["TipoTrabajo"].FirstOrDefault(),
                Empresa = form["Empresa"].FirstOrDefault(),
                Cargo = form["Cargo"].FirstOrDefault(),
                TiempoLaborando = form["TiempoLaborando"].FirstOrDefault(),
                IngresoMensual = decimal.TryParse(form["IngresoMensual"], out var ingreso)
                    ? ingreso
                    : null,
                TelefonoEmpresa = form["TelefonoEmpresa"].FirstOrDefault(),
                DireccionEmpresa = form["DireccionEmpresa"].FirstOrDefault()
            };

            _context.ReferenciaLaborals.Add(referenciaLaboral);
            await _context.SaveChangesAsync();
        }

        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            return Json(new { success = true });

        return RedirectToAction("Gracias");
    }

    public IActionResult Gracias()
    {
        return View();
    }

    // =========================
    // PANEL ADMIN
    // =========================
    public async Task<IActionResult> Index(string estado = null)
    {
        var query = _context.SolicitudIngresos
            .Include(s => s.IdUnidadNavigation)
            .AsQueryable();

        if (!string.IsNullOrEmpty(estado))
            query = query.Where(s => s.Estado == estado);

        var lista = await query
            .OrderByDescending(s => s.Fecha)
            .ToListAsync();

        return View(lista);
    }

    // =========================
    // DETALLE
    // =========================
    public async Task<IActionResult> Details(int id)
    {
        var solicitud = await _context.SolicitudIngresos
        .Include(s => s.IdUnidadNavigation)
            .ThenInclude(u => u.ImagenUnidads)
        .Include(s => s.ReferenciaLaboral)
        .FirstOrDefaultAsync(s => s.IdSolicitud == id);

        if (solicitud == null)
            return NotFound();

        return View(solicitud);
    }

    // =========================
    // APROBAR
    // =========================
    [HttpPost]
    public async Task<IActionResult> Aprobar(int id)
    {
        var solicitud = await _context.SolicitudIngresos.FindAsync(id);

        if (solicitud == null)
            return NotFound();

        solicitud.Estado = "aprobada";
        await _context.SaveChangesAsync();

        try
        {
            var html = EmailTemplates.Aprobada(solicitud.NombreSolicitante);

            await _emailService.SendEmailAsync(
                solicitud.Contacto,
                "Solicitud aprobada - Los Almendros",
                html
            );

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return Json(new { success = true, message = "Correo enviado correctamente.", estado = solicitud.Estado });
            }

            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return Json(new { success = false, message = "Error al enviar correo." });
            }

            return Content(ex.ToString());
        }
    }

    // =========================
    // RECHAZAR
    // =========================
    [HttpPost]
    public async Task<IActionResult> Rechazar(int id)
    {
        var solicitud = await _context.SolicitudIngresos.FindAsync(id);

        if (solicitud == null)
            return NotFound();

        solicitud.Estado = "rechazada";

        await _context.SaveChangesAsync();

        try
        {
            var html = EmailTemplates.Rechazada(solicitud.NombreSolicitante);

            await _emailService.SendEmailAsync(
                solicitud.Contacto,
                "Solicitud rechazada - Los Almendros",
                html
            );

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return Json(new { success = true, message = "Correo enviado correctamente.", estado = solicitud.Estado });
            }

            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                return Json(new { success = false, message = "Error al enviar correo." });
            }

            return Content(ex.ToString());
        }
    }

    // =========================
    // ELIMINAR
    // =========================
    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var solicitud = await _context.SolicitudIngresos.FindAsync(id);

        if (solicitud == null)
        {
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return Json(new { success = false, message = "Solicitud no encontrada." });

            return NotFound();
        }

        _context.SolicitudIngresos.Remove(solicitud);
        await _context.SaveChangesAsync();

        if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
        {
            return Json(new { success = true, message = "Solicitud eliminada." });
        }

        return RedirectToAction(nameof(Index));
    }
}

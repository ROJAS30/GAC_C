using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PROTOTIPO.Models.ViewModel;
using PROTOTIPO.Models;

namespace PROTOTIPO.Controllers
{
    public class PagoesController : Controller
    {
        private readonly AppDbContext _context;

        public PagoesController(AppDbContext context)
        {
            _context = context;
        }

        // GET: Pagoes
        public async Task<IActionResult> Index(int? inquilinoId, int? mes, int? anio)
        {
            var query = _context.Pagos
                .Include(p => p.IdContratoNavigation)
                    .ThenInclude(c => c.IdUsuarioNavigation)
                .Include(p => p.IdContratoNavigation)
                    .ThenInclude(c => c.IdUnidadNavigation)
                .Include(p => p.IdCuotaNavigation)
                    .ThenInclude(c => c.IdUnidadNavigation)
                .AsQueryable();

            // FILTRO INQUILINO
            if (inquilinoId.HasValue)
            {
                query = query.Where(p =>
                    p.IdContratoNavigation != null &&
                    p.IdContratoNavigation.IdUsuario == inquilinoId);
            }

            // FILTRO MES
            if (mes.HasValue)
            {
                query = query.Where(p => p.Fecha.HasValue && p.Fecha.Value.Month == mes);
            }

            // FILTRO AÑO
            if (anio.HasValue)
            {
                query = query.Where(p => p.Fecha.HasValue && p.Fecha.Value.Year == anio);
            }

            var pagos = await query
                .OrderByDescending(p => p.Fecha)
                .ToListAsync();

            var result = pagos.Select(p => new PagoDTO
            {
                IdPago = p.IdPago,

                // ← AGREGA ESTA LÍNEA
                IdUsuario = p.IdContratoNavigation?.IdUsuario,

                Residente =
    (
        (p.IdContratoNavigation?.IdUsuarioNavigation?.Nombre ?? "") + " " +
        (p.IdContratoNavigation?.IdUsuarioNavigation?.Apellido ?? "")
    ).Trim()
    ?? p.IdCuotaNavigation?.IdUnidadNavigation?.ContratoAlquilers?
        .OrderByDescending(c => c.IdContrato)
        .Select(c =>
            ((c.IdUsuarioNavigation!.Nombre ?? "") + " " +
             (c.IdUsuarioNavigation.Apellido ?? "")).Trim())
        .FirstOrDefault()
    ?? "Sin residente",

                Unidad =
                    p.IdContratoNavigation?.IdUnidadNavigation?.Numero
                    ?? p.IdCuotaNavigation?.IdUnidadNavigation?.Numero
                    ?? "N/A",

                TipoPago = p.TipoPago,
                Monto = p.Monto,
                Fecha = p.Fecha,
                Estado = p.EstadoPago
            }).ToList();

            ViewData["Inquilinos"] = await _context.Usuarios
    .OrderBy(u => u.Nombre)
    .Select(u => new
    {
        u.IdUsuario,
        Nombre = u.Nombre + " " + u.Apellido
    })
    .ToListAsync();

            ViewData["InquilinoId"] = inquilinoId;
            ViewData["Mes"] = mes;
            ViewData["Anio"] = anio;

            // =====================================
            // CUENTAS POR COBRAR (ALQUILER + MANTENIMIENTO)
            // =====================================

            var cuentasCobrar = new List<object>();


            for (int i = 5; i >= 0; i--)
            {
                var fecha = DateTime.Now.AddMonths(-i);


                var pendiente = await _context.Pagos
                    .Where(p =>
                        p.EstadoPago == "Pendiente" &&
                        p.Fecha.HasValue &&
                        p.Fecha.Value.Month == fecha.Month &&
                        p.Fecha.Value.Year == fecha.Year)
                    .SumAsync(p => p.Monto ?? 0);



                cuentasCobrar.Add(new
                {
                    Mes = fecha.ToString("MMMM"),
                    Monto = pendiente
                });
            }


            ViewBag.CuentasCobrar = cuentasCobrar;

            return View(result);


        }
        // GET: Pagoes/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var pago = await _context.Pagos
                .Include(p => p.IdContratoNavigation)
                .Include(p => p.IdCuotaNavigation)
                .FirstOrDefaultAsync(m => m.IdPago == id);

            if (pago == null)
                return NotFound();

            return View(pago);
        }

        // GET: Pagoes/Create
        public IActionResult Create()
        {
            ViewData["IdContrato"] = new SelectList(
                _context.ContratoAlquilers
                    .Include(c => c.IdUsuarioNavigation)
                    .Select(c => new
                    {
                        c.IdContrato,
                        Nombre = c.IdUsuarioNavigation.Nombre + " " +
                                 c.IdUsuarioNavigation.Apellido +
                                " - Contrato #" + c.IdContrato

                    }),
                "IdContrato",
                "Nombre"
            );

            ViewData["IdCuota"] = new SelectList(
                _context.CuotaMantenimientos
                    .Include(c => c.IdUnidadNavigation)
                    .ThenInclude(u => u.ContratoAlquilers)
                    .ThenInclude(ct => ct.IdUsuarioNavigation)
                    .Select(c => new
                    {
                        c.IdCuota,
                        Nombre = "Cuota #" + c.IdCuota + " - " +
                                 c.IdUnidadNavigation.ContratoAlquilers
                                     .OrderByDescending(x => x.IdContrato)
                                     .Select(x => x.IdUsuarioNavigation.Nombre + " " +
                                         x.IdUsuarioNavigation.Apellido)
                                     .FirstOrDefault()
                    }),
                "IdCuota",
                "Nombre"
            );

            return View();
        }
        // POST: Pagoes/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdPago,Fecha,Monto,MetodoPago,EstadoPago,IdCuota,IdContrato,TipoPago")] Pago pago)
        {
            // 🔥 REGLAS DE NEGOCIO ANTES DE GUARDAR

                // Para 'Alquiler' se requiere contrato y no aplica cuota
                if (pago.TipoPago == "Alquiler")
                {
                    pago.IdCuota = null;

                    if (pago.IdContrato == null)
                    {
                        ModelState.AddModelError("", "Debe seleccionar un contrato para Alquiler");
                    }
                }
                // Para 'Mantenimiento' se requiere cuota y no aplica contrato
                else if (pago.TipoPago == "Mantenimiento")
                {
                    pago.IdContrato = null;

                    if (pago.IdCuota == null)
                    {
                        ModelState.AddModelError("", "Debe seleccionar una cuota de mantenimiento");
                    }
                }
                // Para 'Otro' no forzamos la limpieza de IdContrato/IdCuota: dejamos lo que el usuario haya seleccionado
                else if (pago.TipoPago == "Otro")
                {
                    // No modificar IdContrato/IdCuota: permiten guardar relación con unidad o residente si el usuario la indicó
                }

                if (!ModelState.IsValid)
                {
                ViewData["IdContrato"] = new SelectList(_context.ContratoAlquilers, "IdContrato", "IdContrato", pago.IdContrato);
                ViewData["IdCuota"] = new SelectList(_context.CuotaMantenimientos, "IdCuota", "IdCuota", pago.IdCuota);
                return View(pago);
            }

            _context.Add(pago);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // GET: Pagoes/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var pago = await _context.Pagos.FindAsync(id);

            if (pago == null)
                return NotFound();

            ViewData["IdContrato"] = new SelectList(_context.ContratoAlquilers, "IdContrato", "IdContrato", pago.IdContrato);
            ViewData["IdCuota"] = new SelectList(_context.CuotaMantenimientos, "IdCuota", "IdCuota", pago.IdCuota);

            return View(pago);
        }

        // POST: Pagoes/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("IdPago,Fecha,Monto,MetodoPago,EstadoPago,IdCuota,IdContrato,TipoPago")] Pago pago)
        {
            if (id != pago.IdPago)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(pago);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!PagoExists(pago.IdPago))
                        return NotFound();
                    else
                        throw;
                }

                return RedirectToAction(nameof(Index));
            }

            ViewData["IdContrato"] = new SelectList(_context.ContratoAlquilers, "IdContrato", "IdContrato", pago.IdContrato);
            ViewData["IdCuota"] = new SelectList(_context.CuotaMantenimientos, "IdCuota", "IdCuota", pago.IdCuota);

            return View(pago);
        }

        // GET: Pagoes/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var pago = await _context.Pagos
                .Include(p => p.IdContratoNavigation)
                .Include(p => p.IdCuotaNavigation)
                .FirstOrDefaultAsync(m => m.IdPago == id);

            if (pago == null)
                return NotFound();

            return View(pago);
        }

        // POST: Pagoes/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var pago = await _context.Pagos.FindAsync(id);

            if (pago != null)
                _context.Pagos.Remove(pago);

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool PagoExists(int id)
        {
            return _context.Pagos.Any(e => e.IdPago == id);
        }
        public async Task<IActionResult> Historial(int id, int? mes, int? anio, string? estado)
        {
            var query = _context.Pagos
                .Include(p => p.IdContratoNavigation)
                    .ThenInclude(c => c.IdUsuarioNavigation)
                .Include(p => p.IdContratoNavigation)
                    .ThenInclude(c => c.IdUnidadNavigation)
                .Include(p => p.IdCuotaNavigation)
                    .ThenInclude(c => c.IdUnidadNavigation)
                .Where(p =>
                    (p.IdContratoNavigation != null && p.IdContratoNavigation.IdUsuario == id)
                )
                .AsQueryable();

            // FILTRO MES
            if (mes.HasValue)
                query = query.Where(p => p.Fecha.HasValue && p.Fecha.Value.Month == mes);

            // FILTRO AÑO
            if (anio.HasValue)
                query = query.Where(p => p.Fecha.HasValue && p.Fecha.Value.Year == anio);

            // FILTRO ESTADO
            if (!string.IsNullOrEmpty(estado))
                query = query.Where(p => p.EstadoPago == estado);

            var historial = await query
                .OrderByDescending(p => p.Fecha)
                .Select(p => new PagoDTO
                {
                    IdPago = p.IdPago,
                    IdUsuario = p.IdContratoNavigation!.IdUsuario,

                    Residente = p.IdContratoNavigation!.IdUsuarioNavigation!.Nombre,

                    Unidad =
                        p.IdContratoNavigation != null
                            ? p.IdContratoNavigation.IdUnidadNavigation!.Numero
                            : p.IdCuotaNavigation!.IdUnidadNavigation!.Numero,

                    TipoPago = p.TipoPago,
                    Monto = p.Monto,
                    Fecha = p.Fecha,
                    Estado = p.EstadoPago
                })
                .ToListAsync();

            ViewBag.Residente = historial.FirstOrDefault()?.Residente;

            ViewData["Mes"] = mes;
            ViewData["Anio"] = anio;
            ViewData["Estado"] = estado;

            return View(historial);
        }
    }
}
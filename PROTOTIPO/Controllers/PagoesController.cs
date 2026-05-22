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
        public async Task<IActionResult> Index()
        {
            var pagos = await _context.Pagos
                .Include(p => p.IdContratoNavigation)
                    .ThenInclude(c => c.IdUsuarioNavigation)
                .Include(p => p.IdContratoNavigation)
                    .ThenInclude(c => c.IdUnidadNavigation)
                .Include(p => p.IdCuotaNavigation)
                    .ThenInclude(c => c.IdUnidadNavigation)
                        .ThenInclude(u => u.ContratoAlquilers)
                            .ThenInclude(c => c.IdUsuarioNavigation)
                .OrderByDescending(p => p.Fecha)
                .ToListAsync();

            var result = pagos.Select(p => new PagoDTO
            {
                Residente =
                    p.IdContratoNavigation?.IdUsuarioNavigation?.Nombre
                    ?? p.IdCuotaNavigation?.IdUnidadNavigation?.ContratoAlquilers?
                        .OrderByDescending(c => c.IdContrato)
                        .Select(c => c.IdUsuarioNavigation?.Nombre)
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

            return View(result);
        }

        // GET: Pagoes/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var pago = await _context.Pagos
                .Include(p => p.IdContratoNavigation)
                .Include(p => p.IdCuotaNavigation)
                .FirstOrDefaultAsync(m => m.IdPago == id);
            if (pago == null)
            {
                return NotFound();
            }

            return View(pago);
        }

        // GET: Pagoes/Create
        public IActionResult Create()
        {
            ViewData["IdContrato"] = new SelectList(_context.ContratoAlquilers, "IdContrato", "IdContrato");
            ViewData["IdCuota"] = new SelectList(_context.CuotaMantenimientos, "IdCuota", "IdCuota");
            return View();
        }

        // POST: Pagoes/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdPago,Fecha,Monto,MetodoPago,EstadoPago,IdCuota,IdContrato,TipoPago")] Pago pago)
        {
            if (ModelState.IsValid)
            {
                _context.Add(pago);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["IdContrato"] = new SelectList(_context.ContratoAlquilers, "IdContrato", "IdContrato", pago.IdContrato);
            ViewData["IdCuota"] = new SelectList(_context.CuotaMantenimientos, "IdCuota", "IdCuota", pago.IdCuota);
            return View(pago);
        }

        // GET: Pagoes/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var pago = await _context.Pagos.FindAsync(id);
            if (pago == null)
            {
                return NotFound();
            }
            ViewData["IdContrato"] = new SelectList(_context.ContratoAlquilers, "IdContrato", "IdContrato", pago.IdContrato);
            ViewData["IdCuota"] = new SelectList(_context.CuotaMantenimientos, "IdCuota", "IdCuota", pago.IdCuota);
            return View(pago);
        }

        // POST: Pagoes/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("IdPago,Fecha,Monto,MetodoPago,EstadoPago,IdCuota,IdContrato,TipoPago")] Pago pago)
        {
            if (id != pago.IdPago)
            {
                return NotFound();
            }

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
            ViewData["IdContrato"] = new SelectList(_context.ContratoAlquilers, "IdContrato", "IdContrato", pago.IdContrato);
            ViewData["IdCuota"] = new SelectList(_context.CuotaMantenimientos, "IdCuota", "IdCuota", pago.IdCuota);
            return View(pago);
        }

        // GET: Pagoes/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var pago = await _context.Pagos
                .Include(p => p.IdContratoNavigation)
                .Include(p => p.IdCuotaNavigation)
                .FirstOrDefaultAsync(m => m.IdPago == id);
            if (pago == null)
            {
                return NotFound();
            }

            return View(pago);
        }

        // POST: Pagoes/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var pago = await _context.Pagos.FindAsync(id);
            if (pago != null)
            {
                _context.Pagos.Remove(pago);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool PagoExists(int id)
        {
            return _context.Pagos.Any(e => e.IdPago == id);
        }
    }
}

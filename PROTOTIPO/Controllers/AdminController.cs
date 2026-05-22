using PROTOTIPO.Models;
using PROTOTIPO.Models.ViewModel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PROTOTIPO.Models;
using PROTOTIPO.Models.ViewModel;   
namespace PROTOTIPO.Controllers
{
    public class AdminController : Controller
    {
        private readonly AppDbContext _context;

        public AdminController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Dashboard()
        {
            ViewBag.AdminName = User.Identity?.Name ?? "Administrador";
            var model = new DashboardVM();

            var now = DateTime.Now;

            // =========================
            // MÉTRICAS GENERALES
            // =========================

            model.TotalUnidades = _context.UnidadHabitacionals.Count();

            model.ResidentesActivos = _context.Usuarios
                .Count(u => u.IdRolNavigation.Nombre == "Inquilino");

            model.CuotasPendientes = _context.Pagos
                .Count(p => p.EstadoPago != null &&
                            p.EstadoPago.Trim().ToLower() == "pendiente");

            // =========================
            // INGRESOS DEL MES (CORREGIDO)
            // =========================

            model.IngresosMes = _context.Pagos
                .Where(p =>
                 p.EstadoPago != null &&
                 p.EstadoPago.Trim().ToLower() == "Completado" &&
                 p.Fecha.HasValue &&
                 p.Fecha.Value.Month == now.Month &&
                 p.Fecha.Value.Year == now.Year
                )
                .Sum(p => p.Monto) ?? 0;

            // =========================
            // ESTADO DE UNIDADES
            // =========================

            model.EstadoUnidades = new EstadoUnidadesDTO
            {
                Ocupadas = _context.UnidadHabitacionals.Count(u => u.Estado == "Ocupado"),
                Disponibles = _context.UnidadHabitacionals.Count(u => u.Estado == "Disponible"),
                EnProceso = _context.UnidadHabitacionals.Count(u => u.Estado == "En Proceso")
            };

            // =========================
            // ACTIVIDADES RECIENTES
            // =========================

            var actividades = new List<ActividadDTO>();

            // 🔧 MANTENIMIENTO
            actividades.AddRange(
                _context.IncidenciaMantenimientos
                .Select(i => new ActividadDTO
                {
                    Descripcion = i.Descripcion,
                    Fecha = i.FechaSolicitud ?? DateTime.Now,
                    Tipo = "Mantenimiento"
                })
            );

            // 💰 PAGOS
            actividades.AddRange(
                _context.Pagos
                .Select(p => new ActividadDTO
                {
                    Descripcion = "Pago recibido - " + (p.TipoPago ?? "General"),
                    Fecha = p.Fecha ?? DateTime.Now,
                    Tipo = "Pago"
                })
            );

            // 📨 SOLICITUDES (si tienes tabla)
           // actividades.AddRange(
               // _context.SolicitudIngreso
               // .Select(s => new ActividadDTO
               // {
                   // Descripcion = s.Descripcion,
                   // Fecha = s.Fecha ?? DateTime.Now,
                   // Tipo = "Solicitud"
               // })
            //);

            // 🔥 ORDENAR Y LIMITAR
            model.ActividadesRecientes = actividades
                .OrderByDescending(a => a.Fecha)
                .Take(5)
                .ToList();

            // =========================
            // PAGOS RECIENTES
            // =========================
            // Load recent pagos with necessary navigations and map in memory to avoid translation issues
            var pagos = _context.Pagos
                .OrderByDescending(p => p.Fecha)
                .Take(5)
                .Include(p => p.IdContratoNavigation)
                    .ThenInclude(c => c.IdUnidadNavigation)
                .Include(p => p.IdContratoNavigation)
                    .ThenInclude(c => c.IdUsuarioNavigation)
                .Include(p => p.IdCuotaNavigation)
                    .ThenInclude(q => q.IdUnidadNavigation)
                        .ThenInclude(u => u.ContratoAlquilers)
                            .ThenInclude(ca => ca.IdUsuarioNavigation)
                .ToList();

            model.PagosRecientes = pagos.Select(p => {
                // determine residente
                string residente = "No asignado";
                if (p.IdContratoNavigation != null && p.IdContratoNavigation.IdUsuarioNavigation != null)
                {
                    residente = p.IdContratoNavigation.IdUsuarioNavigation.Nombre;
                }
                else if (p.IdCuotaNavigation?.IdUnidadNavigation?.ContratoAlquilers != null)
                {
                    residente = p.IdCuotaNavigation.IdUnidadNavigation.ContratoAlquilers
                        .OrderByDescending(c => c.IdContrato)
                        .Select(c => c.IdUsuarioNavigation?.Nombre)
                        .FirstOrDefault() ?? "Sin residente";
                }

                // determine unidad
                string unidad = p.IdContratoNavigation != null
                    ? p.IdContratoNavigation.IdUnidadNavigation?.Numero
                    : p.IdCuotaNavigation?.IdUnidadNavigation?.Numero;

                // determine tipo
                string tipo = !string.IsNullOrWhiteSpace(p.TipoPago)
                    ? p.TipoPago.Trim()
                    : (p.IdContratoNavigation != null ? "Contrato" : (p.IdCuotaNavigation != null ? "Cuota" : "General"));

                // determine estado
                string estado = !string.IsNullOrWhiteSpace(p.EstadoPago) ? p.EstadoPago.Trim() : "Desconocido";

                return new PagoDTO
                {
                    Residente = residente,
                    Unidad = unidad,
                    TipoPago = tipo,
                    Monto = p.Monto ?? 0,
                    Fecha = p.Fecha,
                    Estado = estado
                };
            }).ToList();

            return View(model);
        }

        public IActionResult Index()
        {
            return View();
        }
    }
}


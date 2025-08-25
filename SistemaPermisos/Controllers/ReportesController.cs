using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaPermisos.Data;
using SistemaPermisos.Models;
using SistemaPermisos.Services;
using SistemaPermisos.ViewModels;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace SistemaPermisos.Controllers
{
    public class ReportesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IAuditService _auditService;

        public ReportesController(ApplicationDbContext context, IAuditService auditService)
        {
            _context = context;
            _auditService = auditService;
        }

        // GET: Reportes
        public async Task<IActionResult> Index()
        {
            var usuarioId = HttpContext.Session.GetInt32("UsuarioId");
            var usuarioRol = HttpContext.Session.GetString("UsuarioRol");

            if (usuarioId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            try
            {
                var reportes = await _context.ReportesDanos
                    .Include(r => r.Usuario)
                    .OrderByDescending(r => r.FechaReporte)
                    .ToListAsync();

                return View(reportes);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error al cargar reportes: {ex.Message}");
                TempData["ErrorMessage"] = "Error al cargar los reportes.";
                return View(new List<ReporteDano>());
            }
        }

        // GET: Reportes/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var usuarioId = HttpContext.Session.GetInt32("UsuarioId");
            if (usuarioId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            try
            {
                var reporte = await _context.ReportesDanos
                    .Include(r => r.Usuario)
                    .FirstOrDefaultAsync(m => m.Id == id);

                if (reporte == null)
                {
                    return NotFound();
                }

                return View(reporte);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error al cargar reporte: {ex.Message}");
                TempData["ErrorMessage"] = "Error al cargar el reporte.";
                return RedirectToAction(nameof(Index));
            }
        }

        // GET: Reportes/Create
        public IActionResult Create()
        {
            var usuarioId = HttpContext.Session.GetInt32("UsuarioId");
            if (usuarioId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            return View(new ReporteViewModel());
        }

        // POST: Reportes/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ReporteViewModel model)
        {
            var usuarioId = HttpContext.Session.GetInt32("UsuarioId");
            if (usuarioId == null)
            {
                return Json(new { success = false, message = "Sesión expirada. Por favor, inicie sesión nuevamente." });
            }

            System.Diagnostics.Debug.WriteLine("=== INICIO CREATE REPORTE ===");
            System.Diagnostics.Debug.WriteLine($"ModelState.IsValid: {ModelState.IsValid}");

            if (!ModelState.IsValid)
            {
                var errors = ModelState
                    .Where(x => x.Value.Errors.Count > 0)
                    .Select(x => new { Field = x.Key, Errors = x.Value.Errors.Select(e => e.ErrorMessage) })
                    .ToList();

                foreach (var error in errors)
                {
                    System.Diagnostics.Debug.WriteLine($"Error en {error.Field}: {string.Join(", ", error.Errors)}");
                }

                return Json(new { success = false, message = "Por favor, complete todos los campos requeridos.", errors });
            }

            try
            {
                string? rutaImagen = null;

                // Procesar imagen si se subió
                if (model.Imagen != null && model.Imagen.Length > 0)
                {
                    var extensionesPermitidas = new[] { ".jpg", ".jpeg", ".png", ".gif" };
                    var extension = Path.GetExtension(model.Imagen.FileName).ToLowerInvariant();

                    if (!extensionesPermitidas.Contains(extension))
                    {
                        return Json(new { success = false, message = "Solo se permiten archivos de imagen (jpg, jpeg, png, gif)." });
                    }

                    if (model.Imagen.Length > 5 * 1024 * 1024) // 5MB
                    {
                        return Json(new { success = false, message = "El archivo no puede ser mayor a 5MB." });
                    }

                    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "reportes");
                    if (!Directory.Exists(uploadsFolder))
                    {
                        Directory.CreateDirectory(uploadsFolder);
                    }

                    var fileName = $"{Guid.NewGuid()}{extension}";
                    var filePath = Path.Combine(uploadsFolder, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await model.Imagen.CopyToAsync(stream);
                    }

                    rutaImagen = $"/uploads/reportes/{fileName}";
                }

                var reporte = new ReporteDano
                {
                    Equipo = model.Equipo,
                    Ubicacion = model.Ubicacion,
                    Descripcion = model.Descripcion,
                    RutaImagen = rutaImagen,
                    UsuarioId = usuarioId.Value,
                    FechaReporte = DateTime.Now,
                    Estado = "Pendiente"
                };

                _context.Add(reporte);
                await _context.SaveChangesAsync();

                // Registrar en auditoría
                try
                {
                    await _auditService.LogActivityAsync(
                        usuarioId.Value,
                        "Crear",
                        "ReporteDano",
                        reporte.Id,
                        null,
                        null,
                        $"Reporte creado: {reporte.Equipo} - {reporte.Ubicacion}"
                    );
                }
                catch (Exception auditEx)
                {
                    System.Diagnostics.Debug.WriteLine($"Error en auditoría: {auditEx.Message}");
                }

                System.Diagnostics.Debug.WriteLine("=== REPORTE CREADO EXITOSAMENTE ===");
                return Json(new { success = true, message = "Reporte enviado correctamente." });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error al crear reporte: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"StackTrace: {ex.StackTrace}");
                return Json(new { success = false, message = "Ocurrió un error al procesar su solicitud." });
            }
        }

        // GET: Reportes/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var usuarioId = HttpContext.Session.GetInt32("UsuarioId");
            var usuarioRol = HttpContext.Session.GetString("UsuarioRol");

            if (usuarioId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            try
            {
                var reporte = await _context.ReportesDanos.FindAsync(id);
                if (reporte == null)
                {
                    return NotFound();
                }

                // Solo el creador o admin puede editar
                if (reporte.UsuarioId != usuarioId && usuarioRol != "Admin")
                {
                    return Forbid();
                }

                var viewModel = new ReporteViewModel
                {
                    Equipo = reporte.Equipo,
                    Ubicacion = reporte.Ubicacion,
                    Descripcion = reporte.Descripcion
                };

                ViewBag.ReporteId = reporte.Id;
                ViewBag.ImagenActual = reporte.RutaImagen;

                return View(viewModel);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error al cargar reporte para editar: {ex.Message}");
                TempData["ErrorMessage"] = "Error al cargar el reporte.";
                return RedirectToAction(nameof(Index));
            }
        }

        // POST: Reportes/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ReporteViewModel model)
        {
            var usuarioId = HttpContext.Session.GetInt32("UsuarioId");
            var usuarioRol = HttpContext.Session.GetString("UsuarioRol");

            if (usuarioId == null)
            {
                return Json(new { success = false, message = "Sesión expirada." });
            }

            if (!ModelState.IsValid)
            {
                return Json(new { success = false, message = "Por favor, complete todos los campos requeridos." });
            }

            try
            {
                var reporte = await _context.ReportesDanos.FindAsync(id);
                if (reporte == null)
                {
                    return Json(new { success = false, message = "Reporte no encontrado." });
                }

                // Solo el creador o admin puede editar
                if (reporte.UsuarioId != usuarioId && usuarioRol != "Admin")
                {
                    return Json(new { success = false, message = "No tiene permisos para editar este reporte." });
                }

                // Actualizar campos
                reporte.Equipo = model.Equipo;
                reporte.Ubicacion = model.Ubicacion;
                reporte.Descripcion = model.Descripcion;

                // Procesar nueva imagen si se subió
                if (model.Imagen != null && model.Imagen.Length > 0)
                {
                    var extensionesPermitidas = new[] { ".jpg", ".jpeg", ".png", ".gif" };
                    var extension = Path.GetExtension(model.Imagen.FileName).ToLowerInvariant();

                    if (!extensionesPermitidas.Contains(extension))
                    {
                        return Json(new { success = false, message = "Solo se permiten archivos de imagen." });
                    }

                    // Eliminar imagen anterior si existe
                    if (!string.IsNullOrEmpty(reporte.RutaImagen))
                    {
                        var rutaAnterior = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", reporte.RutaImagen.TrimStart('/'));
                        if (System.IO.File.Exists(rutaAnterior))
                        {
                            System.IO.File.Delete(rutaAnterior);
                        }
                    }

                    var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "reportes");
                    if (!Directory.Exists(uploadsFolder))
                    {
                        Directory.CreateDirectory(uploadsFolder);
                    }

                    var fileName = $"{Guid.NewGuid()}{extension}";
                    var filePath = Path.Combine(uploadsFolder, fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await model.Imagen.CopyToAsync(stream);
                    }

                    reporte.RutaImagen = $"/uploads/reportes/{fileName}";
                }

                await _context.SaveChangesAsync();

                // Registrar en auditoría
                try
                {
                    await _auditService.LogActivityAsync(
                        usuarioId.Value,
                        "Editar",
                        "ReporteDano",
                        reporte.Id,
                        null,
                        null,
                        $"Reporte editado: {reporte.Equipo}"
                    );
                }
                catch (Exception auditEx)
                {
                    System.Diagnostics.Debug.WriteLine($"Error en auditoría: {auditEx.Message}");
                }

                return Json(new { success = true, message = "Reporte actualizado correctamente." });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error al editar reporte: {ex.Message}");
                return Json(new { success = false, message = "Ocurrió un error al actualizar el reporte." });
            }
        }

        // POST: Reportes/Resolve/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Resolve(int id, string resolucion, string observaciones)
        {
            var usuarioId = HttpContext.Session.GetInt32("UsuarioId");
            var usuarioRol = HttpContext.Session.GetString("UsuarioRol");

            if (usuarioId == null)
            {
                return Json(new { success = false, message = "Sesión expirada." });
            }

            if (usuarioRol != "Admin" && usuarioRol != "Supervisor")
            {
                return Json(new { success = false, message = "No tiene permisos para resolver reportes." });
            }

            if (string.IsNullOrWhiteSpace(resolucion))
            {
                return Json(new { success = false, message = "La resolución es obligatoria." });
            }

            try
            {
                var reporte = await _context.ReportesDanos.FindAsync(id);
                if (reporte == null)
                {
                    return Json(new { success = false, message = "Reporte no encontrado." });
                }

                reporte.Estado = resolucion;
                reporte.ObservacionesResolucion = observaciones;
                reporte.FechaResolucion = DateTime.Now;
                reporte.ResueltoPorId = usuarioId.Value;

                await _context.SaveChangesAsync();

                // Registrar en auditoría
                try
                {
                    await _auditService.LogActivityAsync(
                        usuarioId.Value,
                        "Resolver",
                        "ReporteDano",
                        reporte.Id,
                        null,
                        null,
                        $"Reporte resuelto: {resolucion}"
                    );
                }
                catch (Exception auditEx)
                {
                    System.Diagnostics.Debug.WriteLine($"Error en auditoría: {auditEx.Message}");
                }

                return Json(new { success = true, message = "Reporte resuelto correctamente." });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error al resolver reporte: {ex.Message}");
                return Json(new { success = false, message = "Ocurrió un error al resolver el reporte." });
            }
        }

        // POST: Reportes/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var usuarioId = HttpContext.Session.GetInt32("UsuarioId");
            var usuarioRol = HttpContext.Session.GetString("UsuarioRol");

            if (usuarioId == null)
            {
                return Json(new { success = false, message = "Sesión expirada." });
            }

            if (usuarioRol != "Admin")
            {
                return Json(new { success = false, message = "No tiene permisos para eliminar reportes." });
            }

            try
            {
                var reporte = await _context.ReportesDanos.FindAsync(id);
                if (reporte == null)
                {
                    return Json(new { success = false, message = "Reporte no encontrado." });
                }

                // Eliminar imagen si existe
                if (!string.IsNullOrEmpty(reporte.RutaImagen))
                {
                    var rutaImagen = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", reporte.RutaImagen.TrimStart('/'));
                    if (System.IO.File.Exists(rutaImagen))
                    {
                        System.IO.File.Delete(rutaImagen);
                    }
                }

                _context.ReportesDanos.Remove(reporte);
                await _context.SaveChangesAsync();

                // Registrar en auditoría
                try
                {
                    await _auditService.LogActivityAsync(
                        usuarioId.Value,
                        "Eliminar",
                        "ReporteDano",
                        reporte.Id,
                        null,
                        null,
                        $"Reporte eliminado: {reporte.Equipo}"
                    );
                }
                catch (Exception auditEx)
                {
                    System.Diagnostics.Debug.WriteLine($"Error en auditoría: {auditEx.Message}");
                }

                return Json(new { success = true, message = "Reporte eliminado correctamente." });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error al eliminar reporte: {ex.Message}");
                return Json(new { success = false, message = "Ocurrió un error al eliminar el reporte." });
            }
        }
    }
}

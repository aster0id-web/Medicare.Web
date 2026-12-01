using MediCare.Services;
using MediCare.Web.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace MediCare.Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IAppointmentService _appointmentService;
        private readonly IDoctorService _doctorService;

        public HomeController(
            ILogger<HomeController> logger,
            IAppointmentService appointmentService,
            IDoctorService doctorService)
        {
            _logger = logger;
            _appointmentService = appointmentService;
            _doctorService = doctorService;
        }

        public async Task<IActionResult> Index()
        {
            var specializations = await _appointmentService.GetSpecializationsAsync();
            ViewBag.SpecializationIds = specializations.ToDictionary(
                s => s.Name,
                s => s.Id,
                StringComparer.OrdinalIgnoreCase);
            return View();
        }

        public async Task<IActionResult> Doctors(string? search, int? specializationId)
        {
            var doctors = await _doctorService.GetAllDoctorsAsync();
            var specializations = await _appointmentService.GetSpecializationsAsync();

            var filteredDoctors = doctors.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                filteredDoctors = filteredDoctors.Where(doctor =>
                    $"{doctor.FirstName} {doctor.LastName}".Contains(term, StringComparison.OrdinalIgnoreCase));
            }

            if (specializationId.HasValue)
            {
                filteredDoctors = filteredDoctors.Where(doctor => doctor.SpecializationId == specializationId.Value);
            }

            var model = new DoctorsDirectoryViewModel
            {
                Doctors = filteredDoctors.ToList(),
                Specializations = specializations.ToList(),
                Search = search,
                SelectedSpecializationId = specializationId
            };

            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}

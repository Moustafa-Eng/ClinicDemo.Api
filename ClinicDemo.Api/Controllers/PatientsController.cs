using ClinicDemo.Api.DTOs;
using ClinicDemo.Data.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ClinicDemo.Api.Controllers
{
    [ApiController]
    [Route("api/patients")]
    [Authorize]
    public class PatientsController : ControllerBase
    {
        private readonly ClinicContext _db;

        public PatientsController(ClinicContext db) => _db = db;

        private int DoctorId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreatePatientRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
                return BadRequest(new { message = "Patient name is required." });

            if (request.Age is < 0 or > 130)
                return BadRequest(new { message = "Age must be between 0 and 130." });

            var patient = new Patient
            {
                DoctorId = DoctorId,
                Name = request.Name.Trim(),
                Age = request.Age,
                Address = request.Address,
                Complaint = request.Complaint,
                Diagnosis = request.Diagnosis
            };

            _db.Patients.Add(patient);
            await _db.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = patient.Id }, patient);
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var patients = await _db.Patients.AsNoTracking()
                .Where(p => p.DoctorId == DoctorId)
                .OrderByDescending(p => p.Id)
                .ToListAsync();

            return Ok(patients);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var doctorId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var patient = await _db.Patients
                .Where(p => p.Id == id && p.DoctorId == doctorId)
                .Select(p => new
                {
                    p.Id,
                    p.Name,
                    p.Age,
                    p.Address,
                    p.Complaint,
                    p.Diagnosis,
                    Prescriptions = p.Prescriptions
                        .OrderByDescending(r => r.CreatedAt)
                        .Select(r => new { r.Id, r.Medication, r.Dose, r.Notes, r.CreatedAt })
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (patient is null)
                return NotFound();

            return Ok(patient);
        }



        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, UpdatePatientRequest request)
        {
            var doctorId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var patient = await _db.Patients
                .FirstOrDefaultAsync(p => p.Id == id && p.DoctorId == doctorId);

            if (patient is null)
                return NotFound();

            if (string.IsNullOrWhiteSpace(request.Name))
                return BadRequest("Name required");

            patient.Name = request.Name.Trim();
            patient.Age = request.Age;
            patient.Address = request.Address;
            patient.Complaint = request.Complaint;
            patient.Diagnosis = request.Diagnosis;

            await _db.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var doctorId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var patient = await _db.Patients
                .FirstOrDefaultAsync(p => p.Id == id && p.DoctorId == doctorId);

            if (patient is null)
                return NotFound();

            _db.Patients.Remove(patient);
            await _db.SaveChangesAsync();
            return NoContent();
        }

    }
}

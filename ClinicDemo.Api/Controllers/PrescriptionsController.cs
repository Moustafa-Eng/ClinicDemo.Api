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
    [Route("api/prescriptions")]
    [Authorize]
    public class PrescriptionsController : ControllerBase
    {
        private readonly ClinicContext _db;

        public PrescriptionsController(ClinicContext db) => _db = db;

        private int DoctorId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreatePrescriptionRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Medication))
                return BadRequest(new { message = "Medication is required." });

            var ownsPatient = await _db.Patients.AsNoTracking()
                .AnyAsync(p => p.Id == request.PatientId && p.DoctorId == DoctorId);

            if (!ownsPatient)
                return NotFound(new { message = "Patient not found for this doctor." });

            var prescription = new Prescription
            {
                PatientId = request.PatientId,
                Medication = request.Medication.Trim(),
                Dose = request.Dose,
                Notes = request.Notes
            };

            _db.Prescriptions.Add(prescription);
            await _db.SaveChangesAsync();

            return CreatedAtAction(nameof(GetForPatient), new { patientId = request.PatientId }, prescription);
        }

        [HttpGet("patient/{patientId:int}")]
        public async Task<IActionResult> GetForPatient(int patientId)
        {
            var ownsPatient = await _db.Patients.AsNoTracking()
                .AnyAsync(p => p.Id == patientId && p.DoctorId == DoctorId);

            if (!ownsPatient)
                return NotFound(new { message = "Patient not found for this doctor." });

            var list = await _db.Prescriptions.AsNoTracking()
                .Where(x => x.PatientId == patientId)
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync();

            return Ok(list);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var doctorId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var rx = await _db.Prescriptions.AsNoTracking()
                .Where(p => p.Id == id && p.Patient.DoctorId == doctorId)
                .Select(p => new
                {
                    p.Id,
                    p.PatientId,
                    p.Medication,
                    p.Dose,
                    p.Notes,
                    p.CreatedAt
                })
                .FirstOrDefaultAsync();

            if (rx is null)
                return NotFound();

            return Ok(rx);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdatePrescriptionRequest request)
        {
            var doctorId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var rx = await _db.Prescriptions
                .FirstOrDefaultAsync(p => p.Id == id && p.Patient.DoctorId == doctorId);

            if (rx is null)
                return NotFound();

            if (string.IsNullOrWhiteSpace(request.Medication))
                return BadRequest(new { message = "Medication is required." });

            rx.Medication = request.Medication.Trim();
            rx.Dose = request.Dose;
            rx.Notes = request.Notes;

            await _db.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var doctorId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var rx = await _db.Prescriptions
                .FirstOrDefaultAsync(p => p.Id == id && p.Patient.DoctorId == doctorId);

            if (rx is null)
                return NotFound();

            _db.Prescriptions.Remove(rx);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        [HttpGet("{id:int}/print")]
        public async Task<IActionResult> Print(int id)
        {
            var doctorId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            var rx = await _db.Prescriptions
                .Where(p => p.Id == id && p.Patient.DoctorId == doctorId)
                .Select(p => new
                {
                    p.Id,
                    p.Medication,
                    p.Dose,
                    p.Notes,
                    p.CreatedAt,
                    PatientName = p.Patient.Name,
                    PatientAge = p.Patient.Age,
                    PatientAddress = p.Patient.Address,
                    Diagnosis = p.Patient.Diagnosis,
                    DoctorName = p.Patient.Doctor.FullName
                })
                .FirstOrDefaultAsync();

            if (rx is null)
                return NotFound();

            var age = rx.PatientAge.HasValue ? rx.PatientAge + " سنة" : "-";
            var date = rx.CreatedAt.ToString("yyyy-MM-dd");

            var html = $$"""
        <!DOCTYPE html>
        <html lang="ar" dir="rtl">
        <head>
            <meta charset="utf-8" />
            <title>روشتة {{rx.Id}}</title>
            <style>
                body { font-family: Tahoma, Arial, sans-serif; padding: 40px; color: #111; }
                h1 { font-size: 22px; margin: 0 0 4px; }
                .sub { color: #555; font-size: 13px; }
                hr { border: none; border-top: 2px solid #111; margin: 16px 0; }
                .row { margin: 6px 0; font-size: 15px; }
                .label { color: #666; display: inline-block; min-width: 90px; }
                .med { font-size: 20px; font-weight: bold; margin: 18px 0 6px; }
                .notes { margin-top: 18px; font-size: 15px; }
                .foot { margin-top: 48px; font-size: 13px; color: #555; }
            </style>
        </head>
        <body>
            <h1>{{rx.DoctorName}}</h1>
            <div class="sub">عيادة خاصة</div>
            <hr />
            <div class="row"><span class="label">المريض:</span> {{rx.PatientName}}</div>
            <div class="row"><span class="label">السن:</span> {{age}}</div>
            <div class="row"><span class="label">العنوان:</span> {{rx.PatientAddress ?? "-"}}</div>
            <div class="row"><span class="label">التشخيص:</span> {{rx.Diagnosis ?? "-"}}</div>
            <hr />
            <div class="med">Rx: {{rx.Medication}}</div>
            <div class="row"><span class="label">الجرعة:</span> {{rx.Dose ?? "-"}}</div>
            <div class="notes"><span class="label">ملاحظات:</span> {{rx.Notes ?? "-"}}</div>
            <div class="foot">تاريخ الروشتة: {{date}}</div>
        </body>
        </html>
        """;
            return Content(html, "text/html; charset=utf-8");
        }
    }
}

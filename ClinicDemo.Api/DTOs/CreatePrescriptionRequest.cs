namespace ClinicDemo.Api.DTOs
{
    public class CreatePrescriptionRequest
    {
        public int PatientId { get; set; }
        public string Medication { get; set; } = string.Empty;
        public string? Dose { get; set; }
        public string? Notes { get; set; }
    }
}

namespace ClinicDemo.Api.DTOs
{
    public class UpdatePrescriptionRequest
    {
        public string Medication { get; set; } = string.Empty;
        public string? Dose { get; set; }
        public string? Notes { get; set; }
    }
}

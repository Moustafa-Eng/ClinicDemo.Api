namespace ClinicDemo.Api.DTOs
{
    public class CreatePatientRequest
    {
        public string Name { get; set; } = string.Empty;
        public int? Age { get; set; }
        public string? Address { get; set; }
        public string? Complaint { get; set; }
        public string? Diagnosis { get; set; }
    }
}

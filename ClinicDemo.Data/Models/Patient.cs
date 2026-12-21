using System;
using System.Collections.Generic;

namespace ClinicDemo.Data.Models;

public partial class Patient
{
    public int Id { get; set; }

    public int DoctorId { get; set; }

    public string Name { get; set; } = null!;

    public int? Age { get; set; }

    public string? Address { get; set; }

    public string? Complaint { get; set; }

    public string? Diagnosis { get; set; }

    public virtual Doctor Doctor { get; set; } = null!;

    public virtual ICollection<Prescription> Prescriptions { get; set; } = new List<Prescription>();
}

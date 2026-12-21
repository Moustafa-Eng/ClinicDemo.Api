using System;
using System.Collections.Generic;

namespace ClinicDemo.Data.Models;

public partial class Prescription
{
    public int Id { get; set; }

    public int PatientId { get; set; }

    public string Medication { get; set; } = null!;

    public string? Dose { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Patient Patient { get; set; } = null!;
}

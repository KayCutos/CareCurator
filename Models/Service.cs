using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace CareCurator.Models;

/// <summary>Thông tin dịch vụ chăm sóc mà khách hàng có thể đặt lịch.</summary>
public partial class Service
{
    public long ServiceId { get; set; }

    public string ServiceName { get; set; } = null!;

    public string? Description { get; set; }

    public decimal Price { get; set; }

    public int DurationMinutes { get; set; }

    // Persisted image URL column
    [Column("image_url")]
    public string? ImageUrl { get; set; }

    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}

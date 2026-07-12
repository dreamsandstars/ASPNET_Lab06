using System;
using System.ComponentModel.DataAnnotations;

namespace SecureBookstore.Mvc.Models
{
    public class AuditLog
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Action { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string EntityName { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string EntityId { get; set; } = string.Empty;

        [Required]
        [StringLength(256)]
        public string UserName { get; set; } = string.Empty;

        [StringLength(45)]
        public string IpAddress { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Required]
        [StringLength(50)]
        public string Result { get; set; } = string.Empty; // Success, Failure, Warning

        [StringLength(500)]
        public string Note { get; set; } = string.Empty;
    }
}

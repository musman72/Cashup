using System.ComponentModel.DataAnnotations;

namespace Cashup.Models
{
    public class SystemRequest
    {
        [Key]
        public int Id { get; set; }

        public int UserId { get; set; }

        public decimal Amount { get; set; }

        public string RequestType { get; set; } // "Deposit" or "Loan"

        public string Status { get; set; } = "Pending"; // "Pending", "Approved", "Rejected"

        public DateTime RequestDate { get; set; } = DateTime.Now;

        public virtual User User { get; set; }
    }
}
using System.ComponentModel.DataAnnotations;

namespace Cashup.Models
{
    public class User
    {
        [Key]
        public int Id { get; set; }

        public string FullName { get; set; }
        public string PhoneNumber { get; set; }
        public string Email { get; set; }
        public string Password { get; set; }
        public string MPIN { get; set; } // Only Users need an MPIN
        public decimal Balance { get; set; } = 0.00m; // Only Users have money
        public bool IsCardActive { get; set; } = false;
        public bool IsBlocked { get; set; } = false;
    }
}
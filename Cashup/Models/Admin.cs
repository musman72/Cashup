using System.ComponentModel.DataAnnotations;

namespace Cashup.Models
{
    public class Admin
    {
        [Key]
        public int Id { get; set; }

        public string FullName { get; set; }
        public string PhoneNumber { get; set; } // Used for Login
        public string Email { get; set; }
        public string Password { get; set; }
    }
}
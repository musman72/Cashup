using System.ComponentModel.DataAnnotations;

namespace Cashup.Models
{
    public class Transaction
    {
        [Key]
        public int Id { get; set; }

        public int? SenderId { get; set; }   // Null if System sends money (like Loan Approval)
        public int? ReceiverId { get; set; } // Null if paying a Bill (money leaves system)

        public decimal Amount { get; set; }

        public DateTime Date { get; set; } = DateTime.Now;

        // "Transfer", "Gas Bill", "Electricity Bill", "Loan Credit", "Cash Deposit"
        public string TransactionType { get; set; }

        public string Description { get; set; } // e.g. "Paid Gas Bill Ref: 54321"

        public virtual User Sender { get; set; }
        public virtual User Receiver { get; set; }
    }
}
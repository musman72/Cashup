using Microsoft.AspNetCore.Mvc;
using Cashup.Data;
using Cashup.Models;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

namespace Cashup.Controllers
{
    // LOCK: Only people logged in with role "User" can enter
    [Authorize(Roles = "User")]
    public class UserController : Controller
    {
        private readonly CashupDbContext _context;

        public UserController(CashupDbContext context)
        {
            _context = context;
        }

        // 1. DASHBOARD
        public IActionResult Index()
        {
            // Get the current User's ID from the login session
            var userId = int.Parse(User.FindFirst("UserId").Value);

            // Fetch User details (Balance, Name)
            var user = _context.Users.FirstOrDefault(u => u.Id == userId);

            // Fetch Last 5 Transactions
            var transactions = _context.Transactions
                .Include(t => t.Sender)
                .Include(t => t.Receiver)
                .Where(t => t.SenderId == userId || t.ReceiverId == userId)
                .OrderByDescending(t => t.Date)
                .Take(5)
                .ToList();

            // Send both User and Transactions to the view using ViewBag (simplest way)
            ViewBag.User = user;
            ViewBag.Transactions = transactions;

            return View();
        }
        // 2. GET: Show Send Money Page
        [HttpGet]
        public IActionResult SendMoney()
        {
            return View();
        }

        // 3. POST: Process the Transfer
        [HttpPost]
        public IActionResult SendMoney(string receiverPhone, decimal amount, string mpin)
        {
            using (var transaction = _context.Database.BeginTransaction())
            {
                try
                {
                    // A. Get Sender (Current User)
                    var senderId = int.Parse(User.FindFirst("UserId").Value);
                    var sender = _context.Users.FirstOrDefault(u => u.Id == senderId);

                    // B. Validation Checks
                    if (sender.MPIN != mpin)
                    {
                        ViewBag.Error = "Incorrect MPIN!";
                        return View();
                    }
                    if (amount <= 0)
                    {
                        ViewBag.Error = "Amount must be greater than 0.";
                        return View();
                    }
                    if (sender.Balance < amount)
                    {
                        ViewBag.Error = "Insufficient Balance!";
                        return View();
                    }
                    if (sender.PhoneNumber == receiverPhone)
                    {
                        ViewBag.Error = "You cannot send money to yourself.";
                        return View();
                    }

                    // C. Find Receiver
                    var receiver = _context.Users.FirstOrDefault(u => u.PhoneNumber == receiverPhone);
                    if (receiver == null)
                    {
                        ViewBag.Error = "Receiver mobile number not found.";
                        return View();
                    }

                    // D. EXECUTE TRANSFER
                    sender.Balance -= amount; // Deduct from sender
                    receiver.Balance += amount; // Add to receiver

                    // E. Create Transaction Record
                    var txn = new Transaction
                    {
                        SenderId = sender.Id,
                        ReceiverId = receiver.Id,
                        Amount = amount,
                        Date = DateTime.Now,
                        TransactionType = "Transfer",
                        Description = $"Sent to {receiver.FullName}"
                    };

                    _context.Transactions.Add(txn);
                    _context.SaveChanges();

                    // Commit the transaction (save permanently)
                    transaction.Commit();

                    return RedirectToAction("TransactionReceipt", new { id = txn.Id });
                }
                catch (Exception ex)
                {
                    transaction.Rollback(); // Undo everything if something crashes
                    ViewBag.Error = "An error occurred. Transaction cancelled.";
                    return View();
                }
            }
        }

        // 4. GET: Show Receipt
        public IActionResult TransactionReceipt(int id)
        {
            var txn = _context.Transactions
                .Include(t => t.Sender)
                .Include(t => t.Receiver)
                .FirstOrDefault(t => t.Id == id);

            return View(txn);
        }
        // 5. GET: Select Bill Type
        public IActionResult PayBills()
        {
            return View();
        }

        // 6. GET: Enter Bill Details
        public IActionResult PayBillForm(string type)
        {
            ViewBag.Type = type; // e.g. "Electricity", "Gas"
            return View();
        }

        // 7. POST: Process the Payment
        [HttpPost]
        public IActionResult ProcessBill(string type, string consumerNumber, decimal amount, string mpin)
        {
            using (var transaction = _context.Database.BeginTransaction())
            {
                try
                {
                    var userId = int.Parse(User.FindFirst("UserId").Value);
                    var user = _context.Users.FirstOrDefault(u => u.Id == userId);

                    // Validation
                    if (user.MPIN != mpin)
                    {
                        ViewBag.Error = "Incorrect MPIN!";
                        ViewBag.Type = type;
                        return View("PayBillForm");
                    }
                    if (user.Balance < amount)
                    {
                        ViewBag.Error = "Insufficient Balance!";
                        ViewBag.Type = type;
                        return View("PayBillForm");
                    }

                    // A. Deduct Money
                    user.Balance -= amount;

                    // B. Create Transaction (ReceiverId is NULL for bills)
                    var txn = new Transaction
                    {
                        SenderId = user.Id,
                        ReceiverId = null, // Money leaves the system
                        Amount = amount,
                        Date = DateTime.Now,
                        TransactionType = $"{type} Bill", // e.g., "Electricity Bill"
                        Description = $"Ref: {consumerNumber}"
                    };

                    _context.Transactions.Add(txn);
                    _context.SaveChanges();
                    transaction.Commit();

                    return RedirectToAction("BillReceipt", new { id = txn.Id });
                }
                catch
                {
                    transaction.Rollback();
                    ViewBag.Error = "Payment Failed. Try again.";
                    ViewBag.Type = type;
                    return View("PayBillForm");
                }
            }
        }

        // 8. GET: Show Bill Receipt
        public IActionResult BillReceipt(int id)
        {
            var txn = _context.Transactions.FirstOrDefault(t => t.Id == id);
            return View(txn);
        }
        // 9. GET: Add Cash Page
        public IActionResult AddCash()
        {
            return View();
        }

        // 10. POST: Submit Cash Request
        [HttpPost]
        public IActionResult AddCash(decimal amount)
        {
            if (amount <= 0)
            {
                ViewBag.Error = "Amount must be positive.";
                return View();
            }

            var userId = int.Parse(User.FindFirst("UserId").Value);

            var request = new SystemRequest
            {
                UserId = userId,
                Amount = amount,
                RequestType = "Deposit", // <--- Important tag
                Status = "Pending",
                RequestDate = DateTime.Now
            };

            _context.SystemRequests.Add(request);
            _context.SaveChanges();

            return RedirectToAction("RequestSuccess");
        }

        // 11. GET: Request Loan Page
        public IActionResult RequestLoan()
        {
            return View();
        }

        // 12. POST: Submit Loan Request
        [HttpPost]
        public IActionResult RequestLoan(decimal amount)
        {
            if (amount <= 0)
            {
                ViewBag.Error = "Amount must be positive.";
                return View();
            }

            var userId = int.Parse(User.FindFirst("UserId").Value);

            // Check if user already has a pending loan? (Optional, skipping for simplicity)

            var request = new SystemRequest
            {
                UserId = userId,
                Amount = amount,
                RequestType = "Loan", // <--- Different tag
                Status = "Pending",
                RequestDate = DateTime.Now
            };

            _context.SystemRequests.Add(request);
            _context.SaveChanges();

            return RedirectToAction("RequestSuccess");
        }

        // 13. GET: Shared Success Page
        public IActionResult RequestSuccess()
        {
            return View();
        }
        // 14. GET: Change Password Page
        public IActionResult ChangePassword()
        {
            return View();
        }

        // 15. POST: Update Password
        [HttpPost]
        public IActionResult ChangePassword(string currentPassword, string newPassword, string confirmPassword)
        {
            var userId = int.Parse(User.FindFirst("UserId").Value);
            var user = _context.Users.FirstOrDefault(u => u.Id == userId);

            // 1. Check if Old Password is correct
            if (user.Password != currentPassword)
            {
                ViewBag.Error = "Incorrect current password!";
                return View();
            }

            // 2. Check if New Passwords match
            if (newPassword != confirmPassword)
            {
                ViewBag.Error = "New password and Confirm password do not match!";
                return View();
            }

            // 3. Update and Save
            user.Password = newPassword;
            _context.SaveChanges();

            ViewBag.Success = "Password changed successfully!";
            return View();
        }
    }
}
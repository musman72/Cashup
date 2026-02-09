using Microsoft.AspNetCore.Mvc;
using Cashup.Data;
using Cashup.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace Cashup.Controllers
{
    // LOCK: Only "Admin" role can enter here
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly CashupDbContext _context;

        public AdminController(CashupDbContext context)
        {
            _context = context;
        }

        // 1. DASHBOARD
        public IActionResult Index()
        {
            // Get stats for the dashboard cards
            ViewBag.PendingRequests = _context.SystemRequests.Count(r => r.Status == "Pending");
            ViewBag.TotalUsers = _context.Users.Count();
            ViewBag.TotalTransactions = _context.Transactions.Count();
            return View();
        }

        // 2. MANAGE REQUESTS (Loan & Cash)
        public IActionResult Requests()
        {
            var requests = _context.SystemRequests
                .Include(r => r.User)
                .Where(r => r.Status == "Pending")
                .OrderByDescending(r => r.RequestDate)
                .ToList();
            return View(requests);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ApproveRequest(int id)
        {
            using (var transaction = _context.Database.BeginTransaction())
            {
                try
                {
                    var req = _context.SystemRequests.Include(r => r.User).FirstOrDefault(r => r.Id == id);

                    if (req == null)
                    {
                        TempData["ErrorMessage"] = "Request not found.";
                        return RedirectToAction("Requests");
                    }

                    if (req.Status != "Pending")
                    {
                        TempData["ErrorMessage"] = "Request has already been processed.";
                        return RedirectToAction("Requests");
                    }

                    // 1. Update Request Status
                    req.Status = "Approved";

                    // 2. Add Money to User Wallet
                    req.User.Balance += req.Amount;

                    // 3. Create Transaction Record
                    var txn = new Transaction
                    {
                        SenderId = null, // System is sending
                        ReceiverId = req.UserId,
                        Amount = req.Amount,
                        Date = DateTime.Now,
                        TransactionType = req.RequestType, // "Loan" or "Deposit"
                        Description = "Approved by Admin"
                    };
                    _context.Transactions.Add(txn);

                    _context.SaveChanges();
                    transaction.Commit();

                    TempData["SuccessMessage"] = $"{req.RequestType} request of Rs. {req.Amount:N0} for {req.User.FullName} has been approved successfully!";
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    TempData["ErrorMessage"] = $"Failed to approve request: {ex.Message}";
                }
            }

            return RedirectToAction("Requests");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RejectRequest(int id)
        {
            try
            {
                var req = _context.SystemRequests.Include(r => r.User).FirstOrDefault(r => r.Id == id);

                if (req == null)
                {
                    TempData["ErrorMessage"] = "Request not found.";
                    return RedirectToAction("Requests");
                }

                if (req.Status != "Pending")
                {
                    TempData["ErrorMessage"] = "Request has already been processed.";
                    return RedirectToAction("Requests");
                }

                req.Status = "Rejected";
                _context.SaveChanges();

                TempData["SuccessMessage"] = $"{req.RequestType} request of Rs. {req.Amount:N0} for {req.User.FullName} has been rejected.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Failed to reject request: {ex.Message}";
            }

            return RedirectToAction("Requests");
        }

        // 3. MANAGE USERS (Block/Unblock)
        public IActionResult Users()
        {
            var users = _context.Users.OrderBy(u => u.FullName).ToList();
            return View(users);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ToggleBlock(int id)
        {
            try
            {
                var user = _context.Users.FirstOrDefault(u => u.Id == id);

                if (user == null)
                {
                    TempData["ErrorMessage"] = "User not found.";
                    return RedirectToAction("Users");
                }

                user.IsBlocked = !user.IsBlocked; // Flip the status (True->False or False->True)
                _context.SaveChanges();

                string status = user.IsBlocked ? "blocked" : "unblocked";
                TempData["SuccessMessage"] = $"User {user.FullName} has been {status} successfully.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Failed to update user status: {ex.Message}";
            }

            return RedirectToAction("Users");
        }

        // 4. GLOBAL TRANSACTIONS
        public IActionResult Transactions()
        {
            var txns = _context.Transactions
                .Include(t => t.Sender)
                .Include(t => t.Receiver)
                .OrderByDescending(t => t.Date)
                .ToList();
            return View(txns);
        }
    }
}
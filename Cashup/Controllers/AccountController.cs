using Microsoft.AspNetCore.Mvc;
using Cashup.Data;
using Cashup.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;
using System.Text.Json;

namespace Cashup.Controllers
{
    public class AccountController : Controller
    {
        private readonly CashupDbContext _context;
        private readonly IHttpClientFactory _httpClientFactory;

        public AccountController(CashupDbContext context, IHttpClientFactory httpClientFactory)
        {
            _context = context;
            _httpClientFactory = httpClientFactory;
        }

        // 1. GET: Login
        public IActionResult Login()
        {
            return View();
        }

        // 2. POST: Login
        [HttpPost]
        public async Task<IActionResult> Login(string phone, string password)
        {
            // 1. CHECK ADMIN TABLE FIRST
            var admin = _context.Admins.FirstOrDefault(a => a.PhoneNumber == phone && a.Password == password);
            if (admin != null)
            {
                // Found in Admin Table -> Log in as Admin
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, admin.FullName),
                    new Claim(ClaimTypes.MobilePhone, admin.PhoneNumber),
                    new Claim("UserId", admin.Id.ToString()),
                    new Claim(ClaimTypes.Role, "Admin")
                };
                var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
                return RedirectToAction("Index", "Admin");
            }

            // 2. CHECK USER TABLE SECOND
            var user = _context.Users.FirstOrDefault(u => u.PhoneNumber == phone && u.Password == password);
            if (user != null)
            {
                // Check if Blocked
                if (user.IsBlocked)
                {
                    ViewBag.Error = "Your account has been blocked by Admin.";
                    return View();
                }

                // Found in User Table -> Log in as User
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, user.FullName),
                    new Claim(ClaimTypes.MobilePhone, user.PhoneNumber),
                    new Claim("UserId", user.Id.ToString()),
                    new Claim(ClaimTypes.Role, "User")
                };
                var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
                return RedirectToAction("Index", "User");
            }

            // 3. IF FOUND NOWHERE
            ViewBag.Error = "Invalid Phone Number or Password";
            return View();
        }

        // 3. GET: Register
        public IActionResult Register()
        {
            return View();
        }

        // 4. API: Send OTP
        [HttpPost]
        public async Task<IActionResult> SendOTP([FromBody] OTPRequest request)
        {
            try
            {
                // Validate phone number
                if (string.IsNullOrEmpty(request.PhoneNumber))
                {
                    return BadRequest("Phone number is required");
                }

                // Check if phone already exists
                if (_context.Users.Any(u => u.PhoneNumber == request.PhoneNumber))
                {
                    return BadRequest("Phone number already registered");
                }

                // Check if email already exists
                if (_context.Users.Any(u => u.Email == request.Email))
                {
                    return BadRequest("Email already registered");
                }

                // Generate 6-digit OTP
                var otp = GenerateOTP();

                // Store OTP in session with expiration (5 minutes)
                HttpContext.Session.SetString($"OTP_{request.PhoneNumber}", otp);
                HttpContext.Session.SetString($"OTP_Expiry_{request.PhoneNumber}",
                    DateTime.Now.AddMinutes(5).ToString());

                // Store registration data temporarily
                HttpContext.Session.SetString($"RegData_{request.PhoneNumber}",
                    JsonSerializer.Serialize(request));

                // Send OTP via WhatsApp or SMS
                bool otpSent = await SendOTPToPhone(request.PhoneNumber, otp);

                if (otpSent)
                {
                    return Ok(new { success = true, message = "OTP sent successfully" });
                }
                else
                {
                    return StatusCode(500, "Failed to send OTP");
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }

        // 5. API: Verify OTP
        [HttpPost]
        public IActionResult VerifyOTP([FromBody] VerifyOTPRequest request)
        {
            try
            {
                // Get stored OTP
                var storedOTP = HttpContext.Session.GetString($"OTP_{request.PhoneNumber}");
                var expiryString = HttpContext.Session.GetString($"OTP_Expiry_{request.PhoneNumber}");

                if (string.IsNullOrEmpty(storedOTP) || string.IsNullOrEmpty(expiryString))
                {
                    return BadRequest("OTP not found or expired");
                }

                // Check if OTP expired
                if (DateTime.Parse(expiryString) < DateTime.Now)
                {
                    HttpContext.Session.Remove($"OTP_{request.PhoneNumber}");
                    HttpContext.Session.Remove($"OTP_Expiry_{request.PhoneNumber}");
                    return BadRequest("OTP has expired");
                }

                // Verify OTP
                if (storedOTP != request.OTP)
                {
                    return BadRequest("Invalid OTP");
                }

                // OTP is valid - clear it
                HttpContext.Session.Remove($"OTP_{request.PhoneNumber}");
                HttpContext.Session.Remove($"OTP_Expiry_{request.PhoneNumber}");

                return Ok(new { success = true, message = "OTP verified successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }

        // 6. API: Complete Registration (after OTP verification)
        [HttpPost]
        public IActionResult Register([FromBody] RegisterRequest request)
        {
            try
            {
                // Check if phone already exists
                if (_context.Users.Any(u => u.PhoneNumber == request.PhoneNumber))
                {
                    return BadRequest("Phone number already registered");
                }

                // Check if email already exists
                if (_context.Users.Any(u => u.Email == request.Email))
                {
                    return BadRequest("Email already registered");
                }

                // Create new user
                var user = new User
                {
                    FullName = request.FullName,
                    PhoneNumber = request.PhoneNumber,
                    Email = request.Email,
                    Password = request.Password,
                    MPIN = request.MPIN,
                    Balance = 0,
                    IsBlocked = false
                };

                _context.Users.Add(user);
                _context.SaveChanges();

                // Clear session data
                HttpContext.Session.Remove($"RegData_{request.PhoneNumber}");

                return Ok(new { success = true, message = "Registration completed successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }

        // 7. Logout
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        // Helper Methods
        private string GenerateOTP()
        {
            var random = new Random();
            return random.Next(100000, 999999).ToString();
        }

        private async Task<bool> SendOTPToPhone(string phoneNumber, string otp)
        {
            try
            {
                var client = _httpClientFactory.CreateClient();

                // Your Ultramsg credentials
                var instanceId = "instance157281";
                var token = "7d2dbjldcct4hoql";

                // Format phone number: 03071597714 → +923071597714
                var formattedPhone = $"+92{phoneNumber.Substring(1)}";

                // OTP message
                var message = $"🔐 *CashUp OTP Verification*\n\n" +
                             $"Your verification code is: *{otp}*\n\n" +
                             $"Valid for 5 minutes.\n\n" +
                             $"⚠️ Do not share this code with anyone!";

                // API endpoint
                var apiUrl = $"https://api.ultramsg.com/{instanceId}/messages/chat";

                // Prepare form data exactly as jQuery format
                var formData = new Dictionary<string, string>
                {
                    { "token", token },
                    { "to", formattedPhone },
                    { "body", message }
                };

                var content = new FormUrlEncodedContent(formData);

                // Send POST request
                var response = await client.PostAsync(apiUrl, content);
                var responseBody = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"=================================");
                    Console.WriteLine($"✅ WhatsApp OTP Sent Successfully!");
                    Console.WriteLine($"To: {phoneNumber} ({formattedPhone})");
                    Console.WriteLine($"OTP: {otp}");
                    Console.WriteLine($"Response: {responseBody}");
                    Console.WriteLine($"=================================");

                    return true;
                }
                else
                {
                    Console.WriteLine($"=================================");
                    Console.WriteLine($"❌ Failed to send WhatsApp OTP");
                    Console.WriteLine($"Status: {response.StatusCode}");
                    Console.WriteLine($"Error: {responseBody}");
                    Console.WriteLine($"Fallback - OTP for {phoneNumber}: {otp}");
                    Console.WriteLine($"=================================");

                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"=================================");
                Console.WriteLine($"❌ Exception occurred: {ex.Message}");
                Console.WriteLine($"Stack Trace: {ex.StackTrace}");
                Console.WriteLine($"Fallback - OTP for {phoneNumber}: {otp}");
                Console.WriteLine($"=================================");

                return false;
            }
        }
    }

    // Request Models
    public class OTPRequest
    {
        public string FullName { get; set; }
        public string PhoneNumber { get; set; }
        public string Email { get; set; }
        public string Password { get; set; }
        public string MPIN { get; set; }
    }

    public class VerifyOTPRequest
    {
        public string PhoneNumber { get; set; }
        public string OTP { get; set; }
    }

    public class RegisterRequest
    {
        public string FullName { get; set; }
        public string PhoneNumber { get; set; }
        public string Email { get; set; }
        public string Password { get; set; }
        public string MPIN { get; set; }
    }
}
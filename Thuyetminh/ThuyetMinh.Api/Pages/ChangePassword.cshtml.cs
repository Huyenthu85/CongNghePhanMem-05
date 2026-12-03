using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using ThuyetMinh.Data;
using ThuyetMinh.Data.Models;

namespace ThuyetMinh.Api.Pages;

[Authorize(Roles = "Owner,Admin")]
public class ChangePasswordModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher<User> _hasher;

    public ChangePasswordModel(
        AppDbContext db,
        IPasswordHasher<User> hasher)
    {
        _db = db;
        _hasher = hasher;
    }

    [BindProperty]
    public string CurrentPassword { get; set; } = "";

    [BindProperty]
    public string NewPassword { get; set; } = "";

    [BindProperty]
    public string ConfirmPassword { get; set; } = "";

    public string? Error { get; set; }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!long.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            out var id))
            return RedirectToPage("/Login");

        var account = await _db.Users.AsNoTracking()
            .SingleOrDefaultAsync(u => u.Id == id && u.Active);

        if (account == null)
            return Forbid();

        if (_hasher.VerifyHashedPassword(
            account, account.PasswordHash, CurrentPassword)
            == PasswordVerificationResult.Failed)
        {
            Error = "Mật khẩu hiện tại không chính xác.";
            return Page();
        }

        if (NewPassword.Length < 6 || NewPassword.Length > 128)
        {
            Error = "Mật khẩu mới phải có từ 6 đến 128 ký tự.";
            return Page();
        }

        if (NewPassword != ConfirmPassword)
        {
            Error = "Mật khẩu xác nhận không khớp.";
            return Page();
        }

        if (CurrentPassword == NewPassword)
        {
            Error = "Mật khẩu mới phải khác mật khẩu hiện tại.";
            return Page();
        }

        var newHash = _hasher.HashPassword(account, NewPassword);
        var now = DateTime.UtcNow;

        var changed = await _db.Users
            .Where(u => u.Id == id && u.Active &&
                u.SessionVersion == account.SessionVersion &&
                u.PasswordHash == account.PasswordHash)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(u => u.PasswordHash, newHash)
                .SetProperty(u => u.PasswordChangedAt, (DateTime?)now)
                .SetProperty(u => u.SessionVersion, u => u.SessionVersion + 1));

        if (changed != 1)
        {
            Error = "Tài khoản đã thay đổi. Vui lòng thử lại.";
            return Page();
        }

        await HttpContext.SignOutAsync("Cookies");
        return RedirectToPage("/Login");
    }
}

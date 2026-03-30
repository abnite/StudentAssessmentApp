using System.Net.Mail;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using StudentAssessmentApp.Data;
using StudentAssessmentApp.Interfaces;
using StudentAssessmentApp.Models;

namespace StudentAssessmentApp.Services;

public class InvitationService : IInvitationService
{
    private readonly StudentAssesmentDbContext _db;
    private readonly IEmailService _email;
    private readonly LinkGenerator _links;
    private readonly IHttpContextAccessor _http;
    private readonly ILogger<InvitationService> _logger;

    public InvitationService(StudentAssesmentDbContext db, IEmailService email, LinkGenerator links,
        IHttpContextAccessor http, ILogger<InvitationService> logger)
    {
        _db = db;
        _email = email;
        _links = links;
        _http = http;
        _logger = logger;
    }

    public async Task<int> ImportCsvAsync(string groupId, Stream csvStream, string? defaultMessage)
    {
        if (!await GroupExists(groupId)) throw new KeyNotFoundException("Group not found.");

        int added = 0;
        using (var reader = new StreamReader(csvStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true,
                   bufferSize: 1024, leaveOpen: true))
        {
            string? line;
            while ((line = await reader.ReadLineAsync()) != null)
            {
                // Very tolerant parsing: look for an email anywhere in the line
                var email = ExtractEmail(line);
                if (email == null) continue;

                var existed = await UpsertInvitationAsync(groupId, email);
                if (!existed) added++;
            }
        }

        return added;
    }

    public async Task AddRecipientAsync(string groupId, string email)
    {
        if (!await GroupExists(groupId)) throw new KeyNotFoundException("Group not found.");
        ValidateEmail(email);

        await UpsertInvitationAsync(groupId, email);
    }

    public async Task<IReadOnlyList<Invitation>> ListAsync(string groupId, InvitationStatus? status = null)
    {
        if (!await GroupExists(groupId)) throw new KeyNotFoundException("Group not found.");

        var q = _db.Invitations.AsNoTracking()
            .Where(i => i.AssessmentGroupId == groupId && (i.IsDeleted != true));

        if (status.HasValue) q = q.Where(i => i.Status == status.Value);

        return await q.OrderByDescending(i => i.DateAdded).ToListAsync();
    }

    public async Task<int> SendAsync(string groupId, string advisorName, string advisorEmail, string message)
    {
        if (!await GroupExists(groupId)) throw new KeyNotFoundException("Group not found.");

        var now = DateTime.UtcNow;
        /*var pending = await _db.Invitations
            .Where(i => i.AssessmentGroupId == groupId && (i.IsDeleted != true) && i.Status == InvitationStatus.Pending && i.ExpiresAtUtc > now && i.EmailSent == false)
            .ToListAsync();*/
        
        var pending = await _db.Invitations
            .Where(i => i.AssessmentGroupId == groupId && (i.IsDeleted != true) && 
                        i.Status == InvitationStatus.Pending && (i.EmailSent == false || (i.EmailSent == true && i.ExpiresAtUtc < now))).ToListAsync();

        var http = _http.HttpContext;
        var scheme = http?.Request.Scheme ?? "https";
        var host = http?.Request.Host.Value ?? "yourdomain.com"; // fallback if background job
        int sent = 0;

        // Ensure all tokens are set before sending (single DB round-trip)
        bool tokensUpdated = false;
        foreach (var inv in pending)
        {
            if (string.IsNullOrWhiteSpace(inv.Token))
            {
                inv.Token = Guid.NewGuid().ToString("N");
                tokensUpdated = true;
            }
        }
        if (tokensUpdated)
            await _db.SaveChangesAsync();

        foreach (var inv in pending)
        {
            bool isExpired = inv.ExpiresAtUtc < now;

            // If invitation has expired, reset to 14 days from now
            if (isExpired)
                inv.ExpiresAtUtc = now.AddDays(14);

            var link = _links.GetUriByAction(
                http,
                action: "Accept",
                controller: "Invitations",
                values: new { token = inv.Token },
                scheme: scheme
            );

            var subject = isExpired
                ? "Reminder: Your Assessment Invitation Has Been Renewed"
                : "Invitation: Student Skills Assessment";

            var safeMsg = System.Net.WebUtility.HtmlEncode(message ??
                "You’ve been invited to complete a skills assessment. (you’ll be asked to sign in)");

            var body = $@"
            <p>Hello,</p>
            <p>{safeMsg}</p>
            <p><strong>Advisor:</strong> {System.Net.WebUtility.HtmlEncode(advisorName)} ({System.Net.WebUtility.HtmlEncode(advisorEmail)})</p>
            <p>This invitation expires on <strong>{inv.ExpiresAtUtc:u}</strong>.</p>
            <p><a href=""{link}""
                  style=""display:inline-block;padding:12px 18px;background:#2563eb;color:#fff;text-decoration:none;border-radius:6px;"">
                Start Your Assessment
            </a></p>
            <p>Or copy and paste this URL into your browser:<br/>
               <a href=""{link}"">{link}</a></p>";

            try
            {
                await _email.SendAsync(inv.Email, subject, body);

                if (!inv.EmailSent)
                {
                    inv.EmailSent = true;
                    inv.DateEmailSentAtUtc = now;
                }
                inv.LastResentEmailSentAtUtc = DateTime.UtcNow;

                sent++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send invitation email to {Email}", inv.Email);
            }
        }

        // Single SaveChangesAsync for all updates after the loop
        if (sent > 0)
            await _db.SaveChangesAsync();


        return sent;
    }

    // ------- helpers -------
    private static string? ExtractEmail(string input)
    {
        // Simple RFC5322-ish email pattern for import
        var m = Regex.Match(input ?? "", @"[A-Z0-9._%+\-]+@[A-Z0-9.\-]+\.[A-Z]{2,}", RegexOptions.IgnoreCase);
        return m.Success ? m.Value.Trim() : null;
    }

    private static void ValidateEmail(string email)
    {
        try
        {
            _ = new MailAddress(email);
        }
        catch
        {
            throw new ArgumentException("Invalid email format.", nameof(email));
        }
    }

    private async Task<bool> GroupExists(string groupId)
        => await _db.AssessmentGroups.AnyAsync(g => g.Id == groupId && (g.IsDeleted != true));

    // Upsert semantics per (groupId, email). Returns true if already existed.
    private async Task<bool> UpsertInvitationAsync(string groupId, string email)
    {
        ValidateEmail(email);

        var inv = await _db.Invitations
            .FirstOrDefaultAsync(i => i.AssessmentGroupId == groupId
                                      && i.Email == email);

        if (inv == null)
        {
            _db.Invitations.Add(new Invitation
            {
                AssessmentGroupId = groupId,
                Email = email.Trim(),
                ExpiresAtUtc = DateTime.UtcNow.AddDays(14),
                Status = InvitationStatus.Pending,
                Token = Guid.NewGuid().ToString("N")
            });
            await _db.SaveChangesAsync();
            return false;
        }

        // Revived invitations (e.g., previously expired/revoked/deleted)
        if (inv.IsDeleted == true || inv.Status == InvitationStatus.Expired || inv.Status == InvitationStatus.Revoked)
        {
            inv.IsDeleted = false;
            inv.DateDeleted = null;
            inv.Status = InvitationStatus.Pending;
            inv.ExpiresAtUtc = DateTime.UtcNow.AddDays(14);
            inv.Token ??= Guid.NewGuid().ToString("N");
            await _db.SaveChangesAsync();
            return false;
        }

        // Still pending/accepted – ensure token exists
        if (string.IsNullOrWhiteSpace(inv.Token))
        {
            inv.Token = Guid.NewGuid().ToString("N");
            await _db.SaveChangesAsync();
        }

        return true; // already pending/accepted
    }
}

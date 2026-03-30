using StudentAssessmentApp.Models;

namespace StudentAssessmentApp.Interfaces;

public interface IInvitationService
{
    Task<int> ImportCsvAsync(string groupId, Stream csvStream, string? defaultMessage);
    Task AddRecipientAsync(string groupId, string email);
    Task<IReadOnlyList<Invitation>> ListAsync(string groupId, InvitationStatus? status=null);
    Task<int> SendAsync(string groupId, string advisorName, string advisorEmail, string message);

}
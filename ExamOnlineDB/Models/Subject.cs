using ExamOnlineDB.Models;
namespace ExamOnlineDB.Models;

public class Subject
{
    public int SubjectId { get; set; }
    public string SubjectCode { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    // Dùng TeacherId (INT) thay vì UserCode
    public int? TeacherId { get; set; }
    public User? Teacher { get; set; }

    public ICollection<Topic> Topics { get; set; } = new List<Topic>();
}
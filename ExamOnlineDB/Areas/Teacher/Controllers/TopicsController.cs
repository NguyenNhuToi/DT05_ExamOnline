using ExamOnlineDB.Data;
using ExamOnlineDB.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ExamOnlineDB.Areas.Teacher.Controllers;

[Area("Teacher")]
public class TopicsController : Controller
{
    private readonly ExamOnlineDBContext _db;
    public TopicsController(ExamOnlineDBContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var teacherId = HttpContext.Session.GetInt32("UserId");

        if (teacherId == null || HttpContext.Session.GetString("RoleName") != "Teacher")
            return RedirectToAction("Login", "Account", new { area = "" });

        var mySubjects = await _db.Subjects
            .Where(s => s.TeacherId == teacherId && s.IsActive)
            .Include(s => s.Topics)
            .ToListAsync();

        return View(mySubjects);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateTopic(int subjectId, string topicName)
    {
        var teacherId = HttpContext.Session.GetInt32("UserId");
        if (teacherId == null) return RedirectToAction("Login", "Account", new { area = "" });

        
        var subject = await _db.Subjects.FirstOrDefaultAsync(s => s.SubjectId == subjectId && s.TeacherId == teacherId);

        if (subject != null && !string.IsNullOrWhiteSpace(topicName))
        {
            _db.Topics.Add(new Topic
            {
                SubjectId = subjectId,
                TopicName = topicName,
                OrderIndex = 1,
                IsActive = true
            });
            await _db.SaveChangesAsync();
            TempData["Success"] = "Thêm chủ đề thành công!";
        }
        return RedirectToAction(nameof(Index));
    }
}
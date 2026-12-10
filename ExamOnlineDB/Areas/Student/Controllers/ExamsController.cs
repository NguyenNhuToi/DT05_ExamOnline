using ExamOnlineDB.Data;
using ExamOnlineDB.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ExamOnlineDB.Areas.Student.Controllers;

[Area("Student")]
public class ExamsController : Controller
{
    private readonly ExamOnlineDBContext _db;
    public ExamsController(ExamOnlineDBContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var studentId = HttpContext.Session.GetInt32("UserId");
        if (studentId is null)
            return RedirectToAction("Login", "Account", new { area = "" });

        // Lấy thời gian hiện tại của hệ thống
        var now = DateTime.Now;

        var vm = new StudentExamListViewModel
        {
            // Lấy danh sách kỳ thi được phân công
            Exams = await _db.Exams
                .Where(e => e.Participants.Any(p => p.StudentId == studentId.Value && p.IsEligible))
                .Include(e => e.Subject)
                .ToListAsync(),

            // Lấy danh sách các kỳ thi đã nộp bài
            CompletedExamIds = await _db.UserExams
                .Where(u => u.StudentId == studentId.Value && u.Status == 2)
                .Select(u => u.ExamId).ToListAsync()
        };

        // Truyền dữ liệu ra View
        ViewBag.StudentId = studentId;
        ViewBag.CurrentTime = now;

        return View(vm);
    }
}
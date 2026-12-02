using ExamOnlineDB.Data;
using ExamOnlineDB.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ExamOnlineDB.Areas.Teacher.Controllers;

[Area("Teacher")]
public class PreviewController : Controller
{
    private readonly ExamOnlineDBContext _db;
    public PreviewController(ExamOnlineDBContext db) => _db = db;

    // Thay đổi: Dùng int? (có thể null) thay vì int
    public async Task<IActionResult> Index(int? examId)
    {
        // Nếu không truyền examId, tự động lấy kỳ thi mới nhất
        var exam = examId.HasValue
            ? await _db.Exams.FindAsync(examId.Value)
            : await _db.Exams.OrderByDescending(e => e.CreatedAt).FirstOrDefaultAsync();

        if (exam == null)
            return Content("Chưa có kỳ thi nào trong hệ thống để xem trước. Vui lòng tạo kỳ thi trước.");

        var questions = await _db.Questions.Include(q => q.Options)
                                           .Where(q => q.IsActive)
                                           .Take(5).ToListAsync();
        var vm = new ExamPreviewViewModel
        {
            ExamTitle = exam.ExamTitle,
            DurationMinutes = exam.DurationMinutes,
            Questions = questions
        };
        return View(vm);
    }
}
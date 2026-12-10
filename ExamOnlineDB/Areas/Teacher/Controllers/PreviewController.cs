using ExamOnlineDB.Data;
using ExamOnlineDB.Models; // Cần thêm using này để dùng ExamMatrixDetail
using ExamOnlineDB.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ExamOnlineDB.Areas.Teacher.Controllers;

[Area("Teacher")]
public class PreviewController : Controller
{
    private readonly ExamOnlineDBContext _db;
    public PreviewController(ExamOnlineDBContext db) => _db = db;

    public async Task<IActionResult> Index(int? examId)
    {
        // 1. Lấy kỳ thi (nếu không truyền ID thì lấy kỳ thi mới nhất)
        var exam = examId.HasValue
            ? await _db.Exams.Include(e => e.Matrix).ThenInclude(m => m!.Details).FirstOrDefaultAsync(e => e.ExamId == examId.Value)
            : await _db.Exams.Include(e => e.Matrix).ThenInclude(m => m!.Details).OrderByDescending(e => e.CreatedAt).FirstOrDefaultAsync();

        if (exam == null)
            return Content("Chưa có kỳ thi nào trong hệ thống để xem trước. Vui lòng tạo kỳ thi trước.");

        // 2. Lấy câu hỏi dựa trên Ma trận của kỳ thi
        var questions = new List<Question>();

        if (exam.Matrix != null && exam.Matrix.Details.Any())
        {
            var usedIds = new HashSet<int>();
            var random = new Random();

            foreach (var detail in exam.Matrix.Details)
            {
                // Lấy câu hỏi theo đúng Chủ đề, Mức độ và số lượng yêu cầu trong Ma trận
                var qs = await _db.Questions
                    .Include(q => q.Options)
                    .Where(q => q.TopicId == detail.TopicId
                             && q.DifficultyLevel == detail.DifficultyLevel
                             && q.IsActive
                             && !usedIds.Contains(q.QuestionId))
                    .Take(detail.QuestionCount)
                    .ToListAsync();

                // Nếu kỳ thi bật xáo trộn câu hỏi
                if (exam.ShuffleQuestions)
                {
                    qs = qs.OrderBy(x => random.Next()).ToList();
                }

                foreach (var q in qs)
                {
                    usedIds.Add(q.QuestionId);
                    questions.Add(q);
                }
            }
        }

        // 3. Trả về View
        var vm = new ExamPreviewViewModel
        {
            ExamTitle = exam.ExamTitle,
            DurationMinutes = exam.DurationMinutes,
            Questions = questions
        };
        return View(vm);
    }
}
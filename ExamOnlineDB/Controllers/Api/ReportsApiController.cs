using ExamOnlineDB.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ExamOnlineDB.Controllers.Api;

[Route("api/[controller]")]
[ApiController]
public class ReportsApiController : ControllerBase
{
    private readonly ExamOnlineDBContext _db;
    public ReportsApiController(ExamOnlineDBContext db) => _db = db;

    // GET: /api/reports/top-products
    // Lấy danh sách Top các câu hỏi có nhiều đáp án (Ví dụ minh họa)
    [HttpGet("top-questions")]
    public async Task<IActionResult> GetTopQuestions()
    {
        var data = await _db.Questions
            .Where(q => q.IsActive)
            .Select(q => new
            {
                q.QuestionId,
                q.Content,
                Difficulty = q.DifficultyLevel,
                OptionCount = q.Options.Count
            })
            .Take(5)
            .ToListAsync();

        return Ok(data);
    }

    // GET: /api/reports/exam-stats
    // Thống kê số lượng kỳ thi đang mở và đã đóng
    [HttpGet("exam-stats")]
    public async Task<IActionResult> GetExamStats()
    {
        var openCount = await _db.Exams.CountAsync(e => e.Status == 1);
        var closedCount = await _db.Exams.CountAsync(e => e.Status == 2);
        var draftCount = await _db.Exams.CountAsync(e => e.Status == 0);

        return Ok(new { Open = openCount, Closed = closedCount, Draft = draftCount });
    }
}
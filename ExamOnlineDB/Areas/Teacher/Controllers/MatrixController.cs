using ExamOnlineDB.Data;
using ExamOnlineDB.Models;
using ExamOnlineDB.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ExamOnlineDB.Areas.Teacher.Controllers;

[Area("Teacher")]
public class MatrixController : Controller
{
    private readonly ExamOnlineDBContext _db;
    public MatrixController(ExamOnlineDBContext db) => _db = db;

    private bool IsTeacher() => HttpContext.Session.GetString("RoleName") == "Teacher";

    // GET: /Teacher/Matrix
    public async Task<IActionResult> Index(int subjectId = 1)
    {
        if (!IsTeacher()) return RedirectToAction("Login", "Account", new { area = "" });

        var subject = await _db.Subjects.FindAsync(subjectId);
        if (subject == null) return NotFound();

        var vm = new MatrixConfigViewModel { SubjectId = subjectId, SubjectName = subject.SubjectName };
        var topics = await _db.Topics.Where(t => t.SubjectId == subjectId && t.IsActive).ToListAsync();

        foreach (var t in topics)
        {
            for (byte d = 1; d <= 3; d++)
            {
                var available = await _db.Questions
                    .CountAsync(q => q.TopicId == t.TopicId && q.DifficultyLevel == d && q.IsActive);
                vm.Rows.Add(new MatrixRow
                {
                    TopicId = t.TopicId,
                    TopicName = t.TopicName,
                    DifficultyLevel = d,
                    RequiredCount = 1, // Mặc định ban đầu là 1 câu
                    AvailableCount = available
                });
            }
        }
        vm.TotalQuestions = vm.Rows.Sum(r => r.RequiredCount);
        vm.IsEnough = vm.Rows.All(r => r.RequiredCount <= r.AvailableCount);

        // Truyền danh sách môn học ra View (nếu bạn muốn làm dropdown chọn môn)
        ViewBag.Subjects = await _db.Subjects.Where(s => s.IsActive).ToListAsync();

        return View(vm);
    }

    // POST: /Teacher/Matrix/Save
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(string matrixName, int subjectId, List<MatrixRowSave> rows)
    {
        if (!IsTeacher()) return RedirectToAction("Login", "Account", new { area = "" });

        if (string.IsNullOrWhiteSpace(matrixName) || rows == null || !rows.Any(r => r.QuestionCount > 0))
        {
            TempData["Error"] = "Vui lòng nhập tên ma trận và chọn ít nhất 1 câu hỏi.";
            return RedirectToAction(nameof(Index), new { subjectId });
        }

        // Tạo Ma trận mới
        var matrix = new ExamMatrix
        {
            MatrixName = matrixName,
            SubjectId = subjectId,
            TotalQuestions = rows.Sum(r => r.QuestionCount),
            CreatedBy = HttpContext.Session.GetInt32("UserId") ?? 1,
            IsActive = true,
            CreatedAt = DateTime.Now
        };
        _db.ExamMatrices.Add(matrix);
        await _db.SaveChangesAsync();

        // Lưu chi tiết ma trận (chỉ lưu những dòng có số câu > 0)
        foreach (var row in rows.Where(r => r.QuestionCount > 0))
        {
            _db.ExamMatrixDetails.Add(new ExamMatrixDetail
            {
                MatrixId = matrix.MatrixId,
                TopicId = row.TopicId,
                DifficultyLevel = row.DifficultyLevel,
                QuestionCount = row.QuestionCount,
                ScorePerQuestion = row.ScorePerQuestion
            });
        }
        await _db.SaveChangesAsync();

        TempData["Success"] = $"Lưu ma trận '{matrixName}' thành công!";
        return RedirectToAction(nameof(Index), new { subjectId });
    }
}
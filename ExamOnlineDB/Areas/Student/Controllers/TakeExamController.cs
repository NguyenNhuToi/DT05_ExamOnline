using ExamOnlineDB.Data;
using ExamOnlineDB.Models;
using ExamOnlineDB.Services;
using ExamOnlineDB.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ExamOnlineDB.Areas.Student.Controllers;

[Area("Student")]
public class TakeExamController : Controller
{
    private readonly IExamService _examService;
    private readonly ExamOnlineDBContext _db;

    public TakeExamController(IExamService examService, ExamOnlineDBContext db)
    {
        _examService = examService;
        _db = db;
    }

   
    public async Task<IActionResult> Index(int examId)
    {
        var studentId = HttpContext.Session.GetInt32("UserId");
        if (studentId is null)
            return RedirectToAction("Login", "Account", new { area = "" });

        var ue = await _examService.GetOrCreateUserExamAsync(examId, studentId.Value);
        if (ue == null)
            return NotFound("Không tìm thấy kỳ thi hoặc kỳ thi chưa mở.");

        var exam = await _examService.GetExamAsync(examId);
        if (exam == null)
            return NotFound();

        
        if (ue.Status == 2)
        {
            return RedirectToAction(nameof(Result), new { userExamId = ue.UserExamId });
        }

        var durationEnd = ue.StartedAt.AddMinutes(exam.DurationMinutes);
        var vm = new TakeExamViewModel
        {
            UserExam = ue,
            Exam = exam,
            EndTime = durationEnd < exam.EndTime ? durationEnd : exam.EndTime,
            Questions = ue.Questions.OrderBy(q => q.QuestionOrder).ToList()
        };
        return View(vm);
    }

    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveAnswer(int userExamQuestionId, int selectedOptionId)
    {
        var studentId = HttpContext.Session.GetInt32("UserId");
        if (studentId is null)
            return Json(new { success = false });

        var ok = await _examService.SaveAnswerAsync(userExamQuestionId, selectedOptionId, studentId.Value);
        return Json(new { success = ok });
    }

    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(int userExamId)
    {
        var studentId = HttpContext.Session.GetInt32("UserId");
        if (studentId is null)
            return Json(new { success = false });

        var submitted = await _examService.SubmitExamAsync(userExamId, studentId.Value);
        if (!submitted)
            return Json(new { success = false });

       
        return Json(new
        {
            success = true,
            redirectUrl = Url.Action(nameof(Result), new { userExamId = userExamId })
        });
    }

    
    public async Task<IActionResult> Result(int userExamId)
    {
        var studentId = HttpContext.Session.GetInt32("UserId");
        if (studentId is null)
            return RedirectToAction("Login", "Account", new { area = "" });

        var ue = await _db.UserExams
            .Include(u => u.Exam)
            .Include(u => u.Questions).ThenInclude(q => q.Question)
            .Include(u => u.Questions).ThenInclude(q => q.Options).ThenInclude(o => o.OriginalOption)
            .FirstOrDefaultAsync(u => u.UserExamId == userExamId && u.StudentId == studentId.Value);

        if (ue == null)
            return NotFound();

        return View(ue);
    }

   
    public async Task<IActionResult> Review(int userExamId)
    {
        var studentId = HttpContext.Session.GetInt32("UserId");
        if (studentId is null)
            return RedirectToAction("Login", "Account", new { area = "" });

        var ue = await _db.UserExams
            .Include(u => u.Exam)
            .Include(u => u.Questions).ThenInclude(q => q.Question)
            .Include(u => u.Questions).ThenInclude(q => q.Options).ThenInclude(o => o.OriginalOption)
            .FirstOrDefaultAsync(u => u.UserExamId == userExamId && u.StudentId == studentId.Value);

        if (ue == null || ue.Status != 2) 
            return NotFound();

        return View(ue);
    }
}
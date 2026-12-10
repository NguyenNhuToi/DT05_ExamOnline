using ExamOnlineDB.Data;
using ExamOnlineDB.Models;
using ExamOnlineDB.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text;
using X.PagedList;
using X.PagedList.EF;

namespace ExamOnlineDB.Areas.Teacher.Controllers;

[Area("Teacher")]
public class QuestionsController : Controller
{
    private readonly ExamOnlineDBContext _db;
    public QuestionsController(ExamOnlineDBContext db) => _db = db;

    private bool IsTeacher() => HttpContext.Session.GetString("RoleName") == "Teacher";

    // GET: /Teacher/Questions?searchString=abc&page=1
    public async Task<IActionResult> Index(string searchString, int? page)
    {
        if (!IsTeacher())
            return RedirectToAction("Login", "Account", new { area = "" });

        var query = _db.Questions
            .Include(q => q.Topic)
            .Include(q => q.Options)
            .Where(q => q.IsActive)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchString))
        {
            query = query.Where(q => q.Content.Contains(searchString));
        }

        var totalCount = await query.CountAsync();
        var easyCount = await query.CountAsync(q => q.DifficultyLevel == 1);
        var mediumCount = await query.CountAsync(q => q.DifficultyLevel == 2);
        var hardCount = await query.CountAsync(q => q.DifficultyLevel == 3);

        int pageSize = 10;
        int pageNumber = page ?? 1;

        var pagedList = await query
            .OrderByDescending(q => q.QuestionId)
            .ToPagedListAsync(pageNumber, pageSize);

        var vm = new QuestionListViewModel
        {
            Questions = pagedList.ToList(),
            TotalCount = totalCount,
            EasyCount = easyCount,
            MediumCount = mediumCount,
            HardCount = hardCount
        };

        ViewBag.SearchString = searchString;
        ViewBag.PagedList = pagedList;

        return View(vm);
    }

    // GET: /Teacher/Questions/Create
    public async Task<IActionResult> Create()
    {
        if (!IsTeacher()) return RedirectToAction("Login", "Account", new { area = "" });
        ViewBag.Subjects = await _db.Subjects.Where(s => s.IsActive).ToListAsync();
        ViewBag.Topics = new List<Topic>();
        return View();
    }

    // POST: /Teacher/Questions/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Content,DifficultyLevel,TopicId")] Question question, List<string> optionContent, int correctIndex)
    {
        var filteredOptions = (optionContent ?? new List<string>())
            .Select((content, originalIndex) => new { content, originalIndex })
            .Where(x => !string.IsNullOrWhiteSpace(x.content))
            .ToList();

        if (!filteredOptions.Any(x => x.originalIndex == correctIndex))
            ModelState.AddModelError("", "Vui lòng chọn một đáp án hợp lệ làm đáp án đúng.");

        optionContent = filteredOptions.Select(x => x.content.Trim()).ToList();

        if (string.IsNullOrWhiteSpace(question.Content) || optionContent.Count < 2)
        {
            ModelState.AddModelError("", "Cần nhập nội dung câu hỏi và ít nhất 2 đáp án.");
            ViewBag.Subjects = await _db.Subjects.Where(s => s.IsActive).ToListAsync();
            return View(question);
        }

        var creatorId = HttpContext.Session.GetInt32("UserId");
        if (!IsTeacher() || creatorId is null)
            return RedirectToAction("Login", "Account", new { area = "" });

        question.CreatedBy = creatorId.Value;
        question.CreatedAt = DateTime.Now;
        question.IsActive = true;

        _db.Questions.Add(question);
        await _db.SaveChangesAsync();

        var filteredCorrectIndex = filteredOptions.FindIndex(x => x.originalIndex == correctIndex);
        for (int i = 0; i < optionContent.Count; i++)
        {
            _db.QuestionOptions.Add(new QuestionOption
            {
                QuestionId = question.QuestionId,
                Content = optionContent[i],
                IsCorrect = (i == filteredCorrectIndex)
            });
        }
        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    // GET: /Teacher/Questions/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        if (!IsTeacher()) return RedirectToAction("Login", "Account", new { area = "" });
        var q = await _db.Questions.Include(x => x.Options).FirstOrDefaultAsync(x => x.QuestionId == id);
        if (q == null || !q.IsActive) return NotFound();

        ViewBag.Subjects = await _db.Subjects.Where(s => s.IsActive).ToListAsync();
        ViewBag.Topics = await _db.Topics.Where(t => t.IsActive).ToListAsync();
        return View(q);
    }

    // POST: /Teacher/Questions/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Content,DifficultyLevel,TopicId")] Question question, List<string> optionContent, int correctIndex)
    {
        if (!IsTeacher()) return RedirectToAction("Login", "Account", new { area = "" });
        var q = await _db.Questions.Include(x => x.Options).FirstOrDefaultAsync(x => x.QuestionId == id);
        if (q == null || !q.IsActive) return NotFound();

        var filteredOptions = (optionContent ?? new List<string>())
            .Select((content, originalIndex) => new { content, originalIndex })
            .Where(x => !string.IsNullOrWhiteSpace(x.content))
            .Select(x => x.content.Trim())
            .ToList();

        if (string.IsNullOrWhiteSpace(question.Content)
            || filteredOptions.Count < 2
            || correctIndex < 0
            || correctIndex >= (optionContent?.Count ?? 0)
            || string.IsNullOrWhiteSpace(optionContent?[correctIndex]))
        {
            ModelState.AddModelError("", "Cần nội dung câu hỏi, ít nhất 2 đáp án và một đáp án đúng hợp lệ.");
            ViewBag.Subjects = await _db.Subjects.Where(s => s.IsActive).ToListAsync();
            return View(q);
        }

        q.Content = question.Content;
        q.DifficultyLevel = question.DifficultyLevel;
        q.TopicId = question.TopicId;
        q.UpdatedAt = DateTime.Now;

        // Xử lý cập nhật đáp án (Không dùng RemoveRange để tránh lỗi khóa ngoại)
        var oldOptions = q.Options.OrderBy(o => o.OptionId).ToList();
        var newOptions = filteredOptions;

        for (int i = 0; i < newOptions.Count; i++)
        {
            bool isCorrect = false;
            if (optionContent != null)
            {
                var indexedOptions = optionContent
                    .Select((content, originalIndex) => new { content, originalIndex })
                    .Where(x => !string.IsNullOrWhiteSpace(x.content))
                    .ToList();
                isCorrect = (indexedOptions[i].originalIndex == correctIndex);
            }

            if (i < oldOptions.Count)
            {
                oldOptions[i].Content = newOptions[i];
                oldOptions[i].IsCorrect = isCorrect;
            }
            else
            {
                _db.QuestionOptions.Add(new QuestionOption
                {
                    QuestionId = q.QuestionId,
                    Content = newOptions[i],
                    IsCorrect = isCorrect
                });
            }
        }

        if (oldOptions.Count > newOptions.Count)
        {
            for (int i = newOptions.Count; i < oldOptions.Count; i++)
            {
                bool isUsed = await _db.UserExamOptions.AnyAsync(u => u.OriginalOptionId == oldOptions[i].OptionId);
                if (!isUsed)
                {
                    _db.QuestionOptions.Remove(oldOptions[i]);
                }
            }
        }

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // API: Lấy danh sách chủ đề theo môn học (Dùng cho AJAX)
    [HttpGet]
    public async Task<IActionResult> GetTopicsBySubject(int subjectId)
    {
        var topics = await _db.Topics
            .Where(t => t.SubjectId == subjectId && t.IsActive)
            .Select(t => new { t.TopicId, t.TopicName })
            .ToListAsync();

        return Json(topics);
    }

    // GET: /Teacher/Questions/Import
    public async Task<IActionResult> Import()
    {
        if (!IsTeacher()) return RedirectToAction("Login", "Account", new { area = "" });
        ViewBag.Subjects = await _db.Subjects.Where(s => s.IsActive).ToListAsync();
        return View(new ImportQuestionViewModel());
    }

    // POST: /Teacher/Questions/Import
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Import(ImportQuestionViewModel model)
    {
        if (!IsTeacher()) return RedirectToAction("Login", "Account", new { area = "" });
        ViewBag.Subjects = await _db.Subjects.Where(s => s.IsActive).ToListAsync();

        if (model.FileUpload == null || model.FileUpload.Length == 0)
        {
            ModelState.AddModelError("FileUpload", "Vui lòng chọn file CSV.");
            return View("~/Areas/Teacher/Views/Questions/Import.cshtml", model);
        }

        if (model.TopicId <= 0)
        {
            ModelState.AddModelError("TopicId", "Vui lòng chọn chủ đề.");
            return View("~/Areas/Teacher/Views/Questions/Import.cshtml", model);
        }

        var creatorId = HttpContext.Session.GetInt32("UserId");
        if (creatorId == null) return RedirectToAction("Login", "Account", new { area = "" });

        try
        {
            using var reader = new StreamReader(model.FileUpload.OpenReadStream(), System.Text.Encoding.UTF8);
            string? line;
            bool isFirstLine = true;
            int successCount = 0;

            while ((line = await reader.ReadLineAsync()) != null)
            {
                if (isFirstLine)
                {
                    isFirstLine = false;
                    continue;
                }

                if (string.IsNullOrWhiteSpace(line)) continue;

                // Sử dụng hàm ParseCsvLine để tách chuỗi đúng cách (bỏ qua dấu phẩy trong ngoặc kép)
                var parts = ParseCsvLine(line);
                if (parts.Count < 7) continue;

                // LÀM SẠCH DỮ LIỆU TRƯỚC KHI LƯU
                var content = CleanString(parts[0]);
                var difficultyStr = CleanString(parts[1]);
                var answerA = CleanString(parts[2]);
                var answerB = CleanString(parts[3]);
                var answerC = CleanString(parts[4]);
                var answerD = CleanString(parts[5]);
                var correctChar = CleanString(parts[6]).ToUpper();

                if (string.IsNullOrWhiteSpace(content) || string.IsNullOrWhiteSpace(correctChar)) continue;

                // Xác định mức độ (mặc định là 1 nếu không đọc được)
                byte difficulty = 1;
                if (byte.TryParse(difficultyStr, out var d) && d >= 1 && d <= 3)
                {
                    difficulty = d;
                }

                var question = new Question
                {
                    TopicId = model.TopicId,
                    Content = content,
                    DifficultyLevel = difficulty,
                    CreatedBy = creatorId.Value,
                    CreatedAt = DateTime.Now,
                    IsActive = true
                };

                _db.Questions.Add(question);
                await _db.SaveChangesAsync();

                // Thêm đáp án
                var options = new List<(string Content, char Label)>
                {
                    (answerA, 'A'), (answerB, 'B'), (answerC, 'C'), (answerD, 'D')
                };

                foreach (var opt in options)
                {
                    if (string.IsNullOrWhiteSpace(opt.Content)) continue;
                    bool isCorrect = (correctChar == opt.Label.ToString());

                    _db.QuestionOptions.Add(new QuestionOption
                    {
                        QuestionId = question.QuestionId,
                        Content = opt.Content,
                        IsCorrect = isCorrect
                    });
                }

                await _db.SaveChangesAsync();
                successCount++;
            }

            TempData["Success"] = $"Đã nhập thành công {successCount} câu hỏi từ file CSV!";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("", "Lỗi khi đọc file: " + ex.Message);
            return View("~/Areas/Teacher/Views/Questions/Import.cshtml", model);
        }
    }

    // Hàm phụ: Làm sạch chuỗi (Xóa khoảng trắng và dấu ngoặc kép ở 2 đầu)
    private string CleanString(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return string.Empty;
        return input.Trim().Trim('"');
    }

    // Hàm phụ: Phân tích dòng CSV chuẩn (Hỗ trợ dấu phẩy nằm trong ngoặc kép)
    private List<string> ParseCsvLine(string line)
    {
        var result = new List<string>();
        bool inQuotes = false;
        StringBuilder currentPart = new StringBuilder();

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];

            if (c == '\"')
            {
                // Nếu gặp 2 dấu ngoặc kép liên tiếp (""), nó đại diện cho 1 dấu ngoặc kép thực sự
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '\"')
                {
                    currentPart.Append('\"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (c == ',' && !inQuotes)
            {
                result.Add(currentPart.ToString());
                currentPart.Clear();
            }
            else
            {
                currentPart.Append(c);
            }
        }
        result.Add(currentPart.ToString());

        return result;
    }

    // POST: /Teacher/Questions/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        if (!IsTeacher()) return RedirectToAction("Login", "Account", new { area = "" });
        var q = await _db.Questions.FindAsync(id);
        if (q != null)
        {
            q.IsActive = false;
            await _db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }
}
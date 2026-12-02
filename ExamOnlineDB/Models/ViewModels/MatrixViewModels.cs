using System.ComponentModel.DataAnnotations;

namespace ExamOnlineDB.ViewModels;

public class MatrixSaveViewModel
{
    public string MatrixName { get; set; } = string.Empty;
    public int SubjectId { get; set; }
    public List<MatrixRowSave> Rows { get; set; } = new();
}

public class MatrixRowSave
{
    public int TopicId { get; set; }
    public byte DifficultyLevel { get; set; }
    public int QuestionCount { get; set; }
    public decimal ScorePerQuestion { get; set; } = 1.0m; // Mặc định 1 điểm/câu
}
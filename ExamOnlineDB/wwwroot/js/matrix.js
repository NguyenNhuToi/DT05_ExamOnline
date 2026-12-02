// @ts-nocheck
document.addEventListener('DOMContentLoaded', function () {
    // 1. Xử lý chuyển trang khi chọn môn học
    var subjectSelector = document.getElementById('subjectSelector');
    if (subjectSelector) {
        subjectSelector.addEventListener('change', function () {
            window.location.href = '/Teacher/Matrix?subjectId=' + this.value;
        });
    }

    // 2. Logic tính tổng số câu và gợi ý điểm
    function updateScoreAndTotal() {
        let totalQuestions = 0;
        var countInputs = document.getElementsByClassName('question-count');
        for (var i = 0; i < countInputs.length; i++) {
            totalQuestions += parseInt(countInputs[i].value) || 0;
        }

        var totalEl = document.getElementById('totalQuestions');
        if (totalEl) {
            totalEl.textContent = totalQuestions;
        }

        if (totalQuestions > 0) {
            let suggestedScore = (10 / totalQuestions).toFixed(1);
            var scoreInputs = document.getElementsByClassName('score-input');
            for (var i = 0; i < scoreInputs.length; i++) {
                scoreInputs[i].value = suggestedScore;
            }
        }
    }

    var countInputs = document.getElementsByClassName('question-count');
    for (var i = 0; i < countInputs.length; i++) {
        countInputs[i].addEventListener('input', updateScoreAndTotal);
    }

    updateScoreAndTotal();
});
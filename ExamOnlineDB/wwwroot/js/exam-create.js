// @ts-nocheck
document.addEventListener('DOMContentLoaded', function () {
    var subjectSelect = document.getElementById('subjectSelect');
    var matrixSelect = document.getElementById('matrixSelect');

    if (!subjectSelect || !matrixSelect) return;

    subjectSelect.addEventListener('change', function () {
        var subjectId = this.value;

        matrixSelect.innerHTML = '<option value="">Đang tải...</option>';
        matrixSelect.disabled = true;

        if (subjectId) {
            fetch('/Teacher/Exams/GetMatricesBySubject?subjectId=' + subjectId)
                .then(function (response) { return response.json(); })
                .then(function (data) {
                    matrixSelect.innerHTML = '<option value="">-- Chọn Ma trận --</option>';
                    if (data.length === 0) {
                        matrixSelect.innerHTML = '<option value="">-- Môn này chưa có ma trận --</option>';
                    } else {
                        data.forEach(function (m) {
                            var option = document.createElement('option');
                            option.value = m.matrixId;
                            option.textContent = m.matrixName;
                            matrixSelect.appendChild(option);
                        });
                        matrixSelect.disabled = false;
                    }
                })
                .catch(function (error) {
                    console.error('Lỗi tải ma trận:', error);
                    matrixSelect.innerHTML = '<option value="">Lỗi tải dữ liệu</option>';
                });
        } else {
            matrixSelect.innerHTML = '<option value="">-- Vui lòng chọn Môn học trước --</option>';
        }
    });
});
// @ts-nocheck
document.addEventListener('DOMContentLoaded', function () {
    const examForm = document.getElementById('examForm');

    // Nếu không phải trang làm bài thi thì bỏ qua
    if (!examForm) return;

    // Lấy dữ liệu từ thuộc tính data-* của thẻ form
    const userExamId = parseInt(examForm.getAttribute('data-userexamid'));
    const endTimeStr = examForm.getAttribute('data-endtime');
    const endTime = new Date(endTimeStr).getTime();

    // Lấy token chống giả mạo
    const tokenInput = document.querySelector('input[name="__RequestVerificationToken"]');
    const verificationToken = tokenInput ? tokenInput.value : '';

    // 1. Khởi động đồng hồ đếm ngược
    if (typeof startCountdown === 'function') {
        startCountdown(endTime, userExamId, verificationToken);
    } else {
        console.error("Lỗi: Không tìm thấy hàm startCountdown.");
    }

    // 2. Đánh dấu các câu đã trả lời khi load trang
    document.querySelectorAll('.answer-radio:checked').forEach(function (radio) {
        const qid = radio.getAttribute('data-qid');
        const status = document.getElementById('status-' + qid);
        if (status) {
            status.className = 'badge bg-success';
            status.textContent = 'Đã trả lời';
        }
    });

    // 3. Tự động lưu đáp án khi click
    document.querySelectorAll('.answer-radio').forEach(function (radio) {
        radio.addEventListener('change', function () {
            const qid = radio.getAttribute('data-qid');
            const oid = radio.value;

            const xhr = new XMLHttpRequest();
            xhr.open("POST", '/Student/TakeExam/SaveAnswer', true);
            xhr.setRequestHeader("Content-Type", "application/x-www-form-urlencoded");
            xhr.onreadystatechange = function () {
                if (xhr.readyState === 4 && xhr.status === 200) {
                    const res = JSON.parse(xhr.responseText);
                    if (res.success) {
                        const status = document.getElementById('status-' + qid);
                        if (status) {
                            status.className = 'badge bg-success';
                            status.textContent = 'Đã trả lời';
                        }
                    }
                }
            };
            xhr.send("__RequestVerificationToken=" + encodeURIComponent(verificationToken) +
                "&userExamQuestionId=" + qid +
                "&selectedOptionId=" + oid);
        });
    });

    // 4. Xử lý sự kiện bấm nút Nộp bài
    const submitButton = document.getElementById('btnSubmit');
    if (submitButton) {
        submitButton.addEventListener('click', function () {
            if (!confirm('Bạn chắc chắn muốn nộp bài? Không thể sửa lại sau khi nộp.')) return;

            const xhr = new XMLHttpRequest();
            xhr.open("POST", '/Student/TakeExam/Submit', true);
            xhr.setRequestHeader("Content-Type", "application/x-www-form-urlencoded");
            xhr.onreadystatechange = function () {
                if (xhr.readyState === 4 && xhr.status === 200) {
                    const res = JSON.parse(xhr.responseText);
                    if (res.success) {
                        alert('Nộp bài thành công!');
                        window.location.href = res.redirectUrl;
                    } else {
                        alert('Có lỗi xảy ra khi nộp bài. Vui lòng thử lại.');
                    }
                }
            };
            xhr.send("__RequestVerificationToken=" + encodeURIComponent(verificationToken) +
                "&userExamId=" + userExamId);
        });
    }
});
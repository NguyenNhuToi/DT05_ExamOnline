// @ts-nocheck

// Hàm xử lý chung cho cả Create và Import
function initSubjectTopicDropdown(subjectSelectId, topicSelectId, apiUrl) {
    var subjectSelect = document.getElementById(subjectSelectId);
    var topicSelect = document.getElementById(topicSelectId);

    if (!subjectSelect || !topicSelect) return;

    subjectSelect.addEventListener('change', function () {
        var subjectId = this.value;

        topicSelect.innerHTML = '<option value="">Đang tải...</option>';
        topicSelect.disabled = true;

        if (subjectId) {
            fetch(apiUrl + '?subjectId=' + subjectId)
                .then(function (response) { return response.json(); })
                .then(function (data) {
                    topicSelect.innerHTML = '<option value="">-- Chọn Chủ đề --</option>';

                    if (data.length === 0) {
                        topicSelect.innerHTML = '<option value="">-- Môn này chưa có chủ đề --</option>';
                    } else {
                        data.forEach(function (topic) {
                            var option = document.createElement('option');
                            option.value = topic.topicId;
                            option.textContent = topic.topicName;
                            topicSelect.appendChild(option);
                        });
                        topicSelect.disabled = false;
                    }
                })
                .catch(function (error) {
                    console.error('Lỗi tải chủ đề:', error);
                    topicSelect.innerHTML = '<option value="">Lỗi tải dữ liệu</option>';
                });
        } else {
            topicSelect.innerHTML = '<option value="">-- Vui lòng chọn Môn học trước --</option>';
        }
    });
}

// Khởi tạo khi trang load xong
document.addEventListener('DOMContentLoaded', function () {
    // Dùng cho trang Create
    initSubjectTopicDropdown('subjectSelect', 'topicSelect', '/Teacher/Questions/GetTopicsBySubject');

    // Dùng cho trang Import (nếu bạn có đặt id giống hệt)
    // Nếu id ở trang Import khác (ví dụ: importSubjectSelect), bạn có thể gọi thêm.
});
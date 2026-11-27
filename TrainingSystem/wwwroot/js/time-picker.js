
// 初始化網站所有時間選擇器
document.querySelectorAll(".time-picker").forEach(function (element) {

    let originalValue = "";
    let isConfirmed = false;

    flatpickr(element, {
        enableTime: true,
        noCalendar: true,
        dateFormat: "H:i",
        time_24hr: true,
        minuteIncrement: 1,
        allowInput: false,

        // 開啟選擇器時，記錄原本時間
        onOpen: function (selectedDates, dateStr, instance) {
            originalValue = instance.input.value;
            isConfirmed = false;
        },

        // 建立確認按鈕
        onReady: function (selectedDates, dateStr, instance) {

            const confirmButton = document.createElement("button");

            confirmButton.type = "button";
            confirmButton.textContent = "確認";
            confirmButton.className = "btn btn-primary btn-sm";

            confirmButton.style.width = "100%";
            confirmButton.style.marginTop = "8px";

            confirmButton.addEventListener("click", function () {

                if (instance.selectedDates.length > 0) {
                    isConfirmed = true;

                    instance.setDate(
                        instance.selectedDates[0],
                        true,
                        "H:i"
                    );

                    instance.close();
                }
            });

            instance.calendarContainer.appendChild(confirmButton);
        },

        // 關閉時，如果沒有確認就恢復原本時間
        onClose: function (selectedDates, dateStr, instance) {

            if (!isConfirmed) {
                if (originalValue) {
                    instance.setDate(originalValue, false, "H:i");
                } else {
                    instance.clear();
                }
            }

            isConfirmed = false;
        }
    });

});

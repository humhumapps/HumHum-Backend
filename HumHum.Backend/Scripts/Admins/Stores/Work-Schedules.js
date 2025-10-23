$(document).ready(function () {
    $("#new-button").on('click', function () {
        $('html').addClass('is-clipped');
        $('#add-work-schedule-dialog').addClass('is-active');
    });

    $("#add-work-schedule-dialog [data-day-of-week]").change(function () {
        var dayofWeek = $(this).data("day-of-week");
        var selectedIndex = $(this).get(0).selectedIndex;

        workScheduleTypeChanged("AddWorkScheduleViewModel", dayofWeek, selectedIndex);
    });

    $("#edit-work-schedule-dialog [data-day-of-week]").change(function () {
        var dayofWeek = $(this).data("day-of-week");
        var selectedIndex = $(this).get(0).selectedIndex;

        workScheduleTypeChanged("EditWorkScheduleViewModel", dayofWeek, selectedIndex);
    });

    $(document).on("click", ".edit-work-schedule-button", function (e) {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);

        var workSchedule = dataDiv.data("work-schedule");

        $("input[name='EditWorkScheduleViewModel.Id']").val(id);
        $("input[name='EditWorkScheduleViewModel.ArabicName']").val(workSchedule.ArabicName);
        $("input[name='EditWorkScheduleViewModel.EnglishName']").val(workSchedule.EnglishName);

        setDayWorkSchedule("EditWorkScheduleViewModel", "Saturday", workSchedule.Saturday);
        setDayWorkSchedule("EditWorkScheduleViewModel", "Sunday", workSchedule.Sunday);
        setDayWorkSchedule("EditWorkScheduleViewModel", "Monday", workSchedule.Monday);
        setDayWorkSchedule("EditWorkScheduleViewModel", "Tuesday", workSchedule.Tuesday);
        setDayWorkSchedule("EditWorkScheduleViewModel", "Wednesday", workSchedule.Wednesday);
        setDayWorkSchedule("EditWorkScheduleViewModel", "Thursday", workSchedule.Thursday);
        setDayWorkSchedule("EditWorkScheduleViewModel", "Friday", workSchedule.Friday);

        $('html').addClass('is-clipped');
        $('#edit-work-schedule-dialog').addClass('is-active');
    });

    $(document).on("click", ".delete-work-schedule-button", function () {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);
        var workSchedule = dataDiv.data("work-schedule");

        $("#delete-work-schedule-dialog input[name='Id']").val(id);
        $("#deleted-work-schedule-name").text(workSchedule.EnglishName + " - " + workSchedule.ArabicName);

        $('html').addClass("is-clipped");
        $('#delete-work-schedule-dialog').addClass("is-active");
    });
});

function setDayWorkSchedule(viewModelName, dayOfWeek, workSchedule) {
    if (workSchedule !== undefined && workSchedule !== null) {
        $(`select[name='${viewModelName}.${dayOfWeek}.ScheduleType'] option`)[workSchedule.ScheduleType + 1].selected = true;

        workScheduleTypeChanged(viewModelName, dayOfWeek, workSchedule.ScheduleType + 1);

        $(`input[name='${viewModelName}.${dayOfWeek}.FirstShiftStart']`).val(getDate(workSchedule.FirstShiftStart));
        $(`input[name='${viewModelName}.${dayOfWeek}.FirstShiftEnd']`).val(getDate(workSchedule.FirstShiftEnd));
        $(`input[name='${viewModelName}.${dayOfWeek}.SecondShiftStart']`).val(getDate(workSchedule.SecondShiftStart));
        $(`input[name='${viewModelName}.${dayOfWeek}.SecondShiftEnd']`).val(getDate(workSchedule.SecondShiftEnd));
    } else {
        $(`select[name='${viewModelName}.${dayOfWeek}.ScheduleType']`).val("");
        $(`input[name='${viewModelName}.${dayOfWeek}.FirstShiftStart']`).val("");
        $(`input[name='${viewModelName}.${dayOfWeek}.FirstShiftEnd']`).val("");
        $(`input[name='${viewModelName}.${dayOfWeek}.SecondShiftStart']`).val("");
        $(`input[name='${viewModelName}.${dayOfWeek}.SecondShiftEnd']`).val("");
    }
}

function getDate(dateValue) {
    if (dateValue === undefined || dateValue === null || dateValue.length < 1) {
        return null;
    }

    var formattedDate = moment.utc(dateValue).format('HH:mm');

    return formattedDate;
}

function workScheduleTypeChanged(viewModelName, dayOfWeek, selectedIndex) {
    var firstShiftStartField = $(`input[name='${viewModelName}.${dayOfWeek}.FirstShiftStart']`).closest(".field");
    var firstShiftEndField = $(`input[name='${viewModelName}.${dayOfWeek}.FirstShiftEnd']`).closest(".field");
    var secondShiftStartField = $(`input[name='${viewModelName}.${dayOfWeek}.SecondShiftStart']`).closest(".field");
    var secondShiftEndField = $(`input[name='${viewModelName}.${dayOfWeek}.SecondShiftEnd']`).closest(".field");

    switch (selectedIndex) {
        case 1:
            firstShiftStartField.removeClass("is-hidden");
            firstShiftEndField.removeClass("is-hidden");

            secondShiftStartField.addClass("is-hidden");
            secondShiftEndField.addClass("is-hidden");
            break;
        case 2:
            firstShiftStartField.removeClass("is-hidden");
            firstShiftEndField.removeClass("is-hidden");

            secondShiftStartField.removeClass("is-hidden");
            secondShiftEndField.removeClass("is-hidden");
            break;
        default:
            firstShiftStartField.addClass("is-hidden");
            firstShiftEndField.addClass("is-hidden");

            secondShiftStartField.addClass("is-hidden");
            secondShiftEndField.addClass("is-hidden");
            break;
    }
}

function onBegin() {
    clearFormErrors($(this));

    $(this).find(":input").prop("disabled", true);
    $(".button[type='submit']").addClass("is-loading");
}

function clearFormErrors(form) {
    var validator = form.validate();

    var errors = form.find("span.is-danger");

    errors.each(function () {
        validator.settings.success($(this));

        $(this).removeClass("field-validation-no-valid");
        $(this).addClass("field-validation-valid");
        $(this).empty();
    });
}

function onAddSuccess(response) {
    if (response.Result === true) {
        if (response.Url) {
            window.location.href = response.Url;
        } else {
            window.location.reload();
        }
    } else {
        var scrolledToFirstElement = false;

        var errors = [];

        Object.keys(response.Errors).forEach(function (key) {
            var element = $('span[data-valmsg-for="AddWorkScheduleViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

            if (element.length > 0) {
                setError(element, response.Errors[key]);

                if (!scrolledToFirstElement) {
                    scrolledToFirstElement = true;

                    element.parent().get(0).scrollIntoView(true);
                }
            } else {
                errors.push(response.Errors[key]);
            }
        });

        if (errors.length > 0) {
            var errorsHtml = "<li>" + errors.join("</li><li>") + "</li>";

            $('#add-work-schedule-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#add-work-schedule-form .validation-summary-errors').get(0).scrollIntoView(true);
            }
        }
    }
}

function onEditSuccess(response) {
    if (response.Result === true) {
        if (response.Url) {
            window.location.href = response.Url;
        } else {
            window.location.reload();
        }
    } else {
        var scrolledToFirstElement = false;

        var errors = [];

        Object.keys(response.Errors).forEach(function (key) {
            var element = $('span[data-valmsg-for="EditWorkScheduleViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

            if (element.length > 0) {
                setError(element, response.Errors[key]);

                if (!scrolledToFirstElement) {
                    scrolledToFirstElement = true;

                    element.parent().get(0).scrollIntoView(true);
                }
            } else {
                errors.push(response.Errors[key]);
            }
        });

        if (errors.length > 0) {
            var errorsHtml = "<li>" + errors.join("</li><li>") + "</li>";

            $('#edit-work-schedule-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#edit-work-schedule-form .validation-summary-errors').get(0).scrollIntoView(true);
            }
        }
    }
}

function onFailure(response) {
    console.log("On Failure");
    window.location.reload();
}

function onComplete() {
    $(this).find(":input").prop("disabled", false);
    $(".button[type='submit']").removeClass("is-loading");
}

function setError(span, message) {
    if (span && span.length > 0) {
        $(span).html(message);
        if (message && message != "") {
            $(span).removeClass("field-validation-valid");
            $(span).addClass("field-validation-no-valid");
        } else {
            $(span).removeClass("field-validation-no-valid");
            $(span).addClass("field-validation-valid");
        }
    }
}
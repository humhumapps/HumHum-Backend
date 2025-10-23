$(document).ready(function () {
    $("#new-button").on('click', function () {
        $('html').addClass('is-clipped');
        $('#add-cancellation-reason-dialog').addClass('is-active');
    });

    $(document).on("click", ".edit-cancellation-reason-button", function (e) {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);

        $("input[name='EditCancellationReasonViewModel.Id']").val(id);
        $("input[name='EditCancellationReasonViewModel.ArabicName']").val(dataDiv.data("arabic-name"));
        $("input[name='EditCancellationReasonViewModel.EnglishName']").val(dataDiv.data("english-name"));
        $("input[name='EditCancellationReasonViewModel.Position']").val(dataDiv.data("position"));

        $('html').addClass('is-clipped');
        $('#edit-cancellation-reason-dialog').addClass('is-active');
    });

    $(document).on("click", ".delete-cancellation-reason-button", function () {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);
        var englishName = dataDiv.data("english-name");
        var arabicName = dataDiv.data("arabic-name");

        $("#delete-cancellation-reason-dialog input[name='Id']").val(id);
        $("#deleted-cancellation-reason-name").text(englishName + " - " + arabicName);

        $('html').addClass("is-clipped");
        $('#delete-cancellation-reason-dialog').addClass("is-active");
    });
});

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
        var errors = [];

        var scrolledToFirstElement = false;

        Object.keys(response.Errors).forEach(function (key) {
            var element = $('span[data-valmsg-for="AddCancellationReasonViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#add-cancellation-reason-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#add-cancellation-reason-form .validation-summary-errors').get(0).scrollIntoView(true);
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
        var errors = [];

        var scrolledToFirstElement = false;

        Object.keys(response.Errors).forEach(function (key) {
            var element = $('span[data-valmsg-for="EditCancellationReasonViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#edit-cancellation-reason-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#edit-cancellation-reason-form .validation-summary-errors').get(0).scrollIntoView(true);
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
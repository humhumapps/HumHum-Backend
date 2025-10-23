$(document).ready(function () {
    $("#page-size-select").change(function () {
        this.form.submit();
    });

    $("[data-utc-time]").each(function (index, e) {
        var element = $(e);

        var utcTime = moment(Date.parse(element.data("utc-time")));

        var formattedLocalTime = utcTime.format("HH:mm:ss YYYY-MM-DD");

        if (element.is("input")) {
            element.val(formattedLocalTime);
        } else {
            element.text(formattedLocalTime);
        }
    });

    $(document).on("click", ".edit-client-button", function () {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);

        $("input[name='EditClientViewModel.Id']").val(id);
        $("input[name='EditClientViewModel.Name']").val(dataDiv.data("name"));
        $("input[name='EditClientViewModel.Gender']").val([dataDiv.data("gender")]);
        $("input[name='EditClientViewModel.MobileNumber']").val(dataDiv.data("mobile-number"));
        $("input[name='EditClientViewModel.Email']").val(dataDiv.data("email"));
        $("input[name='EditClientViewModel.Password']").val("");
        $("input[name='EditClientViewModel.PasswordConfirmation']").val("");

        var accountStatus = dataDiv.data("account-status");

        $("select[name='EditClientViewModel.AccountStatus'] option[value='" + accountStatus + "']").attr('selected', true);

        var clientPhotoUrl = dataDiv.data("profile-photo");

        $("input[name='EditClientViewModel.ProfilePhotoUrl']").val(clientPhotoUrl);

        if (clientPhotoUrl !== null && clientPhotoUrl !== undefined && clientPhotoUrl.length > 0) {
            $("#edit-client-form .edit-client-profile-photo").attr('src', clientPhotoUrl);
        }

        $('html').addClass('is-clipped');
        $('#edit-client-dialog').addClass('is-active');
    });

    $(".edit-client-profile-photo").click(function (e) {
        $("#edit-client-profile-photo-input").click();
    });

    $("#edit-client-profile-photo-input").change(function () {
        previewImage(this, ".edit-client-profile-photo");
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

function onSuccess(response) {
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
            var element = $('span[data-valmsg-for="EditClientViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#edit-client-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#edit-client-form .validation-summary-errors').get(0).scrollIntoView(true);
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

function previewImage(uploader, selector) {
    if (uploader.files && uploader.files[0]) {
        $(selector).attr('src',
            window.URL.createObjectURL(uploader.files[0]));
    }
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
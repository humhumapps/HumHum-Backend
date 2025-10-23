$(document).ready(function () {
    $('#tabs li').on('click', function () {
        var tab = $(this).data('tab');

        $('#tabs li').removeClass('is-active');
        $(this).addClass('is-active');

        $('#tab-content div').removeClass('is-active');
        $('div[data-content="' + tab + '"]').addClass('is-active');
    });

    $("input[name='ComingSoonImageFile']").change(function () {
        if (this.files && this.files.length > 0) {
            var fileName = $("#coming-soon-image-file-name");
            fileName.text(this.files[0].name);
        }
    });

    $("select[name='ViewModel.CaptainPerOrderCommissionType']").change(captainCommissionTypeChange);

    captainCommissionTypeChange();

    $("select[name='ViewModel.StorePerOrderCommissionType']").change(captainCommissionTypeChange);

    storeCommissionTypeChange();
});

function captainCommissionTypeChange() {
    var selectedIndex = $("select[name='ViewModel.CaptainPerOrderCommissionType']").get().selectedIndex;

    if (selectedIndex === 0) {
        $("input[name='ViewModel.CaptainPerOrderCommission']").removeAttr("max");
    } else {
        $("input[name='ViewModel.CaptainPerOrderCommission']").attr("max", 100);
    }
}

function storeCommissionTypeChange() {
    var selectedIndex = $("select[name='ViewModel.StorePerOrderCommissionType']").get().selectedIndex;

    if (selectedIndex === 0) {
        $("input[name='ViewModel.StorePerOrderCommission']").removeAttr("max");
    } else {
        $("input[name='ViewModel.StorePerOrderCommission']").attr("max", 100);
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

function onSuccess(response) {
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
            var element = $('span[data-valmsg-for="ViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

            if (element.length > 0) {
                setError(element, response.Errors[key]);

                if (!scrolledToFirstElement) {
                    scrolledToFirstElement = true;

                    var containerTab = element.closest(".container[data-content]");

                    if (containerTab) {
                        var tab = containerTab.data("content");

                        var tabElement = $(containerTab).data(`tabs li[data-tab="${tab}"]`);

                        $('#tabs li').removeClass('is-active');
                        $(tabElement).addClass('is-active');

                        $('#tab-content div').removeClass('is-active');
                        $('div[data-content="' + tab + '"]').addClass('is-active');
                    }

                    element.parent().get(0).scrollIntoView(true);
                }
            } else {
                errors.push(response.Errors[key]);
            }
        });

        if (errors.length > 0) {
            var errorsHtml = "<li>" + errors.join("</li><li>") + "</li>";

            $('#settings-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#settings-form .validation-summary-errors').get(0).scrollIntoView(true);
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
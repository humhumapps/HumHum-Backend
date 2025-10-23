$(document).ready(function () {
    $("#new-button").on('click', function () {
        $('html').addClass('is-clipped');
        $('#add-product-addon-choice-dialog').addClass('is-active');
    });

    $("input[name='AddProductAddonChoiceViewModel.IsPaid']").change(function () {
        var isChecked = $(this).is(':checked');

        isPaidChanged(isChecked, "AddProductAddonChoiceViewModel");
    });

    $("input[name='EditProductAddonChoiceViewModel.IsPaid']").change(function () {
        var isChecked = $(this).is(':checked');

        isPaidChanged(isChecked, "EditProductAddonChoiceViewModel");
    });

    $(document).on("click", ".edit-product-addon-choice-button", function (e) {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);

        $("input[name='EditProductAddonChoiceViewModel.Id']").val(id);
        $("input[name='EditProductAddonChoiceViewModel.ArabicName']").val(dataDiv.data("arabic-name"));
        $("input[name='EditProductAddonChoiceViewModel.EnglishName']").val(dataDiv.data("english-name"));

        var isPaid = dataDiv.data("is-paid") === "True";

        $("input[name='EditProductAddonChoiceViewModel.IsPaid']").prop("checked", isPaid);
        $("input[name='EditProductAddonChoiceViewModel.Price']").val(dataDiv.data("price"));

        isPaidChanged(isPaid, "EditProductAddonChoiceViewModel");

        var activeByDefault = dataDiv.data("active-by-default") === "True";

        $("input[name='EditProductAddonChoiceViewModel.ActiveByDefault']").prop("checked", activeByDefault);

        $('html').addClass('is-clipped');
        $('#edit-product-addon-choice-dialog').addClass('is-active');
    });

    $(document).on("click", ".delete-product-addon-choice-button", function () {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);
        var englishName = dataDiv.data("english-name");
        var arabicName = dataDiv.data("arabic-name");

        $("#delete-product-addon-choice-dialog input[name='Id']").val(id);
        $("#deleted-product-addon-choice-name").text(englishName + " - " + arabicName);

        $('html').addClass("is-clipped");
        $('#delete-product-addon-choice-dialog').addClass("is-active");
    });
});

function isPaidChanged(isChecked, modelName) {
    if (isChecked === true) {
        $(`input[name='${modelName}.Price']`).closest(".field").removeClass("is-hidden");
    } else {
        $(`input[name='${modelName}.Price']`).closest(".field").addClass("is-hidden");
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
            var element = $('span[data-valmsg-for="AddProductAddonChoiceViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#add-product-addon-choice-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#add-product-addon-choice-form .validation-summary-errors').get(0).scrollIntoView(true);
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
            var element = $('span[data-valmsg-for="EditProductAddonChoiceViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#edit-product-addon-choice-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#edit-product-addon-choice-form .validation-summary-errors').get(0).scrollIntoView(true);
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
        if (message && message !== "") {
            $(span).removeClass("field-validation-valid");
            $(span).addClass("field-validation-no-valid");
        } else {
            $(span).removeClass("field-validation-no-valid");
            $(span).addClass("field-validation-valid");
        }
    }
}
$(document).ready(function () {
    $("#new-button").on('click', function () {
        $('html').addClass('is-clipped');
        $('#add-product-addon-dialog').addClass('is-active');
    });

    $("input[name='AddProductAddonViewModel.IsPaid']").change(function () {
        var isChecked = $(this).is(':checked');

        isPaidChanged(isChecked, "AddProductAddonViewModel");
    });

    $("input[name='EditProductAddonViewModel.IsPaid']").change(function () {
        var isChecked = $(this).is(':checked');

        isPaidChanged(isChecked, "EditProductAddonViewModel");
    });

    $("select[name='AddProductAddonViewModel.AddonType']").change(function () {
        addonTypeChanged(this.selectedIndex, "AddProductAddonViewModel");
    });

    $("select[name='EditProductAddonViewModel.AddonType']").change(function () {
        addonTypeChanged(this.selectedIndex, "EditProductAddonViewModel");
    });

    $(document).on("click", ".edit-product-addon-button", function (e) {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);

        $("input[name='EditProductAddonViewModel.Id']").val(id);
        $("input[name='EditProductAddonViewModel.ArabicName']").val(dataDiv.data("arabic-name"));
        $("input[name='EditProductAddonViewModel.EnglishName']").val(dataDiv.data("english-name"));

        var isRequired = dataDiv.data("is-required") === "True";

        $("input[name='EditProductAddonViewModel.IsRequired']").prop("checked", isRequired);

        var isPaid = dataDiv.data("is-paid") === "True";

        $("input[name='EditProductAddonViewModel.IsPaid']").prop("checked", isPaid);
        $("input[name='EditProductAddonViewModel.Price']").val(dataDiv.data("price"));

        isPaidChanged(isPaid, "EditProductAddonViewModel");

        var activeByDefault = dataDiv.data("active-by-default") === "True";

        $("input[name='EditProductAddonViewModel.ActiveByDefault']").prop("checked", activeByDefault);

        var addonType = dataDiv.data("addon-type");

        $("select[name='EditProductAddonViewModel.AddonType'] option[value='" + addonType + "']").attr('selected', true);

        addonTypeChanged($("select[name='EditProductAddonViewModel.AddonType']").get(0).selectedIndex, "EditProductAddonViewModel");

        $("input[name='EditProductAddonViewModel.NumericAddonMinimum']").val(dataDiv.data("numeric-addon-minimum"));
        $("input[name='EditProductAddonViewModel.NumericAddonMaximum']").val(dataDiv.data("numeric-addon-maximum"));

        $('html').addClass('is-clipped');
        $('#edit-product-addon-dialog').addClass('is-active');
    });

    $(document).on("click", ".delete-product-addon-button", function () {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);
        var englishName = dataDiv.data("english-name");
        var arabicName = dataDiv.data("arabic-name");

        $("#delete-product-addon-dialog input[name='Id']").val(id);
        $("#deleted-product-addon-name").text(englishName + " - " + arabicName);

        $('html').addClass("is-clipped");
        $('#delete-product-addon-dialog').addClass("is-active");
    });
});

function isPaidChanged(isChecked, modelName) {
    if (isChecked === true) {
        $(`input[name='${modelName}.Price']`).closest(".field").removeClass("is-hidden");
    } else {
        $(`input[name='${modelName}.Price']`).closest(".field").addClass("is-hidden");
    }
}

function addonTypeChanged(selectedIndex, modelName) {
    var singleChoiceAddonActivateByDefaultInput = $(`input[name='${modelName}.ActiveByDefault']`);
    var singleChoiceAddonActivateByDefaultField = singleChoiceAddonActivateByDefaultInput.closest(".field");

    var numericAddonMinimumField = $(`input[name='${modelName}.NumericAddonMinimum']`).closest(".field");
    var numericAddonMaximumField = $(`input[name='${modelName}.NumericAddonMaximum']`).closest(".field");

    switch (selectedIndex) {
        case 0:
            singleChoiceAddonActivateByDefaultField.removeClass("is-hidden");

            numericAddonMinimumField.addClass("is-hidden");
            numericAddonMaximumField.addClass("is-hidden");
            break;
        case 1:
            $(singleChoiceAddonActivateByDefaultInput).prop("checked", false);
            singleChoiceAddonActivateByDefaultField.addClass("is-hidden");

            numericAddonMinimumField.addClass("is-hidden");
            numericAddonMaximumField.addClass("is-hidden");
            break;
        case 2:
            $(singleChoiceAddonActivateByDefaultInput).prop("checked", false);
            singleChoiceAddonActivateByDefaultField.addClass("is-hidden");

            numericAddonMinimumField.removeClass("is-hidden");
            numericAddonMaximumField.removeClass("is-hidden");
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
            var element = $('span[data-valmsg-for="AddProductAddonViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#add-product-addon-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#add-product-addon-form .validation-summary-errors').get(0).scrollIntoView(true);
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
            var element = $('span[data-valmsg-for="EditProductAddonViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#edit-product-addon-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#edit-product-addon-form .validation-summary-errors').get(0).scrollIntoView(true);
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
$(document).ready(function () {
    $("#new-button").on('click', function () {
        $('html').addClass('is-clipped');
        $('#add-product-dialog').addClass('is-active');
    });

    $("select[name='AddProductViewModel.DiscountType']").change(function () {
        discountTypeChanged(this.selectedIndex, "AddProductViewModel");
    });

    $("select[name='EditProductViewModel.DiscountType']").change(function () {
        discountTypeChanged(this.selectedIndex, "EditProductViewModel");
    });

    $("select[name='AddProductViewModel.ScheduleType']").change(function () {
        workScheduleTypeChanged("AddProductViewModel");
    });

    $("select[name='EditProductViewModel.ScheduleType']").change(function () {
        workScheduleTypeChanged("EditProductViewModel");
    });

    $(document).on("click", ".edit-product-button", function (e) {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);

        $("input[name='EditProductViewModel.Id']").val(id);
        $("input[name='EditProductViewModel.ArabicName']").val(dataDiv.data("arabic-name"));
        $("input[name='EditProductViewModel.EnglishName']").val(dataDiv.data("english-name"));
        $("textarea[name='EditProductViewModel.ArabicDescription']").val(dataDiv.data("arabic-description"));
        $("textarea[name='EditProductViewModel.EnglishDescription']").val(dataDiv.data("english-description"));
        $("input[name='EditProductViewModel.Calories']").val(dataDiv.data("calories"));
        $("input[name='EditProductViewModel.Price']").val(dataDiv.data("price"));

        var discountType = dataDiv.data("discount-type");

        $("select[name='EditProductViewModel.DiscountType'] option[value='" + discountType + "']").attr('selected', true);

        discountTypeChanged($("select[name='EditProductViewModel.DiscountType']").get(0).selectedIndex, "EditProductViewModel");

        $("input[name='EditProductViewModel.DiscountAmount']").val(dataDiv.data("discount-amount"));
        $("input[name='EditProductViewModel.IsAvailable']").prop("checked", dataDiv.data("is-available") === "True");
        $("input[name='EditProductViewModel.Position']").val(dataDiv.data("position"));

        var productPhotoUrl = dataDiv.data("image");

        $("input[name='EditProductViewModel.ImageUrl']").val(productPhotoUrl);

        if (productPhotoUrl !== null && productPhotoUrl !== undefined && productPhotoUrl.length > 0) {
            $("#edit-product-form .edit-product-image").attr('src', productPhotoUrl);
        }

        var workSchedule = dataDiv.data("work-schedule");

        if (workSchedule !== undefined && workSchedule !== null) {
            $("select[name='EditProductViewModel.ScheduleType'] option")[workSchedule.ScheduleType + 1].selected = true;

            workScheduleTypeChanged("EditProductViewModel");

            $("input[name='EditProductViewModel.FirstShiftStart']").val(getDate(workSchedule.FirstShiftStart));
            $("input[name='EditProductViewModel.FirstShiftEnd']").val(getDate(workSchedule.FirstShiftEnd));
            $("input[name='EditProductViewModel.SecondShiftStart']").val(getDate(workSchedule.SecondShiftStart));
            $("input[name='EditProductViewModel.SecondShiftEnd']").val(getDate(workSchedule.SecondShiftEnd));
        } else {
            $("input[name='EditProductViewModel.FirstShiftStart']").val("");
            $("input[name='EditProductViewModel.FirstShiftEnd']").val("");
            $("input[name='EditProductViewModel.SecondShiftStart']").val("");
            $("input[name='EditProductViewModel.SecondShiftEnd']").val("");
        }

        $('html').addClass('is-clipped');
        $('#edit-product-dialog').addClass('is-active');
    });

    $(".add-product-image").click(function (e) {
        $("#add-product-image-input").click();
    });

    $("#add-product-image-input").change(function () {
        previewImage(this, ".add-product-image");
    });

    $(".edit-product-image").click(function (e) {
        $("#edit-product-image-input").click();
    });

    $("#edit-product-image-input").change(function () {
        previewImage(this, ".edit-product-image");
    });

    $(document).on("click", ".delete-product-button", function () {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);
        var englishName = dataDiv.data("english-name");
        var arabicName = dataDiv.data("arabic-name");

        $("#delete-product-dialog input[name='Id']").val(id);
        $("#deleted-product-name").text(englishName + " - " + arabicName);

        $('html').addClass("is-clipped");
        $('#delete-product-dialog').addClass("is-active");
    });
});

function discountTypeChanged(selectedIndex, modelName) {
    switch (selectedIndex) {
        case 0:
            $(`input[name='${modelName}.DiscountAmount']`).removeAttr("max");

            $(`input[name='${modelName}.DiscountAmount']`).val(0);
            $(`input[name='${modelName}.DiscountAmount']`).closest(".field").addClass("is-hidden");
            break;
        case 1:
            $(`input[name='${modelName}.DiscountAmount']`).removeAttr("max");

            $(`input[name='${modelName}.DiscountAmount']`).closest(".field").removeClass("is-hidden");
            break;
        case 2:
            $(`input[name='${modelName}.DiscountAmount']`).attr("max", 100);

            $(`input[name='${modelName}.DiscountAmount']`).closest(".field").removeClass("is-hidden");
            break;
    }
}

function getDate(dateValue) {
    if (dateValue === undefined || dateValue === null || dateValue.length < 1) {
        return null;
    }

    var formattedDate = moment.utc(dateValue).format('HH:mm');

    return formattedDate;
}

function workScheduleTypeChanged(viewModelName) {
    var workSchedule = $(`select[name='${viewModelName}.ScheduleType']`).get(0).selectedIndex;

    var firstShiftStartField = $(`input[name='${viewModelName}.FirstShiftStart']`).closest(".field");
    var firstShiftEndField = $(`input[name='${viewModelName}.FirstShiftEnd']`).closest(".field");
    var secondShiftStartField = $(`input[name='${viewModelName}.SecondShiftStart']`).closest(".field");
    var secondShiftEndField = $(`input[name='${viewModelName}.SecondShiftEnd']`).closest(".field");

    switch (workSchedule) {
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
            var element = $('span[data-valmsg-for="AddProductViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#add-product-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#add-product-form .validation-summary-errors').get(0).scrollIntoView(true);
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
            var element = $('span[data-valmsg-for="EditProductViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#edit-product-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#edit-product-form .validation-summary-errors').get(0).scrollIntoView(true);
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
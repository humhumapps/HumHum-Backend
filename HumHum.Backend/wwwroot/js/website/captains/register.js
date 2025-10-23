Dropzone.autoDiscover = false;

$(document).ready(function () {
    $(".profile-image").click(function (e) {
        $("#profile-image-input").click();
    });

    $("input[name='ViewModel.LicensePlateLetters']").on('keyup', function () {
        var separatedText = $(this).val().replace(/\s/g, "").split("").join(" ");
        $(this).val(separatedText);
    });

    $("select[name='ViewModel.VehicleBrandId']").change(function () {
        var selectedId = $(this).children(":selected").attr("id");

        if (selectedId === "other-vehicle-brand") {
            $("input[name='ViewModel.OtherVehicleBrandName']").closest(".field").removeClass("is-hidden");
        } else {
            $("input[name='ViewModel.OtherVehicleBrandName']").closest(".field").addClass("is-hidden");
        }

        vehicleBrandChanged($(this).val());
    });

    $("select[name='ViewModel.VehicleModelId']").change(function () {
        var selectedId = $(this).children(":selected").attr("id");

        if (selectedId === "other-vehicle-model") {
            $("input[name='ViewModel.OtherVehicleModelName']").closest(".field").removeClass("is-hidden");
        } else {
            $("input[name='ViewModel.OtherVehicleModelName']").closest(".field").addClass("is-hidden");
        }
    });

    $("#profile-image-input").change(function () {
        previewImage(this);
    });

    const dropzones = [];

    $(".captain-document-container").each(function (index, element) {
        var id = $(element).attr("id");

        var documentDropzone = new Dropzone(element, {
            url: "/Captains/Register",
            paramName: id,
            autoProcessQueue: false,
            uploadMultiple: true,
            maxFiles: 1,
            acceptedFiles: '.png, .jpg, .jpeg',
            addRemoveLinks: true,
            error: function (file, message, xhr) {
                alert('An error occurred please try again later');
                file.status = Dropzone.QUEUED;
            },
            success: function (files, response) {
                if (response.Result !== true) {
                    file.status = Dropzone.QUEUED;
                }
            }
        });

        dropzones.push(documentDropzone);
    });

    document.querySelector("button[type=submit]").addEventListener("click", function (e) {
        e.preventDefault();
        e.stopPropagation();

        var validator = $("form").validate();

        if (!validator.form()) {
            var errors = validator.numberOfInvalids();
            if (errors) {
                validator.errorList[0].element.scrollIntoView(true);
            }

            return;
        }

        onBegin();

        let form = new FormData($('form')[0])

        dropzones.forEach(dropzone => {
            var paramName = dropzone.options.paramName;

            dropzone.files.forEach((file, i) => {
                form.append(paramName, file);
            });
        });

        $.ajax({
            url: "/Captains/Register",
            method: "POST",
            enctype: "multipart/form-data",
            data: form,
            processData: false,
            contentType: false,
            success: function (response) {
                onSuccess(response);
            },
            error: function (response) {
                onFailure(response);
            },
            complete: function (xhr, status) {
                onComplete();
            }
        });
    });

    $("input[type='checkbox']").change(function () {
        if ($(this).is(":checked")) {
            $("#register-button").prop("disabled", false);
        } else {
            $("#register-button").prop("disabled", true);
        }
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
        grecaptcha.reset();

        var errors = [];

        var scrolledToFirstElement = false;

        Object.keys(response.Errors).forEach(function (key) {
            var element = $('span[data-valmsg-for="ViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#register-captain-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#register-captain-form .validation-summary-errors').get(0).scrollIntoView(true);
            }
        }
    }
}

function vehicleBrandChanged(brandId) {
    $("select[name='ViewModel.VehicleModelId'] option:first-child").prop('selected', 'selected').change();

    $("select[name='ViewModel.VehicleModelId'] option:not(:first-child):not(:last-child)").remove();
    $("input[name='ViewModel.OtherVehicleModelName']").closest(".field").addClass("is-hidden");

    if (brandId === null || brandId === undefined || brandId.length < 1) {
        return;
    }

    var vehicleBrandModels = null;

    for (var i = 0; i < vehiclesBrands.length; i++) {
        var vehicleBrand = vehiclesBrands[i];

        if (vehicleBrand.Id == brandId) {
            vehicleBrandModels = vehicleBrand.Models;
            break;
        }
    }

    if (vehicleBrandModels === null) {
        return;
    }

    var vehicleModelSelect = $("select[name='ViewModel.VehicleModelId']");

    for (var i = 0; i < vehicleBrandModels.length; i++) {
        var vehicleModel = vehicleBrandModels[i];

        var vehicleModelOption = new Option(vehicleModel.Name, vehicleModel.Id, false, false);

        vehicleModelSelect.get(0).options.add(vehicleModelOption, i + 1);
    }
}

function onFailure(response) {
    window.location.reload();
}

function onComplete() {
    $(this).find(":input").prop("disabled", false);
    $(".button[type='submit']").removeClass("is-loading");
}

function previewImage(uploader) {
    if (uploader.files && uploader.files[0]) {
        $('.profile-image').attr('src',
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
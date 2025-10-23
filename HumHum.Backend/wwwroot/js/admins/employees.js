$(document).ready(function () {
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

    $("#new-button").on('click', function () {
        $('html').addClass('is-clipped');
        $('#add-employee-dialog').addClass('is-active');
    });

    $(document).on('change', '.switch input', function (e) {
        var permission = $(this).data("permission");

        var isChecked = $(this).is(":checked");

        $(`input[data-permission-element='${permission}']`).each(function (index, element) {
            if (!isChecked) {
                $(element).prop("checked", false);
            }

            element.disabled = !isChecked;
        });
    });

    $(document).on("click", ".edit-employee-button", function (e) {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);

        $("input[name='EditEmployeeViewModel.Id']").val(id);
        $("input[name='EditEmployeeViewModel.Username']").val(dataDiv.data("username"));
        $("input[name='EditEmployeeViewModel.Name']").val(dataDiv.data("name"));
        $("input[name='EditEmployeeViewModel.MobileNumber']").val(dataDiv.data("mobile-number"));
        $("input[name='EditEmployeeViewModel.Email']").val(dataDiv.data("email"));

        var employeePhotoUrl = dataDiv.data("profile-photo-url");

        $("input[name='EditEmployeeViewModel.ProfilePhotoUrl']").val(employeePhotoUrl);

        if (employeePhotoUrl !== null && employeePhotoUrl !== undefined && employeePhotoUrl.length > 0) {
            $("#edit-employee-form .edit-employee-profile-photo").attr('src', employeePhotoUrl);
        }

        var permissions = dataDiv.data("permissions");

        $.each(permissions, function (index, element) {
            switch (element.Code) {
                case "captains_permission":
                    setPermissionValue("edit-captains-permission", element);
                    break;
                case "captains_transactions_permission":
                    setPermissionValue("edit-captains-transactions-permission", element);
                    break;
                case "clients_permission":
                    setPermissionValue("edit-clients-permission", element);
                    break;
                case "clients_transactions_permission":
                    setPermissionValue("edit-clients-transactions-permission", element);
                    break;
                case "stores_permission":
                    setPermissionValue("edit-stores-permission", element);
                    break;
                case "branches_permission":
                    setPermissionValue("edit-branches-permission", element);
                    break;
                case "stores_transactions_permission":
                    setPermissionValue("edit-stores-transactions-permission", element);
                    break;
                case "orders_permission":
                    setPermissionValue("edit-orders-permission", element);
                    break;
                case "captains_technical_support_permission":
                    setPermissionValue("edit-captains-technical-support-permission", element);
                    break;
                case "clients_technical_support_permission":
                    setPermissionValue("edit-clients-technical-support-permission", element);
                    break;
            }
        });

        $('html').addClass('is-clipped');
        $('#edit-employee-dialog').addClass('is-active');
    });

    $(".add-employee-profile-photo").click(function (e) {
        $("#add-employee-profile-photo-input").click();
    });

    $("#add-employee-profile-photo-input").change(function () {
        previewImage(this, ".add-employee-profile-photo");
    });

    $(".edit-employee-profile-photo").click(function (e) {
        $("#edit-employee-profile-photo-input").click();
    });

    $("#edit-employee-profile-photo-input").change(function () {
        previewImage(this, ".edit-employee-profile-photo");
    });

    $(document).on("click", ".delete-employee-button", function () {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);
        var name = dataDiv.data("name");

        $("#delete-employee-dialog input[name='Id']").val(id);
        $("#deleted-employee-name").text(name);

        $('html').addClass("is-clipped");
        $('#delete-employee-dialog').addClass("is-active");
    });
});

function setPermissionValue(permissionId, permissionValue) {
    var switchElement = $(`input[data-permission='${permissionId}']`)

    switchElement.prop("checked", permissionValue.IsEnabled);

    $(`input[data-permission-element='${permissionId}']`).each(function (index, element) {
        var isChecked;

        switch (index) {
            case 0:
                isChecked = permissionValue.ReadAccess;
                break;
            case 1:
                isChecked = permissionValue.WriteAccess;
                break;
            case 2:
                isChecked = permissionValue.DeleteAccess;
                break;
            default:
                isChecked = false;
        }

        $(element).prop("checked", isChecked);

        element.disabled = !permissionValue.IsEnabled;
    });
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

    /*    var inputs = form.find("input");
    
        inputs.each(function () { $(this).removeClass("input-validation-error"); });
    
        validator.resetForm();*/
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
            var element = $('span[data-valmsg-for="AddEmployeeViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#add-employee-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#add-employee-form .validation-summary-errors').get(0).scrollIntoView(true);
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
            var element = $('span[data-valmsg-for="EditEmployeeViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#edit-employee-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#edit-employee-form .validation-summary-errors').get(0).scrollIntoView(true);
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
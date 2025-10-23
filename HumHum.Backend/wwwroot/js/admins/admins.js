$(document).ready(function () {
    $("#new-button").on('click', function () {
        $('html').addClass('is-clipped');
        $('#add-admin-dialog').addClass('is-active');
    });

    $(document).on('change', "select[name='AddAdminViewModel.AccountType']", function (e) {
        var isEnabled = this.selectedIndex !== 0;

        $("#add-admin-dialog label.switch input[type='checkbox']").each(function (index, element) {
            if (!isEnabled) {
                $(element).prop("checked", false);
            }

            element.disabled = !isEnabled;

            var permission = $(element).data("permission");

            $(`input[data-permission-element='${permission}']`).each(function (index, checkBoxElement) {
                if (!isEnabled) {
                    $(checkBoxElement).prop("checked", false);
                }

                checkBoxElement.disabled = !isEnabled;
            });
        });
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

    $(document).on("click", ".edit-admin-button", function (e) {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);

        $("input[name='EditAdminViewModel.Id']").val(id);
        $("input[name='EditAdminViewModel.Name']").val(dataDiv.data("name"));
        $("input[name='EditAdminViewModel.MobileNumber']").val(dataDiv.data("mobile-number"));
        $("input[name='EditAdminViewModel.Email']").val(dataDiv.data("email"));

        var adminPhotoUrl = dataDiv.data("profile-photo-url");

        $("input[name='EditAdminViewModel.ProfilePhotoUrl']").val(adminPhotoUrl);

        if (adminPhotoUrl !== null && adminPhotoUrl !== undefined && adminPhotoUrl.length > 0) {
            $("#edit-admin-form .edit-admin-profile-photo").attr('src', adminPhotoUrl);
        }

        var accountType = dataDiv.data("account-type");

        $("select[name='EditAdminViewModel.AccountType'] option[value='" + accountType + "']").attr('selected', true);

        var permissions = dataDiv.data("permissions");

        $.each(permissions, function (index, element) {
            switch (element.Code) {
                case "captains_permission":
                    setPermissionValue("edit-captains-permission", element);
                    break;
                case "captains_transactions_permission":
                    setPermissionValue("edit-captains-transactions-permission", element);
                    break;
                case "captains_documents_categories_permission":
                    setPermissionValue("edit-captains-documents-categories-permission", element);
                    break;
                case "cities_permission":
                    setPermissionValue("edit-cities-permission", element);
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
                case "stores_categories_permission":
                    setPermissionValue("edit-stores-categories-permission", element);
                    break;
                case "stores_products_permission":
                    setPermissionValue("edit-stores-products-permission", element);
                    break;
                case "branches_permission":
                    setPermissionValue("edit-branches-permission", element);
                    break;
                case "stores_transactions_permission":
                    setPermissionValue("edit-stores-transactions-permission", element);
                    break;
                case "stores_taxes_permission":
                    setPermissionValue("edit-stores-taxes-permission", element);
                    break;
                case "work_schedules_permission":
                    setPermissionValue("edit-work-schedules-permission", element);
                    break;
                case "offers_permission":
                    setPermissionValue("edit-offers-permission", element);
                    break;
                case "coupons_permission":
                    setPermissionValue("edit-coupons-permission", element);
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
                case "employees_technical_support_permission":
                    setPermissionValue("edit-employees-technical-support-permission", element);
                    break;
                case "employees_permission":
                    setPermissionValue("edit-employees-permission", element);
                    break;
                case "operations_permission":
                    setPermissionValue("edit-operations-permission", element);
                    break;
                case "advertisements_permission":
                    setPermissionValue("edit-advertisements-permission", element);
                    break;
                case "notifications_permission":
                    setPermissionValue("edit-notifications-permission", element);
                    break;
                case "reports_permission":
                    setPermissionValue("edit-reports-permission", element);
                    break;
                case "api_keys_permission":
                    setPermissionValue("edit-api-keys-permission", element);
                    break;
                case "settings_permission":
                    setPermissionValue("edit-settings-permission", element);
                    break;
                case "companies_permission":
                    setPermissionValue("edit-companies-permission", element);
                    break;
                case "companies_transactions_permission":
                    setPermissionValue("edit-companies-transactions-permission", element);
                    break;
                case "vehicles_brands_permission":
                    setPermissionValue("edit-vehicles-brands-permission", element);
                    break;
            }
        });

        $('html').addClass('is-clipped');
        $('#edit-admin-dialog').addClass('is-active');
    });

    setEditAdminPermissions();

    $(document).on('change', "select[name='EditAdminViewModel.AccountType']", setEditAdminPermissions);

    $(".add-admin-profile-photo").click(function (e) {
        $("#add-admin-profile-photo-input").click();
    });

    $("#add-admin-profile-photo-input").change(function () {
        previewImage(this, ".add-admin-profile-photo");
    });

    $(".edit-admin-profile-photo").click(function (e) {
        $("#edit-admin-profile-photo-input").click();
    });

    $("#edit-admin-profile-photo-input").change(function () {
        previewImage(this, ".edit-admin-profile-photo");
    });

    $(document).on("click", ".delete-admin-button", function () {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);
        var name = dataDiv.data("name");

        $("#delete-admin-dialog input[name='Id']").val(id);
        $("#deleted-admin-name").text(name);

        $('html').addClass("is-clipped");
        $('#delete-admin-dialog').addClass("is-active");
    });
});

function setEditAdminPermissions() {
    var isEnabled = this.selectedIndex !== 0;

    $("#edit-admin-dialog label.switch input[type='checkbox']").each(function (index, element) {
        if (!isEnabled) {
            $(element).prop("checked", false);
        }

        element.disabled = !isEnabled;
    });
}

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
                isChecked = permissionValue.AddAccess;
                break;
            case 2:
                isChecked = permissionValue.WriteAccess;
                break;
            case 3:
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
            var element = $('span[data-valmsg-for="AddAdminViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#add-admin-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#add-admin-form .validation-summary-errors').get(0).scrollIntoView(true);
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
            var element = $('span[data-valmsg-for="EditAdminViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#edit-admin-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#edit-admin-form .validation-summary-errors').get(0).scrollIntoView(true);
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
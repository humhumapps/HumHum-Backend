$(document).ready(function () {
    $("#new-button").on('click', function () {
        $('html').addClass('is-clipped');
        $('#add-company-dialog').addClass('is-active');
    });

    $("select[name='AddCompanyViewModel.AccountType']").change(function () {
        companyAccountTypeChanged("AddCompanyViewModel");
    });

    companyAccountTypeChanged("AddCompanyViewModel");

    $("select[name='AddCompanyViewModel.CommissionPerOrderType']").change(function () {
        commissionTypeChange("AddCompanyViewModel");
    });

    commissionTypeChange("AddCompanyViewModel");

    $("select[name='EditCompanyViewModel.AccountType']").change(function () {
        companyAccountTypeChanged("EditCompanyViewModel");
    });

    $("select[name='EditCompanyViewModel.CommissionPerOrderType']").change(function () {
        commissionTypeChange("EditCompanyViewModel");
    });

    $(document).on("click", ".show-company-button", function (e) {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);
        var company = dataDiv.data("company");

        $("input[name='ShowCompanyViewModel.Id']").val(id);
        $("input[name='ShowCompanyViewModel.Name']").val(company.Name);
        $("input[name='ShowCompanyViewModel.ManagerName']").val(company.ManagerName);
        $("input[name='ShowCompanyViewModel.ManagerMobileNumber']").val(company.ManagerMobileNumber);
        $("input[name='ShowCompanyViewModel.ManagerEmail']").val(company.ManagerEmail);
        $("input[name='ShowCompanyViewModel.CompanyIban']").val(company.CompanyIban);

        $("select[name='ShowCompanyViewModel.AccountType']").get(0).selectedIndex = company.AccountType;

        companyAccountTypeChanged("ShowCompanyViewModel");

        if (company.CommissionPerOrderType !== undefined && company.CommissionPerOrderType !== null) {
            $("select[name='ShowCompanyViewModel.CommissionPerOrderType']").get(0).selectedIndex = company.CommissionPerOrderType;
        }

        if (company.CommissionPerOrder !== undefined && company.CommissionPerOrder !== null) {
            $("input[name='ShowCompanyViewModel.CommissionPerOrder']").val(company.CommissionPerOrder);
        }

        commissionTypeChange("ShowCompanyViewModel");

        $("input[name='ShowCompanyViewModel.CommissionPerOrderType']").val(company.CommissionPerOrderType);

        $("input[name='ShowCompanyViewModel.AutomaticCaptainsPayouts']").prop("checked", company.AutomaticCaptainsPayouts);

        $('html').addClass('is-clipped');
        $('#show-company-dialog').addClass('is-active');
    });

    $(document).on("click", ".edit-company-button", function (e) {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);
        var company = dataDiv.data("company");

        $("input[name='EditCompanyViewModel.Id']").val(id);
        $("input[name='EditCompanyViewModel.Name']").val(company.Name);
        $("input[name='EditCompanyViewModel.ManagerName']").val(company.ManagerName);
        $("input[name='EditCompanyViewModel.ManagerMobileNumber']").val(company.ManagerMobileNumber);
        $("input[name='EditCompanyViewModel.ManagerEmail']").val(company.ManagerEmail);
        $("input[name='EditCompanyViewModel.CompanyIban']").val(company.CompanyIban);

        $("select[name='EditCompanyViewModel.AccountType']").get(0).selectedIndex = company.AccountType;

        companyAccountTypeChanged("EditCompanyViewModel");

        if (company.CommissionPerOrderType !== undefined && company.CommissionPerOrderType !== null) {
            $("select[name='EditCompanyViewModel.CommissionPerOrderType']").get(0).selectedIndex = company.CommissionPerOrderType;
        }

        if (company.CommissionPerOrder !== undefined && company.CommissionPerOrder !== null) {
            $("input[name='EditCompanyViewModel.CommissionPerOrder']").val(company.CommissionPerOrder);
        }

        commissionTypeChange("EditCompanyViewModel");

        $("input[name='EditCompanyViewModel.CommissionPerOrderType']").val(company.CommissionPerOrderType);

        $("input[name='EditCompanyViewModel.AutomaticCaptainsPayouts']").prop("checked", company.AutomaticCaptainsPayouts);

        $('html').addClass('is-clipped');
        $('#edit-company-dialog').addClass('is-active');
    });

    $(document).on("click", ".delete-company-button", function () {
        var id = $(this).data("id");
        var dataDiv = $("#" + id);
        var company = dataDiv.data("company");

        $("#delete-company-dialog input[name='Id']").val(id);
        $("#deleted-company-name").text(company.Name);

        $('html').addClass("is-clipped");
        $('#delete-company-dialog').addClass("is-active");
    });
});

function companyAccountTypeChanged(viewModelName) {
    var selectedIndex = $(`select[name='${viewModelName}.AccountType']`).get(0).selectedIndex;

    var commissionFieldElement = $(`input[name='${viewModelName}.CommissionPerOrder']`).closest(".field");
    var commissionLabelElement = commissionFieldElement.prev("label.label");
    var automaticCaptainsPayouts = $(`input[name='${viewModelName}.AutomaticCaptainsPayouts']`).closest(".field");

    if (selectedIndex === 0) {
        commissionFieldElement.removeClass("is-hidden");
        commissionLabelElement.removeClass("is-hidden");
        automaticCaptainsPayouts.removeClass("is-hidden");
    } else {
        commissionFieldElement.addClass("is-hidden");
        commissionLabelElement.addClass("is-hidden");
        automaticCaptainsPayouts.addClass("is-hidden");
    }
}

function commissionTypeChange(viewModelName) {
    var selectedIndex = $(`select[name='${viewModelName}.CommissionPerOrderType']`).get(0).selectedIndex;

    if (selectedIndex !== 1) {
        $(`input[name='${viewModelName}.CommissionPerOrder']`).removeAttr("max");
    } else {
        $(`input[name='${viewModelName}.CommissionPerOrder']`).attr("max", 100);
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
            var element = $('span[data-valmsg-for="AddCompanyViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#add-company-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#add-company-form .validation-summary-errors').get(0).scrollIntoView(true);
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
            var element = $('span[data-valmsg-for="EditCompanyViewModel.' + key + '"],span[data-valmsg-for="' + key + '"]');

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

            $('#edit-company-form .validation-summary-errors').html(errorsHtml);

            if (!scrolledToFirstElement) {
                $('#edit-company-form .validation-summary-errors').get(0).scrollIntoView(true);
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
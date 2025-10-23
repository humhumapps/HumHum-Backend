$(document).ready(function () {
    $(document).on('change', 'input.products-category', function (e) {
        var categoryId = $(this).data("category-id");
        var isChecked = $(this).is(":checked");

        changeProductsStatus(categoryId, isChecked);
    });

    $(document).on("click", "#save-button", function (e) {
        $(document).find(":input").prop("disabled", true);

        $(this).prop("disabled", true);
        $(this).addClass("is-loading");

        var branchProductsCategories = [];

        $('input.products-category').each(function (index, categoryElement) {
            var categoryId = $(categoryElement).data("category-id");
            var isCategoryChecked = $(categoryElement).is(":checked");

            var branchProducts = [];

            $(`input.product[data-category-id='${categoryId}']`).each(function (index, productElement) {
                var productId = $(productElement).data("product-id");
                var isProductChecked = $(productElement).is(":checked");

                var product = {
                    Id: productId,
                    IsAvailable: isProductChecked
                };

                branchProducts.push(product);
            });

            var branchProductCategory = {
                Id: categoryId,
                Products: branchProducts,
                IsAvailable: isCategoryChecked
            };

            branchProductsCategories.push(branchProductCategory);
        });

        var model = {
            BranchId: branchId,
            BranchProducts: branchProductsCategories
        };

        $.ajax({
            method: "POST",
            contentType: "application/json; charset=utf-8",
            dataType: "json",
            url: "/Admins/Stores/ProductsStatus",
            headers: {
                RequestVerificationToken: $("#RequestVerificationToken").val()
            },
            data: JSON.stringify(model)
        }).done(function (response) {
            if (response === undefined || response === null) {
                var errors = [generalErrorMessage];

                addErrors(errors);

                return;
            }

            if (response.Error === false) {
                window.location.reload();
            } else {
                addErrors(response.Errors);
            }
        }).fail(function () {
            var errors = [generalErrorMessage];

            addErrors(errors);
        }).always(function () {
            $(document).find(":input").prop("disabled", false);

            $("#save-button").prop("disabled", true);
            $("#save-button").removeClass("is-loading");
        })
    });
});

function changeProductsStatus(categoryId, status) {
    $(`input.product[data-category-id='${categoryId}']`).each(function (index, element) {
        element.disabled = status;

        $(element).prop("checked", status);
    });
}

function addErrors(errors) {
    if (errors.length > 0) {
        var errorsHtml = "<li>" + errors.join("</li><li>") + "</li>";

        $('.validation-summary-errors').html(errorsHtml);

        $('.validation-summary-errors').get(0).scrollIntoView(true);
    }
}
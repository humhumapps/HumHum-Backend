using HumHum.Backend.DataModels;
using MongoDB.Bson;
using Polly;
using Polly.Extensions.Http;
using Polly.Timeout;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;

namespace HumHum.Backend.Misc
{
    public class GrubtechUtilities
    {
        public static List<StoreProducts> GetStoreProducts(GrubtechBranchProducts grubtechBranchProducts, DayOfWeek dayOfWeek)
        {
            List<StoreProducts> storeProducts = grubtechBranchProducts?.Categories?.Select((category) =>
            {
                StoreProducts storeProductCategory = new StoreProducts()
                {
                    Id = category.Id,
                    CategoryArabicName = category.ArabicName,
                    CategoryEnglishName = category.EnglishName,
                    Position = category.Position,
                    IsAvailable = false
                };

                storeProductCategory.Products = category.Products?.Select(p =>
                {
                    Product storeProduct = ConvertProduct(p, category.WorkSchedule, dayOfWeek);

                    if (p.IsAvailable)
                    {
                        storeProductCategory.IsAvailable = true;
                    }

                    return storeProduct;
                })?.ToList() ?? new List<Product>();

                return storeProductCategory;
            })?.ToList() ?? new List<StoreProducts>();

            return storeProducts;
        }

        public static Product ConvertProduct(GrubtechBranchProduct product, WorkSchedule workSchedule, DayOfWeek dayOfWeek)
        {
            return new Product()
            {
                Id = product.Id,
                ArabicName = product.ArabicName,
                EnglishName = product.EnglishName,
                ArabicDescription = product.ArabicDescription,
                EnglishDescription = product.EnglishDescription,
                Price = product.Price,
                Discount = null,
                Addons = product.Addons?.Select(ConvertProductAddon)?.Where(pa => pa != null)?.ToList() ?? new List<ProductAddon>(0),
                IsAvailable = product.IsAvailable,
                Position = product.Position,
                Image = product.ImageUrl,
                WorkSchedule = workSchedule.GetDayOfWeekSchedule(dayOfWeek),
                ExternalId = product.ItemId
            };
        }

        public static ProductAddon ConvertProductAddon(GrubtechBranchProductAddon addon)
        {
            ProductAddonType addonType = addon.GetProductAddonType();

            bool isAvailable = addon.IsAvailable(addonType);

            if (!isAvailable)
            {
                return null;
            }

            return new ProductAddon()
            {
                Id = addon.Id,
                ArabicName = addon.GetArabicName(addonType),
                EnglishName = addon.GetEnglishName(addonType),
                AddonType = addonType,
                Choices = ConvertProductAddonChoices(addonType, addon.ProductAddonChoices),
                NumericAddonMinimum = addon.MinPermitted ?? 0,
                NumericAddonMaximum = addon.MaxPermitted ?? 0,
                IsRequired = addon.MinPermitted > 0,
                IsPaid = addon.ProductAddonChoices?.FirstOrDefault()?.Price > 0M,
                Price = addon.ProductAddonChoices?.FirstOrDefault()?.Price ?? 0M,
                ActiveByDefault = false,
                ExternalId = addonType == ProductAddonType.SingleChoice || addonType == ProductAddonType.Numeric ? addon.ProductAddonChoices.FirstOrDefault()?.ItemId : null,
            };
        }

        public static List<ProductAddonChoice> ConvertProductAddonChoices(ProductAddonType addonType, List<GrubtechBranchProductAddonChoice> productAddonChoices)
        {
            List<ProductAddonChoice> addonChoices;

            switch (addonType)
            {
                case ProductAddonType.SingleMultipleChoice:
                case ProductAddonType.MultipleChoices:
                    addonChoices = productAddonChoices.Where(pa => pa.IsAvailable).Select((c) => new ProductAddonChoice()
                    {
                        Id = c.Id,
                        ArabicName = c.ArabicName,
                        EnglishName = c.EnglishName,
                        IsPaid = c.Price > 0M,
                        Price = c.Price,
                        ActiveByDefault = false,
                        ExternalId = c.ItemId
                    }).ToList();
                    break;
                default:
                    addonChoices = new List<ProductAddonChoice>();
                    break;
            }

            return addonChoices;
        }

        public static Product GetStoreProduct(GrubtechBranchProducts branchProducts, ObjectId productId, DayOfWeek dayOfWeek)
        {
            for (int i = 0; i < branchProducts?.Categories?.Count; i++)
            {
                GrubtechBranchProductCategory grubtechCategory = branchProducts.Categories[i];

                for (int k = 0; k < grubtechCategory?.Products?.Count; k++)
                {
                    GrubtechBranchProduct product = grubtechCategory.Products[k];

                    if (product.Id == productId)
                    {
                        Product storeProduct = ConvertProduct(product, grubtechCategory.WorkSchedule, dayOfWeek);

                        return storeProduct;
                    }
                }
            }

            return null;
        }

        public static IAsyncPolicy<HttpResponseMessage> GetApiRetryPolicy()
        {
            return HttpPolicyExtensions
                .HandleTransientHttpError()
                .OrResult(msg => msg.StatusCode == HttpStatusCode.NotFound)
                .Or<TimeoutRejectedException>()
                .WaitAndRetryAsync(5, retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));
        }
    }
}

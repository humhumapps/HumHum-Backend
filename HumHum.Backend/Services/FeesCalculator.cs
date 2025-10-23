using HumHum.Backend.ApiModels.Clients.Orders;
using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.ViewModels.Admins;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Services
{
    public class FeesCalculator : IFeesCalculator
    {
        private readonly IRedisStorageRepository settingsRepository;
        private readonly ILogger<FeesCalculator> logger;

        public FeesCalculator(IRedisStorageRepository settingsRepository, ILogger<FeesCalculator> logger)
        {
            this.settingsRepository = settingsRepository;
            this.logger = logger;
        }

        public Order AddProductToCart(Order order, Product product, AddToCartModel model)
        {
            CartProduct cartProduct = new CartProduct()
            {
                Id = ObjectId.GenerateNewId(),
                ProductId = product.Id,
                ArabicName = product.ArabicName,
                EnglishName = product.EnglishName,
                ArabicDescription = product.ArabicDescription,
                EnglishDescription = product.EnglishDescription,
                Calories = product.Calories,
                Price = product.Price,
                Discount = product.Discount,
                Addons = new List<CartProductAddon>(),
                Image = product.Image,
                WorkSchedule = product.WorkSchedule,
                Count = model.Count,
                Note = model.Note,
                ExternalId = product.ExternalId
            };

            decimal totalAddonsPrice = 0;

            for (int i = 0; i < model.Addons.Count; i++)
            {
                CartProductAddonModel cpa = model.Addons[i];
                ProductAddon pa = product.Addons?.FirstOrDefault(pa => pa.Id == cpa.Id);

                CartProductAddon addon = new CartProductAddon(pa, cpa);
                addon.TotalAmount = 0;

                addon.Choices = pa.Choices?.Select(ac =>
                {
                    CartProductAddonChoice choice = new CartProductAddonChoice()
                    {
                        Id = ac.Id,
                        ArabicName = ac.ArabicName,
                        EnglishName = ac.EnglishName,
                        IsSelected = cpa.Choices.FirstOrDefault(cac => cac.Id == ac.Id)?.IsSelected ?? false,
                        IsPaid = ac.IsPaid,
                        Price = ac.Price,
                        ActiveByDefault = ac.ActiveByDefault,
                        ExternalId = ac.ExternalId
                    };

                    if (choice.IsSelected && choice.IsPaid)
                    {
                        addon.TotalAmount += choice.Price;
                    }

                    return choice;
                })?.ToList();

                if (!cpa.IsSelected)
                {
                    cartProduct.Addons.Add(addon);

                    continue;
                }

                if (pa.IsPaid)
                {
                    addon.TotalAmount += pa.Price * cpa.Count;
                }

                totalAddonsPrice += addon.TotalAmount;

                cartProduct.Addons.Add(addon);
            }

            cartProduct.ItemTotalPrice = product.Price + totalAddonsPrice;

            cartProduct.TotalPrice = cartProduct.ItemTotalPrice * cartProduct.Count;

            if (product.Discount != null &&
                product.Discount!.DiscountType != DiscountType.NoDiscount)
            {
                decimal discountAmount = product.Discount.DiscountType == DiscountType.Value
                        ? product.Discount.Amount :
                    Math.Round(product.Discount.Amount * product.Price / 100M, 2, MidpointRounding.AwayFromZero);

                cartProduct.TotalDiscount = discountAmount * cartProduct.Count;
            }
            else
            {
                cartProduct.TotalDiscount = 0;
            }

            cartProduct.NetAmount = cartProduct.TotalPrice - cartProduct.TotalDiscount;

            order.Cart.Add(cartProduct);

            order.ProductsPrice = order.Cart.Sum(cp => cp.NetAmount);

            decimal couponValue = order.Coupon?.IsCashback == false ? order.Coupon.TotalValue : 0M;

            decimal offer;

            if (order.Offer != null)
            {
                order = UpdateOffer(order);
                offer = order.Offer.TotalValue;
            }
            else
            {
                offer = 0M;
            }

            decimal wallet = order.Wallet ?? 0M;

            decimal netAmount = Math.Round(order.ProductsPrice + order.DeliveryPrice - couponValue - offer - wallet, 2, MidpointRounding.AwayFromZero);

            order.NetAmount = netAmount;

            return order;
        }

        public Order UpdateCart(Order order, Product product, UpdateCartModel model)
        {
            ObjectId productCartId = new ObjectId(model.CartProductId);

            CartProduct cartProduct = order.Cart.First(p => p.Id == productCartId);

            cartProduct.Count = model.Count;
            cartProduct.Addons = new List<CartProductAddon>();
            cartProduct.Note = model.Note;

            decimal totalAddonsPrice = 0;

            for (int i = 0; i < model.Addons.Count; i++)
            {
                CartProductAddonModel cpa = model.Addons[i];
                ProductAddon pa = product.Addons?.FirstOrDefault(pa => pa.Id == cpa.Id);

                CartProductAddon addon = new CartProductAddon(pa, cpa);
                addon.TotalAmount = 0;

                addon.Choices = pa.Choices?.Select(ac =>
                {
                    CartProductAddonChoice choice = new CartProductAddonChoice()
                    {
                        Id = ac.Id,
                        ArabicName = ac.ArabicName,
                        EnglishName = ac.EnglishName,
                        IsSelected = cpa.Choices.FirstOrDefault(cac => cac.Id == ac.Id)?.IsSelected ?? false,
                        IsPaid = ac.IsPaid,
                        Price = ac.Price,
                        ActiveByDefault = ac.ActiveByDefault,
                        ExternalId = ac.ExternalId
                    };

                    if (choice.IsSelected && choice.IsPaid)
                    {
                        addon.TotalAmount += choice.Price;
                    }

                    return choice;
                })?.ToList();

                if (!cpa.IsSelected)
                {
                    cartProduct.Addons.Add(addon);

                    continue;
                }

                if (pa.IsPaid)
                {
                    addon.TotalAmount += pa.Price * cpa.Count;
                }

                totalAddonsPrice += addon.TotalAmount;

                cartProduct.Addons.Add(addon);
            }

            cartProduct.ItemTotalPrice = product.Price + totalAddonsPrice;

            cartProduct.TotalPrice = cartProduct.ItemTotalPrice * cartProduct.Count;

            if (product.Discount != null &&
                product.Discount!.DiscountType != DiscountType.NoDiscount)
            {
                decimal discountAmount = product.Discount.DiscountType == DiscountType.Value
                        ? product.Discount.Amount :
                    Math.Round(product.Discount.Amount * product.Price / 100M, 2, MidpointRounding.AwayFromZero);

                cartProduct.TotalDiscount = discountAmount * cartProduct.Count;
            }
            else
            {
                cartProduct.TotalDiscount = 0;
            }

            cartProduct.NetAmount = cartProduct.TotalPrice - cartProduct.TotalDiscount;

            int currentProductIndex = order.Cart.FindIndex(p => p.Id == productCartId);

            order.Cart[currentProductIndex] = cartProduct;

            order.ProductsPrice = order.Cart.Sum(cp => cp.NetAmount);

            decimal couponValue = order.Coupon?.IsCashback == false ? order.Coupon.TotalValue : 0M;

            decimal offer;

            if (order.Offer != null)
            {
                order = UpdateOffer(order);
                offer = order.Offer.TotalValue;
            }
            else
            {
                offer = 0M;
            }

            decimal wallet = order.Wallet ?? 0M;

            decimal netAmount = Math.Round(order.ProductsPrice + order.DeliveryPrice - couponValue - offer - wallet, 2, MidpointRounding.AwayFromZero);

            decimal captainNetAmount = Math.Round(order.ProductsPrice + order.CaptainDeliveryPrice - couponValue - offer - wallet, 2, MidpointRounding.AwayFromZero);

            order.NetAmount = netAmount;

            return order;
        }

        public Order DeleteFromCart(Order order, Product product, DeleteFromCartModel model)
        {
            ObjectId productCartId = new ObjectId(model.CartProductId);

            int currentProductIndex = order.Cart.FindIndex(p => p.Id == productCartId);

            order.Cart.RemoveAt(currentProductIndex);

            order.ProductsPrice = order.Cart.Sum(cp => cp.NetAmount);

            decimal couponValue = order.Coupon?.IsCashback == false ? order.Coupon.TotalValue : 0M;

            decimal offer;

            if (order.Offer != null)
            {
                order = UpdateOffer(order);
                offer = order.Offer.TotalValue;
            }
            else
            {
                offer = 0M;
            }

            decimal wallet = order.Wallet ?? 0M;

            decimal netAmount = Math.Round(order.ProductsPrice + order.DeliveryPrice - couponValue - offer - wallet, 2, MidpointRounding.AwayFromZero);

            decimal captainNetAmount = Math.Round(order.ProductsPrice + order.CaptainDeliveryPrice - couponValue - offer - wallet, 2, MidpointRounding.AwayFromZero);

            order.NetAmount = netAmount;

            return order;
        }

        public async Task<Order> GetOrderDeliveryPrice(Order order)
        {
            try
            {
                int minimumOrderDistance = (int)await settingsRepository.GetRedisValueAsync(nameof(SettingsViewModel.DeliveryInitialDistance), 8000);

                decimal initialPrice = await settingsRepository.GetDecimalAsync(nameof(SettingsViewModel.DeliveryInitialPrice)) ?? 15;

                decimal pricePerKilometer = await settingsRepository.GetDecimalAsync(nameof(SettingsViewModel.DeliveryPricePerKilometer)) ?? 1;

                decimal deliveryPrice;

                if (order.Distance <= minimumOrderDistance)
                {
                    deliveryPrice = initialPrice;
                }
                else
                {
                    decimal distanceGapInKilometers = (order.Distance - minimumOrderDistance) / 1000;

                    deliveryPrice = initialPrice + (pricePerKilometer * distanceGapInKilometers);
                }

                deliveryPrice = Math.Ceiling(deliveryPrice);

                AmountType serviceFeesType = (AmountType)(int)await settingsRepository.GetRedisValueAsync(nameof(SettingsViewModel.ServiceFeesType),
                    (int)AmountType.Percentage);

                decimal serviceFeesAmount = await settingsRepository.GetDecimalAsync(nameof(SettingsViewModel.ServiceFees)) ?? 10M;

                decimal serviceFeesTotalAmount = serviceFeesType == AmountType.Value ? serviceFeesAmount :
                                    Math.Round(serviceFeesAmount * deliveryPrice / 100M, 2, MidpointRounding.AwayFromZero);

                decimal clientDeliveryFees = Math.Round(deliveryPrice + serviceFeesTotalAmount, 2, MidpointRounding.AwayFromZero);

                //order.ServiceFees = serviceFeesTotalAmount;

                order.DeliveryPrice = Math.Ceiling(clientDeliveryFees);
                order.CaptainDeliveryPrice = deliveryPrice;
                order.ServiceFees = Math.Round(order.DeliveryPrice - order.CaptainDeliveryPrice, 2, MidpointRounding.AwayFromZero); ;

                bool isFreeDayActive = (bool)await settingsRepository.GetRedisValueAsync(nameof(SettingsViewModel.ActivateFreeCaptainsDay), false);

                bool isOnFreeDay;

                if (isFreeDayActive)
                {
                    DayOfWeek? freeDayOfWeek = (DayOfWeek?)(int?)await settingsRepository.GetRedisValueAsync(nameof(SettingsViewModel.CaptainsFreeDayOfWeek), StackExchange.Redis.RedisValue.Null);

                    if (freeDayOfWeek != null)
                    {
                        TimeZoneInfo timeZone = TimeZoneInfo.FindSystemTimeZoneById(Application.LocalTimeZoneIdentifier);

                        DateTime now = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZone);

                        if (now.DayOfWeek == freeDayOfWeek.Value)
                        {
                            isOnFreeDay = true;
                        }
                        else
                        {
                            isOnFreeDay = false;
                        }
                    }
                    else
                    {
                        isOnFreeDay = false;
                    }
                }
                else
                {
                    isOnFreeDay = false;
                }

                if (isOnFreeDay)
                {
                    order.PlatformFees = 0;
                    order.CaptainFees = order.ServiceFees;
                }
                else
                {
                    AmountType commissionAmountType = (AmountType)(int)await settingsRepository.GetRedisValueAsync(nameof(SettingsViewModel.CaptainPerOrderCommission),
                        (int)AmountType.Percentage);

                    decimal commissionAmount = await settingsRepository.GetDecimalAsync(nameof(SettingsViewModel.CaptainPerOrderCommission)) ?? 10M;

                    decimal commissionValue = commissionAmountType == AmountType.Value ? commissionAmount :
                                        Math.Round(commissionAmount * order.CaptainDeliveryPrice / 100M, 2, MidpointRounding.AwayFromZero);

                    order.PlatformFees = commissionValue;
                    order.CaptainFees = Math.Round(order.ServiceFees + order.PlatformFees, 2, MidpointRounding.AwayFromZero);
                }

                order.CaptainPayment = Math.Round(order.DeliveryPrice - order.CaptainFees, 2, MidpointRounding.AwayFromZero);

                order.NetAmount = Math.Round(order.ProductsPrice + order.DeliveryPrice, 2, MidpointRounding.AwayFromZero);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.CalculateRequestFees, ex, "Failed to calculate delivery price");

                return null;
            }

            return order;
        }

        public Order UseCoupon(Order order, Coupon coupon)
        {
            try
            {
                decimal couponValue = 0M;

                if (coupon != null)
                {
                    decimal targetValue;

                    switch (coupon.DiscountType)
                    {
                        case DiscountTargetType.DeliveryPrice:
                            targetValue = order.DeliveryPrice;
                            break;
                        case DiscountTargetType.ProductsPrice:
                            targetValue = order.ProductsPrice;
                            break;
                        case DiscountTargetType.TotalPrice:
                            targetValue = order.NetAmount;
                            break;
                        default:
                            targetValue = 0M;
                            break;
                    }

                    switch (coupon.AmountType)
                    {
                        case DiscountAmountType.Value:
                            couponValue = coupon.Amount;
                            break;
                        case DiscountAmountType.Percentage:
                            couponValue = Math.Round(coupon.Amount * targetValue / 100M, 2, MidpointRounding.AwayFromZero);
                            break;
                        case DiscountAmountType.FixedPrice:
                            couponValue = targetValue - coupon.Amount;

                            if (couponValue < 0)
                            {
                                couponValue = 0;
                            }
                            break;
                    }

                    decimal offer = order.Offer?.TotalValue ?? 0M;

                    decimal offerOnDelivery = order.Offer?.DiscountType == DiscountTargetType.DeliveryPrice ? offer : 0M;

                    decimal wallet = order.Wallet ?? 0M;

                    decimal maxLimit = targetValue - offerOnDelivery - wallet;

                    CouponUsage couponUsage = new CouponUsage()
                    {
                        Id = ObjectId.GenerateNewId(),
                        CouponId = coupon.Id,
                        SerialNumber = coupon.SerialNumber,
                        DiscountType = coupon.DiscountType,
                        Amount = coupon.Amount,
                        AmountType = coupon.AmountType,
                    };

                    decimal discountFromOrder;

                    if (coupon.IsCashback)
                    {
                        couponUsage.TotalValue = couponValue;
                        couponUsage.IsCashback = true;

                        discountFromOrder = 0M;
                    }
                    else
                    {
                        couponUsage.TotalValue = discountFromOrder = Math.Min(couponValue, maxLimit);
                        couponUsage.IsCashback = false;
                    }

                    order.Coupon = couponUsage;

                    decimal netAmount = Math.Round(order.ProductsPrice + order.DeliveryPrice - discountFromOrder - offer - wallet, 2, MidpointRounding.AwayFromZero);

                    order.NetAmount = netAmount;
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.UseCoupon, ex, "Failed to use coupon");
            }

            return order;
        }

        public Order UseOffer(Order order, Offer offer)
        {
            try
            {
                decimal offerValue = 0M;

                decimal targetValue;

                switch (offer.DiscountType)
                {
                    case DiscountTargetType.DeliveryPrice:
                        targetValue = order.DeliveryPrice;
                        break;
                    case DiscountTargetType.ProductsPrice:
                        targetValue = order.ProductsPrice;
                        break;
                    case DiscountTargetType.TotalPrice:
                        targetValue = order.NetAmount;
                        break;
                    default:
                        targetValue = 0M;
                        break;
                }

                switch (offer.AmountType)
                {
                    case DiscountAmountType.Value:
                        offerValue = offer.Amount;
                        break;
                    case DiscountAmountType.Percentage:
                        offerValue = Math.Round(offer.Amount * targetValue / 100M, 2, MidpointRounding.AwayFromZero);
                        break;
                    case DiscountAmountType.FixedPrice:
                        offerValue = targetValue - offer.Amount;

                        if (offerValue < 0)
                        {
                            offerValue = 0;
                        }
                        break;
                }

                decimal couponValue = order.Coupon?.TotalValue ?? 0M;

                decimal wallet = order.Wallet ?? 0M;

                decimal maxLimit = targetValue - couponValue - wallet;

                OfferUsage offerUsage = new OfferUsage()
                {
                    Id = ObjectId.GenerateNewId(),
                    OfferId = offer.Id,
                    ArabicTitle = offer.ArabicTitle,
                    EnglishTitle = offer.EnglishTitle,
                    ArabicDescription = offer.ArabicDescription,
                    EnglishDescription = offer.EnglishDescription,
                    DiscountType = offer.DiscountType,
                    Amount = offer.Amount,
                    AmountType = offer.AmountType,
                };

                offerUsage.TotalValue = Math.Min(offerValue, maxLimit);

                decimal netAmount = Math.Round(order.ProductsPrice + order.DeliveryPrice - couponValue - offerUsage.TotalValue - wallet, 2, MidpointRounding.AwayFromZero);

                order.NetAmount = netAmount;
                order.Offer = offerUsage;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.ApplyOffer, ex, "Failed to apply offer");
            }

            return order;
        }

        public Order UpdateOffer(Order order)
        {
            try
            {
                decimal offerValue = 0M;

                decimal targetValue;

                switch (order.Offer.DiscountType)
                {
                    case DiscountTargetType.DeliveryPrice:
                        targetValue = order.DeliveryPrice;
                        break;
                    case DiscountTargetType.ProductsPrice:
                        targetValue = order.ProductsPrice;
                        break;
                    case DiscountTargetType.TotalPrice:
                        targetValue = order.DeliveryPrice + order.ProductsPrice;
                        break;
                    default:
                        targetValue = 0M;
                        break;
                }

                switch (order.Offer.AmountType)
                {
                    case DiscountAmountType.Value:
                        offerValue = order.Offer.Amount;
                        break;
                    case DiscountAmountType.Percentage:
                        offerValue = Math.Round(order.Offer.Amount * targetValue / 100M, 2, MidpointRounding.AwayFromZero);
                        break;
                    case DiscountAmountType.FixedPrice:
                        offerValue = targetValue - order.Offer.Amount;

                        if (offerValue < 0)
                        {
                            offerValue = 0;
                        }
                        break;
                }

                decimal couponValue = order.Coupon?.TotalValue ?? 0M;

                decimal wallet = order.Wallet ?? 0M;

                decimal maxLimit = targetValue - couponValue - wallet;

                order.Offer.TotalValue = Math.Min(offerValue, maxLimit);
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.ApplyOffer, ex, "Failed to update offer");
            }

            return order;
        }

        public Order UseWalletCredit(Order order, decimal wallet)
        {
            try
            {
                decimal couponValue = order.Coupon?.TotalValue ?? 0M;

                decimal offer = order.Offer?.TotalValue ?? 0M;

                decimal offerOnDelivery = order.Offer?.DiscountType == DiscountTargetType.DeliveryPrice ? offer : 0M;

                decimal maxLimit = order.DeliveryPrice - couponValue - offerOnDelivery;

                decimal walletTotalValue = Math.Min(wallet, maxLimit);

                order.Wallet = walletTotalValue;

                decimal netAmount = Math.Round(order.ProductsPrice + order.DeliveryPrice - couponValue - offer - walletTotalValue, 2, MidpointRounding.AwayFromZero);

                decimal captainNetAmount = Math.Round(order.ProductsPrice + order.CaptainDeliveryPrice - couponValue - offer - walletTotalValue, 2, MidpointRounding.AwayFromZero);

                order.NetAmount = netAmount;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.UseWalletCredit, ex, "Failed to use wallet credit");
            }

            return order;
        }

        public Order CalculateOrderFees(Order order)
        {
            try
            {
                decimal couponValue = order.Coupon?.IsCashback == false ? order.Coupon.TotalValue : 0M;

                decimal offer = order.Offer?.TotalValue ?? 0M;

                decimal wallet = order.Wallet ?? 0M;

                decimal netAmount = Math.Round(order.ProductsPrice + order.DeliveryPrice - couponValue - offer - wallet, 2, MidpointRounding.AwayFromZero);

                order.NetAmount = netAmount;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.CalculateRequestFees, ex, "Failed to calculate order fees");
            }

            return order;
        }

        public async Task<(decimal vatValue, StoreDue storeDue)> CalculateStoreCommission(Order order, Store store)
        {
            AmountType commissionAmountType = store?.CommissionType ?? (AmountType)(int)await settingsRepository.GetRedisValueAsync(nameof(SettingsViewModel.StorePerOrderCommissionType),
                (int)AmountType.Percentage);

            decimal commissionAmount = store?.CommissionAmount ?? await settingsRepository.GetDecimalAsync(nameof(SettingsViewModel.StorePerOrderCommission)) ?? 8M;

            decimal commissionValue = commissionAmountType == AmountType.Value ? commissionAmount :
                                Math.Round(commissionAmount * order.ProductsPrice / 100M, 2, MidpointRounding.AwayFromZero);

            decimal vatPercentage = await settingsRepository.GetDecimalAsync(nameof(SettingsViewModel.VatPercentage)) ?? 15M;

            decimal vatValue = Math.Round(vatPercentage * order.ProductsPrice / 100M, 2, MidpointRounding.AwayFromZero);

            StoreDue storeDue = new StoreDue()
            {
                StoreId = order.StoreId.Value,
                OrderId = order.Id,
                SerialNumber = order.SerialNumber,
                Amount = commissionValue,
                TimeAdded = DateTime.UtcNow,
                DueType = StoreDueType.PlatformFees
            };

            return (vatValue, storeDue);
        }

        public CompanyPayment CalculateCaptainsCompanyCommission(Order order, Company company)
        {
            if (company?.CommissionPerOrderType == null || company?.CommissionPerOrder == null || company?.CommissionPerOrder <= 0M)
            {
                return null;
            }

            decimal commissionValue = company.CommissionPerOrderType.Value == AmountType.Value ? company.CommissionPerOrder.Value :
                                Math.Round(company.CommissionPerOrder.Value * order.CaptainDeliveryPrice / 100M, 2, MidpointRounding.AwayFromZero);

            CompanyPayment companyPayment = new CompanyPayment()
            {
                CompanyId = company.Id,
                OrderId = order.Id,
                SerialNumber = order.SerialNumber,
                Amount = commissionValue,
                PaymentTime = DateTime.UtcNow,
                PaymentType = CompanyPaymentType.CommissionOnDelivery
            };

            return companyPayment;
        }
    }
}

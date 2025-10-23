using HumHum.Backend.DataModels;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Models;
using MongoDB.Bson;
using System;
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class CaptainsFeesCalculator : ICaptainsFeesCalculator
    {
        private readonly IEncryptionService encryptionService;

        public CaptainsFeesCalculator(IEncryptionService encryptionService)
        {
            this.encryptionService = encryptionService;
        }

        public async Task<CaptainFeesCalculations> SalaryCaptainContractedStore(Order order)
        {
            CaptainDue captainDue;

            if (order.PaymentMethod == null || order.PaymentMethod == PaymentMethod.Cash)
            {
                order.CaptainFees = order.NetAmount;

                captainDue = new CaptainDue()
                {
                    CaptainId = order.CaptainId.Value,
                    OrderId = order.Id,
                    SerialNumber = (await encryptionService.GenerateRandomSerialAsync(false, 6)).ToUpperInvariant(),
                    Amount = order.NetAmount,
                    TimeAdded = DateTime.UtcNow,
                    DueType = CaptainDueType.PlatformFees
                };
            }
            else
            {
                order.CaptainFees = 0M;

                captainDue = null;
            }

            return new CaptainFeesCalculations()
            {
                Order = order,
                CaptainDue = captainDue,
                CaptainPayment = null
            };
        }

        public async Task<CaptainFeesCalculations> SalaryCaptainNotContractedStore(Order order)
        {
            CaptainDue captainDue;

            if (order.PaymentMethod == null || order.PaymentMethod == PaymentMethod.Cash)
            {
                order.CaptainFees = order.DeliveryPrice;

                captainDue = new CaptainDue()
                {
                    CaptainId = order.CaptainId.Value,
                    OrderId = order.Id,
                    SerialNumber = (await encryptionService.GenerateRandomSerialAsync(false, 6)).ToUpperInvariant(),
                    Amount = order.DeliveryPrice,
                    TimeAdded = DateTime.UtcNow,
                    DueType = CaptainDueType.PlatformFees
                };
            }
            else
            {
                order.CaptainFees = 0M;

                captainDue = null;
            }

            CaptainPayment captainPayment;

            if (order.PaymentMethod != null && order.PaymentMethod != PaymentMethod.Cash)
            {
                captainPayment = new CaptainPayment()
                {
                    Id = ObjectId.GenerateNewId(),
                    CaptainId = order.CaptainId.Value,
                    OrderId = order.Id,
                    SerialNumber = (await encryptionService.GenerateRandomSerialAsync(false, 6)).ToUpperInvariant(),
                    Amount = order.ProductsPrice,
                    PaymentTime = DateTime.UtcNow,
                    PaymentType = CaptainPaymentType.ElectronicPaymentPayBack
                };
            }
            else if ((order.Coupon != null && !order.Coupon.IsCashback) || order.Offer != null || order.Wallet != null)
            {
                decimal couponValue = order.Coupon?.TotalValue ?? 0M;

                decimal offer = order.Offer?.TotalValue ?? 0M;

                decimal walletValue = order.Wallet ?? 0M;

                decimal totalDiscount = Math.Round(couponValue + offer + walletValue, 2, MidpointRounding.AwayFromZero);

                captainPayment = new CaptainPayment()
                {
                    Id = ObjectId.GenerateNewId(),
                    CaptainId = order.CaptainId.Value,
                    OrderId = order.Id,
                    SerialNumber = (await encryptionService.GenerateRandomSerialAsync(false, 6)).ToUpperInvariant(),
                    Amount = totalDiscount,
                    PaymentTime = DateTime.UtcNow,
                    PaymentType = CaptainPaymentType.OrderDiscountPayBackPayment
                };
            }
            else
            {
                captainPayment = null;
            }

            return new CaptainFeesCalculations()
            {
                Order = order,
                CaptainDue = captainDue,
                CaptainPayment = captainPayment
            };
        }

        public async Task<CaptainFeesCalculations> FreelancerCaptainContractedStore(Order order)
        {
            CaptainDue captainDue;

            if (order.PaymentMethod == null || order.PaymentMethod == PaymentMethod.Cash)
            {
                decimal captainFees = Math.Round(order.CaptainFees + order.ProductsPrice, 2, MidpointRounding.AwayFromZero);

                order.CaptainFees = captainFees;

                captainDue = new CaptainDue()
                {
                    CaptainId = order.CaptainId.Value,
                    OrderId = order.Id,
                    SerialNumber = (await encryptionService.GenerateRandomSerialAsync(false, 6)).ToUpperInvariant(),
                    Amount = captainFees,
                    TimeAdded = DateTime.UtcNow,
                    DueType = CaptainDueType.PlatformFees
                };
            }
            else
            {
                order.CaptainFees = 0M;

                captainDue = null;
            }

            CaptainPayment captainPayment;

            if (order.PaymentMethod != null && order.PaymentMethod != PaymentMethod.Cash)
            {
                captainPayment = new CaptainPayment()
                {
                    Id = ObjectId.GenerateNewId(),
                    CaptainId = order.CaptainId.Value,
                    OrderId = order.Id,
                    SerialNumber = (await encryptionService.GenerateRandomSerialAsync(false, 6)).ToUpperInvariant(),
                    Amount = order.CaptainDeliveryPrice,
                    PaymentTime = DateTime.UtcNow,
                    PaymentType = CaptainPaymentType.ElectronicPaymentPayBack
                };
            }
            else if ((order.Coupon != null && !order.Coupon.IsCashback) || order.Offer != null || order.Wallet != null)
            {
                decimal couponValue = order.Coupon?.TotalValue ?? 0M;

                decimal offer = order.Offer?.TotalValue ?? 0M;

                decimal walletValue = order.Wallet ?? 0M;

                decimal totalDiscount = Math.Round(couponValue + offer + walletValue, 2, MidpointRounding.AwayFromZero);

                captainPayment = new CaptainPayment()
                {
                    Id = ObjectId.GenerateNewId(),
                    CaptainId = order.CaptainId.Value,
                    OrderId = order.Id,
                    SerialNumber = (await encryptionService.GenerateRandomSerialAsync(false, 6)).ToUpperInvariant(),
                    Amount = totalDiscount,
                    PaymentTime = DateTime.UtcNow,
                    PaymentType = CaptainPaymentType.OrderDiscountPayBackPayment
                };
            }
            else
            {
                captainPayment = null;
            }

            return new CaptainFeesCalculations()
            {
                Order = order,
                CaptainDue = captainDue,
                CaptainPayment = captainPayment
            };
        }

        public async Task<CaptainFeesCalculations> FreelancerCaptainNotContractedStore(Order order)
        {
            CaptainDue captainDue;

            if (order.PaymentMethod == null || order.PaymentMethod == PaymentMethod.Cash)
            {
                captainDue = new CaptainDue()
                {
                    CaptainId = order.CaptainId.Value,
                    OrderId = order.Id,
                    SerialNumber = (await encryptionService.GenerateRandomSerialAsync(false, 6)).ToUpperInvariant(),
                    Amount = order.CaptainFees,
                    TimeAdded = DateTime.UtcNow,
                    DueType = CaptainDueType.PlatformFees
                };
            }
            else
            {
                order.CaptainFees = 0M;

                captainDue = null;
            }

            CaptainPayment captainPayment;

            if (order.PaymentMethod != null && order.PaymentMethod != PaymentMethod.Cash)
            {
                decimal paymentAmount = Math.Round(order.ProductsPrice + order.CaptainDeliveryPrice, 2, MidpointRounding.AwayFromZero);

                captainPayment = new CaptainPayment()
                {
                    Id = ObjectId.GenerateNewId(),
                    CaptainId = order.CaptainId.Value,
                    OrderId = order.Id,
                    SerialNumber = (await encryptionService.GenerateRandomSerialAsync(false, 6)).ToUpperInvariant(),
                    Amount = paymentAmount,
                    PaymentTime = DateTime.UtcNow,
                    PaymentType = CaptainPaymentType.ElectronicPaymentPayBack
                };
            }
            else if ((order.Coupon != null && !order.Coupon.IsCashback) || order.Offer != null || order.Wallet != null)
            {
                decimal couponValue = order.Coupon?.TotalValue ?? 0M;

                decimal offer = order.Offer?.TotalValue ?? 0M;

                decimal walletValue = order.Wallet ?? 0M;

                decimal totalDiscount = Math.Round(couponValue + offer + walletValue, 2, MidpointRounding.AwayFromZero);

                captainPayment = new CaptainPayment()
                {
                    Id = ObjectId.GenerateNewId(),
                    CaptainId = order.CaptainId.Value,
                    OrderId = order.Id,
                    SerialNumber = (await encryptionService.GenerateRandomSerialAsync(false, 6)).ToUpperInvariant(),
                    Amount = totalDiscount,
                    PaymentTime = DateTime.UtcNow,
                    PaymentType = CaptainPaymentType.OrderDiscountPayBackPayment
                };
            }
            else
            {
                captainPayment = null;
            }

            return new CaptainFeesCalculations()
            {
                Order = order,
                CaptainDue = captainDue,
                CaptainPayment = captainPayment
            };
        }
    }
}

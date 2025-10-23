using HumHum.Backend.ApiModels.Employees;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using HumHum.Backend.ViewModels.Admins.Employees;
using HumHum.Backend.ViewModels.Admins.Reports;
using HumHum.Backend.ViewModels.Admins.Stores;
using HumHum.Backend.ViewModels.Shared;
using HumHum.Backend.ViewModels.Shared.Captains;
using HumHum.Backend.ViewModels.Shared.Orders;
using HumHum.Backend.ViewModels.Shared.Stores;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Services
{
    public class ReportsService : IReportsService
    {
        private readonly MongoDatabaseRepository repository;
        private readonly IStringLocalizer<SharedResource> localizer;
        private readonly ILogger<ReportsService> logger;

        public ReportsService(IOptions<MongoConnectionSettings> settings,
            IStringLocalizer<SharedResource> localizer,
            ILogger<ReportsService> logger)
        {
            this.localizer = localizer;
            this.logger = logger;

            repository = new MongoDatabaseRepository(settingsOptions: settings, logger: logger);
        }

        public async Task<ReportResultViewModel> GetOrdersReport(ReportViewModel model)
        {
            try
            {
                FilterDefinition<Order> ordersFilter = Builders<Order>.Filter.Empty;

                if (model.OrderStatus != null)
                {
                    ordersFilter = Builders<Order>.Filter.Eq(o => o.OrderStatus, model.OrderStatus.Value);
                }

                switch (model.PaymentMethod)
                {
                    case "cash":
                        ordersFilter &= Builders<Order>.Filter.Eq(o => o.ClientOrderPaymentStatus, ClientOrderPaymentStatus.CashPayment);
                        break;
                    case "electronicPayment":
                        ordersFilter &= Builders<Order>.Filter.Eq(o => o.ClientOrderPaymentStatus, ClientOrderPaymentStatus.ElectronicPayment);
                        break;
                    default:
                        break;
                }

                if (model.TargetStore != null)
                {
                    ObjectId storeId = new ObjectId(model.TargetStore);

                    ordersFilter &= Builders<Order>.Filter.Eq(o => o.StoreId, storeId);
                }

                if (model.TargetCaptain != null)
                {
                    ObjectId captainObjectId = new ObjectId(model.TargetCaptain);

                    ordersFilter &= Builders<Order>.Filter.Eq(o => o.CaptainId, captainObjectId);
                }

                if (model.HasTimeRange)
                {
                    ExpressionFieldDefinition<Order, DateTime?> timeField;

                    switch (model.TimeFieldOrderStatus)
                    {
                        case OrderStatus.UnConfirmed:
                            timeField = new ExpressionFieldDefinition<Order, DateTime?>(o => o.StartTime);
                            break;
                        case OrderStatus.Confirmed:
                        case OrderStatus.NoCaptainsFound:
                            timeField = new ExpressionFieldDefinition<Order, DateTime?>(o => o.ConfirmationTime);
                            break;
                        case OrderStatus.AcceptedByCaptain:
                            timeField = new ExpressionFieldDefinition<Order, DateTime?>(o => o.AcceptanceTime);
                            break;
                        case OrderStatus.CaptainPickedUp:
                            timeField = new ExpressionFieldDefinition<Order, DateTime?>(o => o.PickUpTime);
                            break;
                        case OrderStatus.CaptainDroppedOff:
                            timeField = new ExpressionFieldDefinition<Order, DateTime?>(o => o.DropOffTime);
                            break;
                        case OrderStatus.CanceledByClient:
                        case OrderStatus.CanceledByCaptain:
                            timeField = new ExpressionFieldDefinition<Order, DateTime?>(o => o.OrderCancellation.CancellationTime);
                            break;
                        default:
                            timeField = null;
                            break;
                    };

                    if (timeField != null)
                    {
                        DateTime fromUtc = model.From.Value.ConvertTimeToUtc(Application.LocalTimeZoneIdentifier);

                        DateTime toUtc = model.To.Value.ConvertTimeToUtc(Application.LocalTimeZoneIdentifier);

                        ordersFilter &= Builders<Order>.Filter.Gte(timeField, fromUtc);
                        ordersFilter &= Builders<Order>.Filter.Lte(timeField, toUtc);
                    }
                }

                string clientsCollectionName = DatabaseDocumentUtils.GetCollectionName<Client>();

                var orderClientId = new ExpressionFieldDefinition<Order, ObjectId>(c => c.ClientId);

                var clientId = new ExpressionFieldDefinition<Client, ObjectId>(o => o.Id);

                var clientField = new ExpressionFieldDefinition<OrderReportItem, UserInfo>(o => o.Client);

                string renderedClientField = clientField.RenderField();

                var lookUpClientStage = PipelineStageDefinitionBuilder.Lookup<Order, BsonDocument, BsonDocument>(repository.Database
                    .GetCollection<BsonDocument>(clientsCollectionName),
                    orderClientId.RenderField(), clientId.RenderField(), @as: renderedClientField);

                var options = new AggregateUnwindOptions<OrderReportItem>()
                {
                    PreserveNullAndEmptyArrays = true
                };

                var unwindClientStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, OrderReportItem>(renderedClientField, options);

                IAggregateFluent<OrderReportItem> ordersAggregate = repository.Orders
                    .Aggregate()
                    .Match(ordersFilter)
                    .AppendStage(lookUpClientStage)
                    .AppendStage(unwindClientStage);

                string captainsCollectionName = DatabaseDocumentUtils.GetCollectionName<Captain>();

                var orderCaptainId = new ExpressionFieldDefinition<OrderReportItem, ObjectId?>(c => c.CaptainId);

                var captainId = new ExpressionFieldDefinition<Captain, ObjectId>(o => o.Id);

                var captainField = new ExpressionFieldDefinition<OrderReportItem, UserInfo>(o => o.Captain).RenderField();

                var lookupCaptainStage = PipelineStageDefinitionBuilder.Lookup<OrderReportItem, BsonDocument, BsonDocument>(repository.Database
                    .GetCollection<BsonDocument>(captainsCollectionName),
                    orderCaptainId.RenderField(), captainId.RenderField(), @as: captainField);

                var unwindCaptainStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, OrderReportItem>(captainField, options);

                ordersAggregate = ordersAggregate
                    .AppendStage(lookupCaptainStage)
                    .AppendStage(unwindCaptainStage);

                string companiesCollectionName = DatabaseDocumentUtils.GetCollectionName<Company>();

                var orderCompanyId = new ExpressionFieldDefinition<Order, ObjectId?>(o => o.CaptainsCompanyId);

                var companyId = new ExpressionFieldDefinition<Company, ObjectId>(c => c.Id);

                var companyField = new ExpressionFieldDefinition<OrderReportItem, CompanyInfoViewModel>(c => c.Company).RenderField();

                var lookupCompanyStage = PipelineStageDefinitionBuilder.Lookup<OrderReportItem, BsonDocument, BsonDocument>(repository.Database
                    .GetCollection<BsonDocument>(companiesCollectionName),
                    orderCompanyId.RenderField(), companyId.RenderField(), @as: companyField);

                var unwindCompanyStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, OrderReportItem>(companyField, options);

                ordersAggregate = ordersAggregate
                    .AppendStage(lookupCompanyStage)
                    .AppendStage(unwindCompanyStage);

                List<OrderReportItem> items = await ordersAggregate.ToListAsync();

                XSSFWorkbook workbook = new XSSFWorkbook();
                ISheet sheet = workbook.CreateSheet();

                IFont font = workbook.CreateFont();
                font.IsBold = true;

                XSSFCellStyle headerRowCellStyle = workbook.CreateCellStyle() as XSSFCellStyle;

                headerRowCellStyle.FillForegroundColorColor = new XSSFColor(IndexedColors.Yellow);
                headerRowCellStyle.FillPattern = FillPattern.SolidForeground;
                headerRowCellStyle.WrapText = true;
                headerRowCellStyle.Alignment = HorizontalAlignment.Center;
                headerRowCellStyle.VerticalAlignment = VerticalAlignment.Center;
                headerRowCellStyle.SetFont(font);
                headerRowCellStyle.BorderTop = headerRowCellStyle.BorderRight = headerRowCellStyle.BorderBottom = headerRowCellStyle.BorderLeft = BorderStyle.Double;

                XSSFCellStyle normalRowCellStyle = workbook.CreateCellStyle() as XSSFCellStyle;

                //normalRowCellStyle.FillForegroundColorColor = new XSSFColor(IndexedColors.White);
                //normalRowCellStyle.FillPattern = FillPattern.SolidForeground;
                normalRowCellStyle.WrapText = true;
                normalRowCellStyle.Alignment = HorizontalAlignment.Center;
                normalRowCellStyle.VerticalAlignment = VerticalAlignment.Center;
                normalRowCellStyle.SetFont(font);
                normalRowCellStyle.BorderTop = normalRowCellStyle.BorderRight = normalRowCellStyle.BorderBottom = normalRowCellStyle.BorderLeft = BorderStyle.Double;

                IRow headerRow = sheet.CreateRow(0);

                headerRow.CreateCell(0, CellType.String, localizer["ID"], headerRowCellStyle);
                headerRow.CreateCell(1, CellType.String, localizer["serialNumber"], headerRowCellStyle);
                headerRow.CreateCell(2, CellType.String, localizer["orderStatus"], headerRowCellStyle);
                headerRow.CreateCell(3, CellType.String, localizer["client"], headerRowCellStyle);
                headerRow.CreateCell(4, CellType.String, localizer["mobileNumber"], headerRowCellStyle);
                headerRow.CreateCell(5, CellType.String, localizer["captain"], headerRowCellStyle);
                headerRow.CreateCell(6, CellType.String, localizer["mobileNumber"], headerRowCellStyle);
                headerRow.CreateCell(7, CellType.String, localizer["captainCompany"], headerRowCellStyle);
                headerRow.CreateCell(8, CellType.String, localizer["store"], headerRowCellStyle);
                headerRow.CreateCell(9, CellType.String, localizer["isContractedStore"], headerRowCellStyle);
                headerRow.CreateCell(10, CellType.String, localizer["storePayment"], headerRowCellStyle);
                headerRow.CreateCell(11, CellType.String, localizer["orderStartTime"], headerRowCellStyle);
                headerRow.CreateCell(12, CellType.String, localizer["confirmationTime"], headerRowCellStyle);
                headerRow.CreateCell(13, CellType.String, localizer["acceptanceTime"], headerRowCellStyle);
                headerRow.CreateCell(14, CellType.String, localizer["pickUpTime"], headerRowCellStyle);
                headerRow.CreateCell(15, CellType.String, localizer["dropOffTime"], headerRowCellStyle);
                headerRow.CreateCell(16, CellType.String, localizer["cancellationReason"], headerRowCellStyle);
                headerRow.CreateCell(17, CellType.String, localizer["cancellationTime"], headerRowCellStyle);
                headerRow.CreateCell(18, CellType.String, localizer["pickUpLocation"], headerRowCellStyle);
                headerRow.CreateCell(19, CellType.String, localizer["dropOffLocation"], headerRowCellStyle);
                headerRow.CreateCell(20, CellType.Numeric, localizer["deliveryDistance"], headerRowCellStyle);
                headerRow.CreateCell(21, CellType.Numeric, localizer["clientPayments"], headerRowCellStyle);
                headerRow.CreateCell(22, CellType.Numeric, localizer["paymentMethod"], headerRowCellStyle);
                headerRow.CreateCell(23, CellType.Numeric, localizer["netAmount"], headerRowCellStyle);
                headerRow.CreateCell(24, CellType.Numeric, localizer["productsPrice"], headerRowCellStyle);
                headerRow.CreateCell(25, CellType.Numeric, localizer["vat"], headerRowCellStyle);
                headerRow.CreateCell(26, CellType.Numeric, localizer["deliveryPrice"], headerRowCellStyle);
                headerRow.CreateCell(27, CellType.Numeric, localizer["captainDeliveryPrice"], headerRowCellStyle);
                headerRow.CreateCell(28, CellType.Numeric, localizer["electronicPaymentRevenue"], headerRowCellStyle);
                headerRow.CreateCell(29, CellType.Numeric, localizer["electronicPaymentCost"], headerRowCellStyle);
                headerRow.CreateCell(30, CellType.Numeric, localizer["serviceFees"], headerRowCellStyle);
                headerRow.CreateCell(31, CellType.Numeric, localizer["platformFees"], headerRowCellStyle);
                headerRow.CreateCell(32, CellType.Numeric, localizer["captainFees"], headerRowCellStyle);
                headerRow.CreateCell(33, CellType.Numeric, localizer["captainDues"], headerRowCellStyle);
                headerRow.CreateCell(34, CellType.Numeric, localizer["captainWalletBeforeFinishingOrder"], headerRowCellStyle);
                headerRow.CreateCell(35, CellType.Numeric, localizer["coupon"], headerRowCellStyle);
                headerRow.CreateCell(36, CellType.String, localizer["couponName"], headerRowCellStyle);
                headerRow.CreateCell(37, CellType.Numeric, localizer["offer"], headerRowCellStyle);
                headerRow.CreateCell(38, CellType.String, localizer["offerName"], headerRowCellStyle);
                headerRow.CreateCell(39, CellType.Numeric, localizer["wallet"], headerRowCellStyle);
                headerRow.CreateCell(40, CellType.Numeric, localizer["captainDues"], headerRowCellStyle);
                headerRow.CreateCell(41, CellType.String, localizer["captainsCompanyDues"], headerRowCellStyle);
                headerRow.CreateCell(42, CellType.String, localizer["clientDidRate"], headerRowCellStyle);
                headerRow.CreateCell(43, CellType.String, localizer["captainDidRateClient"], headerRowCellStyle);

                bool isArabic = Thread.CurrentThread.CurrentCulture.TextInfo.IsRightToLeft;

                for (int i = 0; i < items.Count; i++)
                {
                    OrderReportItem item = items[i];

                    IRow row = sheet.CreateRow(i + 1);
                    row.RowStyle = normalRowCellStyle;

                    row.CreateCell(0, CellType.String, item.Id.ToString(), normalRowCellStyle);
                    row.CreateCell(1, CellType.String, item.SerialNumber, normalRowCellStyle);

                    string orderStatus = "";

                    switch (item.OrderStatus)
                    {
                        case OrderStatus.UnConfirmed:
                            orderStatus = localizer["unconfirmedOrder"].Value;
                            break;
                        case OrderStatus.Confirmed:
                            orderStatus = localizer["orderConfirmed"].Value;
                            break;
                        case OrderStatus.AcceptedByCaptain:
                            orderStatus = localizer["acceptedByCaptain"].Value;
                            break;
                        case OrderStatus.CaptainPickedUp:
                            orderStatus = localizer["captainPickedUp"].Value;
                            break;
                        case OrderStatus.CaptainDroppedOff:
                            orderStatus = localizer["captainDroppedOff"].Value;
                            break;
                        case OrderStatus.CanceledByClient:
                            if (item.CaptainId != null)
                            {
                                orderStatus = $"{localizer["canceledByClient"].Value} ({localizer["fromSupport"]})";
                            }
                            else
                            {
                                orderStatus = localizer["canceledByClient"].Value;
                            }
                            break;
                        case OrderStatus.CanceledByCaptain:
                            if (item.CaptainId != null)
                            {
                                orderStatus = $"{localizer["canceledByCaptain"].Value} ({localizer["fromSupport"]})";
                            }
                            else
                            {
                                orderStatus = localizer["canceledByCaptain"].Value;
                            }
                            break;
                        case OrderStatus.NoCaptainsFound:
                            orderStatus = localizer["noCaptainsFound"].Value;
                            break;
                    }

                    row.CreateCell(2, CellType.String, orderStatus, normalRowCellStyle);

                    row.CreateCell(3, CellType.String, item.Client?.Name ?? "-", normalRowCellStyle);
                    row.CreateCell(4, CellType.String, item.Client?.MobileNumber ?? "-", normalRowCellStyle);
                    row.CreateCell(5, CellType.String, item.Captain?.Name ?? "-", normalRowCellStyle);
                    row.CreateCell(6, CellType.String, item.Captain?.MobileNumber ?? "-", normalRowCellStyle);
                    row.CreateCell(7, CellType.String, item.Company?.Name ?? "-", normalRowCellStyle);
                    row.CreateCell(8, CellType.String, item.PickUpLocation?.Name ?? "-", normalRowCellStyle);
                    row.CreateCell(9, CellType.String, localizer[item.EmployeeId != null ? "yes" : "no"], normalRowCellStyle);
                    row.CreateCell(10, CellType.String, localizer[item.IsCashOnlyStore ? "cash" : "postpaid"], normalRowCellStyle);

                    row.CreateCell(11, CellType.String, item.StartTime
                        .ConvertTimeFromUtc(Application.LocalTimeZoneIdentifier)
                        .ToString(Formats.DisplayDateTime, CultureInfo.InvariantCulture), normalRowCellStyle);

                    row.CreateCell(12, CellType.String, item.ConfirmationTime?
                        .ConvertTimeFromUtc(Application.LocalTimeZoneIdentifier)
                        .ToString(Formats.DisplayDateTime, CultureInfo.InvariantCulture) ?? "-", normalRowCellStyle);

                    row.CreateCell(13, CellType.String, item.AcceptanceTime?
                        .ConvertTimeFromUtc(Application.LocalTimeZoneIdentifier)
                        .ToString(Formats.DisplayDateTime, CultureInfo.InvariantCulture) ?? "-", normalRowCellStyle);

                    row.CreateCell(14, CellType.String, item.PickUpTime?
                        .ConvertTimeFromUtc(Application.LocalTimeZoneIdentifier)
                        .ToString(Formats.DisplayDateTime, CultureInfo.InvariantCulture) ?? "-", normalRowCellStyle);

                    row.CreateCell(15, CellType.String, item.DropOffTime?
                        .ConvertTimeFromUtc(Application.LocalTimeZoneIdentifier)
                        .ToString(Formats.DisplayDateTime, CultureInfo.InvariantCulture) ?? "-", normalRowCellStyle);

                    if (item.OrderCancellation != null)
                    {
                        string cancellationReasonName;

                        if (item.OrderCancellation.CancellationReason is ClientOrderCancellationReason)
                        {
                            ClientOrderCancellationReason cancellationReason = item.OrderCancellation.CancellationReason as ClientOrderCancellationReason;

                            cancellationReasonName = isArabic ? cancellationReason.ArabicName : cancellationReason.EnglishName;
                        }
                        else if (item.OrderCancellation.CancellationReason is CaptainOrderCancellationReason)
                        {
                            CaptainOrderCancellationReason cancellationReason = item.OrderCancellation.CancellationReason as CaptainOrderCancellationReason;

                            cancellationReasonName = isArabic ? cancellationReason.ArabicName : cancellationReason.EnglishName;
                        }
                        else if (item.OrderCancellation.OtherCancellationReason != null)
                        {
                            cancellationReasonName = item.OrderCancellation.OtherCancellationReason;
                        }
                        else
                        {
                            cancellationReasonName = "-";
                        }

                        row.CreateCell(16, CellType.String, cancellationReasonName, normalRowCellStyle);

                        row.CreateCell(17, CellType.String, item.OrderCancellation.CancellationTime
                            .ConvertTimeFromUtc(Application.LocalTimeZoneIdentifier)
                            .ToString(Formats.DisplayDateTime, CultureInfo.InvariantCulture) ?? "-", normalRowCellStyle);
                    }
                    else
                    {
                        row.CreateCell(16, CellType.String, "-", normalRowCellStyle);
                        row.CreateCell(17, CellType.String, "-", normalRowCellStyle);
                    }

                    row.CreateCell(18, CellType.String, item.PickUpLocation?.Address ?? "-", normalRowCellStyle);
                    row.CreateCell(19, CellType.String, item.DropOffLocation?.Address ?? "-", normalRowCellStyle);
                    row.CreateCell(20, CellType.Numeric, Math.Round(item.Distance / 1000.00, 2, MidpointRounding.AwayFromZero), normalRowCellStyle);
                    row.CreateCell(21, CellType.String, localizer[Order.GetClientPaymentStatusText(item.ClientOrderPaymentStatus)], normalRowCellStyle);

                    string cardBrand;
                    string paymentMethod;

                    if (item.PaymentMethod != null)
                    {
                        cardBrand = (item.PaymentDetails?.PaymentGatewayResponse as UrwayPaymentReponse)?.CardBrand?.ToUpperInvariant();
                        paymentMethod = PaymentUtils.GetPaymentMethodText(cardBrand, item.PaymentMethod.Value);
                    }
                    else
                    {
                        cardBrand = null;
                        paymentMethod = "-";
                    }

                    row.CreateCell(22, CellType.String, localizer[paymentMethod], normalRowCellStyle);
                    row.CreateCell(23, CellType.Numeric, (double)item.NetAmount, normalRowCellStyle);
                    row.CreateCell(24, CellType.Numeric, (double)item.ProductsPrice, normalRowCellStyle);
                    row.CreateCell(25, CellType.Numeric, (double?)item.VatValue ?? 0.0, normalRowCellStyle);
                    row.CreateCell(26, CellType.Numeric, (double)item.DeliveryPrice, normalRowCellStyle);
                    row.CreateCell(27, CellType.Numeric, (double)item.CaptainDeliveryPrice, normalRowCellStyle);

                    decimal electronicPaymentRevenue;

                    if (item.ClientOrderPaymentStatus == ClientOrderPaymentStatus.ElectronicPayment)
                    {
                        electronicPaymentRevenue = Math.Round(0.025M * item.NetAmount, 2, MidpointRounding.AwayFromZero);
                    }
                    else
                    {
                        electronicPaymentRevenue = 0M;
                    }

                    row.CreateCell(28, CellType.Numeric, (double)electronicPaymentRevenue, normalRowCellStyle);

                    decimal electronicPaymentCost;

                    if (item.ClientOrderPaymentStatus == ClientOrderPaymentStatus.ElectronicPayment && cardBrand != null)
                    {

                        switch (cardBrand)
                        {
                            case "MADA":
                                electronicPaymentCost = Math.Round(0.0175M * item.NetAmount, 2, MidpointRounding.AwayFromZero);
                                break;
                            case "VISA":
                            case "MASTER":
                                electronicPaymentCost = Math.Round(1M + 0.025M * item.NetAmount, 2, MidpointRounding.AwayFromZero);
                                break;
                            case "STCPAY":
                                electronicPaymentCost = Math.Round(0.017M * item.NetAmount, 2, MidpointRounding.AwayFromZero);
                                break;
                            default:
                                electronicPaymentCost = 0M;
                                break;
                        }
                    }
                    else
                    {
                        electronicPaymentCost = 0M;
                    }

                    row.CreateCell(29, CellType.Numeric, (double)electronicPaymentCost, normalRowCellStyle);

                    row.CreateCell(30, CellType.Numeric, (double)item.ServiceFees, normalRowCellStyle);
                    row.CreateCell(31, CellType.Numeric, (double)item.PlatformFees, normalRowCellStyle);
                    row.CreateCell(32, CellType.Numeric, (double)item.CaptainFees, normalRowCellStyle);
                    row.CreateCell(33, CellType.Numeric, (double)item.CaptainPayment, normalRowCellStyle);
                    row.CreateCell(34, CellType.Numeric, (double)(item.CaptainWallet ?? 0.0M), normalRowCellStyle);
                    row.CreateCell(35, CellType.Numeric, (double?)item.Coupon?.TotalValue ?? 0.0, normalRowCellStyle);
                    row.CreateCell(36, CellType.String, item.Coupon?.SerialNumber, normalRowCellStyle);
                    row.CreateCell(37, CellType.Numeric, (double?)item.Offer?.TotalValue ?? 0.0, normalRowCellStyle);
                    row.CreateCell(38, CellType.Numeric, isArabic ? item.Offer?.ArabicTitle : item.Offer?.EnglishTitle, normalRowCellStyle);
                    row.CreateCell(39, CellType.Numeric, (double?)item.Wallet ?? 0.0, normalRowCellStyle);

                    row.CreateCell(40, CellType.String, localizer[Order.GetCaptainDuesStatusText(item.CaptainDuesStatus)], normalRowCellStyle);
                    row.CreateCell(41, CellType.Numeric, (double)(item.CaptainCompanyPayment ?? 0.0M), normalRowCellStyle);

                    row.CreateCell(42, CellType.String, localizer[item.ClientDidRate ? "yes" : "no"], normalRowCellStyle);
                    row.CreateCell(43, CellType.String, localizer[item.CaptainDidRate ? "yes" : "no"], normalRowCellStyle);
                }

                int dataEndRowIndex = items.Count + 1;

                IRow netAmountRow = sheet.CreateRow(dataEndRowIndex + 5);

                netAmountRow.CreateCell(0, CellType.String, localizer["totalNetAmount"], headerRowCellStyle);
                netAmountRow.CreateFormulaCell(1, $"SUM(X2:X{dataEndRowIndex})", normalRowCellStyle);

                IRow totalProductsRow = sheet.CreateRow(dataEndRowIndex + 6);

                totalProductsRow.CreateCell(0, CellType.String, localizer["totalProducts"], headerRowCellStyle);
                totalProductsRow.CreateFormulaCell(1, $"SUM(Y2:Y{dataEndRowIndex})", normalRowCellStyle);

                IRow totalDeliveryPriceRow = sheet.CreateRow(dataEndRowIndex + 7);

                totalDeliveryPriceRow.CreateCell(0, CellType.String, localizer["totalDeliveryPrice"], headerRowCellStyle);
                totalDeliveryPriceRow.CreateFormulaCell(1, $"SUM(AA2:AA{dataEndRowIndex})", normalRowCellStyle);

                IRow totalCaptainDeliveryPriceRow = sheet.CreateRow(dataEndRowIndex + 8);

                totalCaptainDeliveryPriceRow.CreateCell(0, CellType.String, localizer["totalCaptainDeliveryPrice"], headerRowCellStyle);
                totalCaptainDeliveryPriceRow.CreateFormulaCell(1, $"SUM(AB2:AB{dataEndRowIndex})", normalRowCellStyle);

                IRow totalVatRow = sheet.CreateRow(dataEndRowIndex + 9);

                totalVatRow.CreateCell(0, CellType.String, localizer["totalVat"], headerRowCellStyle);
                totalVatRow.CreateFormulaCell(1, $"SUM(Z2:Z{dataEndRowIndex})", normalRowCellStyle);

                IRow totalDiscountsRow = sheet.CreateRow(dataEndRowIndex + 10);

                totalDiscountsRow.CreateCell(0, CellType.String, localizer["totalDiscounts"], headerRowCellStyle);
                totalDiscountsRow.CreateFormulaCell(1, $"SUM(AJ2:AJ{dataEndRowIndex},AL2:AL{dataEndRowIndex},AN2:AN{dataEndRowIndex})", normalRowCellStyle);

                IRow totalCaptainsFeesRow = sheet.CreateRow(dataEndRowIndex + 11);

                totalCaptainsFeesRow.CreateCell(0, CellType.String, localizer["totalCaptainsFees"], headerRowCellStyle);
                totalCaptainsFeesRow.CreateFormulaCell(1, $"SUM(AG2:AG{dataEndRowIndex})", normalRowCellStyle);

                IRow totalCaptainsDuesRow = sheet.CreateRow(dataEndRowIndex + 12);

                totalCaptainsDuesRow.CreateCell(0, CellType.String, localizer["totalCaptainsDues"], headerRowCellStyle);
                totalCaptainsDuesRow.CreateFormulaCell(1, $"SUM(AH2:AH{dataEndRowIndex})", normalRowCellStyle);

                IRow totalCaptainsCompaniesDuesRow = sheet.CreateRow(dataEndRowIndex + 13);

                totalCaptainsCompaniesDuesRow.CreateCell(0, CellType.String, localizer["totalCaptainsCompaniesDues"], headerRowCellStyle);
                totalCaptainsCompaniesDuesRow.CreateFormulaCell(1, $"SUM(AP2:AP{dataEndRowIndex})", normalRowCellStyle);

                IRow totalElectronicPaymentRevenueRow = sheet.CreateRow(dataEndRowIndex + 14);

                totalElectronicPaymentRevenueRow.CreateCell(0, CellType.String, localizer["totalElectronicPaymentRevenue"], headerRowCellStyle);
                totalElectronicPaymentRevenueRow.CreateFormulaCell(1, $"SUM(AC2:AC{dataEndRowIndex})", normalRowCellStyle);

                IRow totalElectronicPaymentCostRow = sheet.CreateRow(dataEndRowIndex + 15);

                totalElectronicPaymentCostRow.CreateCell(0, CellType.String, localizer["totalElectronicPaymentCost"], headerRowCellStyle);
                totalElectronicPaymentCostRow.CreateFormulaCell(1, $"SUM(AD2:AD{dataEndRowIndex})", normalRowCellStyle);

                IRow totalServiceFeesRow = sheet.CreateRow(dataEndRowIndex + 16);

                totalServiceFeesRow.CreateCell(0, CellType.String, localizer["totalServiceFees"], headerRowCellStyle);
                totalServiceFeesRow.CreateFormulaCell(1, $"SUM(AE2:AE{dataEndRowIndex})", normalRowCellStyle);

                IRow totalPlatformFeesRow = sheet.CreateRow(dataEndRowIndex + 17);

                totalPlatformFeesRow.CreateCell(0, CellType.String, localizer["totalPlatformFees"], headerRowCellStyle);
                totalPlatformFeesRow.CreateFormulaCell(1, $"SUM(AF2:AF{dataEndRowIndex})", normalRowCellStyle);

                XSSFFormulaEvaluator.EvaluateAllFormulaCells(workbook);

                sheet.AutoSizeColumnSafely(0, logger);
                sheet.AutoSizeColumnSafely(1, logger);
                sheet.AutoSizeColumnSafely(2, logger);
                sheet.AutoSizeColumnSafely(3, logger);
                sheet.AutoSizeColumnSafely(4, logger);
                sheet.AutoSizeColumnSafely(5, logger);
                sheet.AutoSizeColumnSafely(6, logger);
                sheet.AutoSizeColumnSafely(7, logger);
                sheet.AutoSizeColumnSafely(8, logger);
                sheet.AutoSizeColumnSafely(9, logger);
                sheet.AutoSizeColumnSafely(10, logger);
                sheet.AutoSizeColumnSafely(11, logger);
                sheet.AutoSizeColumnSafely(12, logger);
                sheet.AutoSizeColumnSafely(13, logger);
                sheet.AutoSizeColumnSafely(14, logger);
                sheet.AutoSizeColumnSafely(15, logger);
                sheet.AutoSizeColumnSafely(16, logger);
                sheet.AutoSizeColumnSafely(17, logger);
                sheet.AutoSizeColumnSafely(18, logger);
                sheet.AutoSizeColumnSafely(19, logger);
                sheet.AutoSizeColumnSafely(20, logger);
                sheet.AutoSizeColumnSafely(21, logger);
                sheet.AutoSizeColumnSafely(22, logger);
                sheet.AutoSizeColumnSafely(23, logger);
                sheet.AutoSizeColumnSafely(24, logger);
                sheet.AutoSizeColumnSafely(25, logger);
                sheet.AutoSizeColumnSafely(26, logger);
                sheet.AutoSizeColumnSafely(27, logger);
                sheet.AutoSizeColumnSafely(28, logger);
                sheet.AutoSizeColumnSafely(29, logger);
                sheet.AutoSizeColumnSafely(30, logger);
                sheet.AutoSizeColumnSafely(31, logger);
                sheet.AutoSizeColumnSafely(32, logger);
                sheet.AutoSizeColumnSafely(33, logger);
                sheet.AutoSizeColumnSafely(34, logger);
                sheet.AutoSizeColumnSafely(35, logger);
                sheet.AutoSizeColumnSafely(36, logger);
                sheet.AutoSizeColumnSafely(37, logger);
                sheet.AutoSizeColumnSafely(38, logger);
                sheet.AutoSizeColumnSafely(39, logger);
                sheet.AutoSizeColumnSafely(40, logger);
                sheet.AutoSizeColumnSafely(41, logger);
                sheet.AutoSizeColumnSafely(42, logger);
                sheet.AutoSizeColumnSafely(43, logger);

                MemoryStream reportFile = new MemoryStream();

                workbook.Write(reportFile, true);

                return new ReportResultViewModel()
                {
                    Title = localizer["ordersReport"],
                    FileName = "orders-report.xlsx",
                    MimeType = Formats.ExcelSheetMimeType,
                    File = reportFile
                };
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.ReportsService, ex, "Error in reports service, can't get orders report data");
            }

            return null;
        }

        public async Task<ReportResultViewModel> GetContractedStoresReport(ReportViewModel model)
        {
            try
            {
                if (model.ContractedStoresReportTarget == ContractedStoresReportTarget.SpecificStore)
                {
                    ObjectId storeId = new ObjectId(model.TargetStore);

                    return await getContractedStoreReport(storeId, model);
                }

                List<ObjectId> storesIds;

                if (model.ContractedStoresReportTarget == ContractedStoresReportTarget.All)
                {
                    FilterDefinition<Order> ordersFilter = Builders<Order>.Filter.Ne(o => o.EmployeeId, null);

                    if (model.OrderStatus != null)
                    {
                        ordersFilter &= Builders<Order>.Filter.Eq(o => o.OrderStatus, model.OrderStatus.Value);
                    }

                    if (model.HasTimeRange)
                    {
                        ExpressionFieldDefinition<Order, DateTime?> timeField;

                        switch (model.TimeFieldOrderStatus)
                        {
                            case OrderStatus.UnConfirmed:
                                timeField = new ExpressionFieldDefinition<Order, DateTime?>(o => o.StartTime);
                                break;
                            case OrderStatus.Confirmed:
                            case OrderStatus.NoCaptainsFound:
                                timeField = new ExpressionFieldDefinition<Order, DateTime?>(o => o.ConfirmationTime);
                                break;
                            case OrderStatus.AcceptedByCaptain:
                                timeField = new ExpressionFieldDefinition<Order, DateTime?>(o => o.AcceptanceTime);
                                break;
                            case OrderStatus.CaptainPickedUp:
                                timeField = new ExpressionFieldDefinition<Order, DateTime?>(o => o.PickUpTime);
                                break;
                            case OrderStatus.CaptainDroppedOff:
                                timeField = new ExpressionFieldDefinition<Order, DateTime?>(o => o.DropOffTime);
                                break;
                            case OrderStatus.CanceledByClient:
                            case OrderStatus.CanceledByCaptain:
                                timeField = new ExpressionFieldDefinition<Order, DateTime?>(o => o.OrderCancellation.CancellationTime);
                                break;
                            default:
                                timeField = null;
                                break;
                        };

                        if (timeField != null)
                        {
                            DateTime fromUtc = model.From.Value.ConvertTimeToUtc(Application.LocalTimeZoneIdentifier);

                            DateTime toUtc = model.To.Value.ConvertTimeToUtc(Application.LocalTimeZoneIdentifier);

                            ordersFilter &= Builders<Order>.Filter.Gte(timeField, fromUtc);
                            ordersFilter &= Builders<Order>.Filter.Lte(timeField, toUtc);
                        }
                    }

                    ProjectionDefinition<Order, OrderStoreId> orderProjection = Builders<Order>.Projection.As<OrderStoreId>();

                    using IAsyncCursor<ObjectId?> cursor = repository.Orders.Distinct(o => o.StoreId, ordersFilter);

                    storesIds = new List<ObjectId>();

                    while (await cursor.MoveNextAsync())
                    {
                        foreach (ObjectId? storeId in cursor.Current)
                        {
                            if (storeId != null)
                            {
                                storesIds.Add(storeId.Value);
                            }
                        }
                    }
                }
                else
                {
                    storesIds = model.TargetStores.Select(s => new ObjectId(s)).ToList();
                }

                MemoryStream zipFileStream = new MemoryStream();

                using ZipArchive zipArchive = new ZipArchive(zipFileStream, ZipArchiveMode.Create, true);

                foreach (ObjectId storeId in storesIds)
                {
                    ReportResultViewModel reportFile = await getContractedStoreReport(storeId, model);

                    ZipArchiveEntry entry = zipArchive.CreateEntry(reportFile.FileName, CompressionLevel.SmallestSize);

                    using Stream entryStream = entry.Open();

                    if (reportFile.File.Position != 0)
                    {
                        reportFile.File.Seek(0, SeekOrigin.Begin);
                    }

                    await reportFile.File.CopyToAsync(entryStream);
                }

                string fileName = localizer["contractedStoresAccountingReport"];

                ReportResultViewModel zipReportsFile = new ReportResultViewModel()
                {
                    Title = fileName,
                    FileName = $"{fileName}.zip",
                    MimeType = Formats.ZipMimeType,
                    File = zipFileStream
                };

                return zipReportsFile;
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.ReportsService, ex, "Error in reports service, can't get contracted report data");
            }

            return null;
        }

        private async Task<ReportResultViewModel> getContractedStoreReport(ObjectId storeId, ReportViewModel model)
        {
            FilterDefinition<Store> storeFilter = Builders<Store>.Filter.Eq(s => s.Id, storeId);

            ProjectionDefinition<Store, StoreSummary> storeProjection = Builders<Store>.Projection.As<StoreSummary>();

            StoreSummary storeSummary = await repository.Stores.Find(storeFilter).Project(storeProjection).FirstOrDefaultAsync();

            if (storeSummary == null)
            {
                throw new Exception("Store not found");
            }

            FilterDefinition<Order> ordersFilter = Builders<Order>.Filter.Eq(o => o.StoreId, storeId) & Builders<Order>.Filter.Ne(o => o.EmployeeId, null);

            if (model.OrderStatus != null)
            {
                ordersFilter &= Builders<Order>.Filter.Eq(o => o.OrderStatus, model.OrderStatus.Value);
            }

            switch (model.PaymentMethod)
            {
                case "cash":
                    ordersFilter &= Builders<Order>.Filter.Eq(o => o.ClientOrderPaymentStatus, ClientOrderPaymentStatus.CashPayment);
                    break;
                case "electronicPayment":
                    ordersFilter &= Builders<Order>.Filter.Eq(o => o.ClientOrderPaymentStatus, ClientOrderPaymentStatus.ElectronicPayment);
                    break;
                default:
                    break;
            }

            if (model.HasTimeRange)
            {
                ExpressionFieldDefinition<Order, DateTime?> timeField;

                switch (model.TimeFieldOrderStatus)
                {
                    case OrderStatus.UnConfirmed:
                        timeField = new ExpressionFieldDefinition<Order, DateTime?>(o => o.StartTime);
                        break;
                    case OrderStatus.Confirmed:
                    case OrderStatus.NoCaptainsFound:
                        timeField = new ExpressionFieldDefinition<Order, DateTime?>(o => o.ConfirmationTime);
                        break;
                    case OrderStatus.AcceptedByCaptain:
                        timeField = new ExpressionFieldDefinition<Order, DateTime?>(o => o.AcceptanceTime);
                        break;
                    case OrderStatus.CaptainPickedUp:
                        timeField = new ExpressionFieldDefinition<Order, DateTime?>(o => o.PickUpTime);
                        break;
                    case OrderStatus.CaptainDroppedOff:
                        timeField = new ExpressionFieldDefinition<Order, DateTime?>(o => o.DropOffTime);
                        break;
                    case OrderStatus.CanceledByClient:
                    case OrderStatus.CanceledByCaptain:
                        timeField = new ExpressionFieldDefinition<Order, DateTime?>(o => o.OrderCancellation.CancellationTime);
                        break;
                    default:
                        timeField = null;
                        break;
                };

                if (timeField != null)
                {
                    DateTime fromUtc = model.From.Value.ConvertTimeToUtc(Application.LocalTimeZoneIdentifier);

                    DateTime toUtc = model.To.Value.ConvertTimeToUtc(Application.LocalTimeZoneIdentifier);

                    ordersFilter &= Builders<Order>.Filter.Gte(timeField, fromUtc);
                    ordersFilter &= Builders<Order>.Filter.Lte(timeField, toUtc);
                }
            }

            string clientsCollectionName = DatabaseDocumentUtils.GetCollectionName<Client>();

            var orderClientId = new ExpressionFieldDefinition<Order, ObjectId>(o => o.ClientId);

            var clientId = new ExpressionFieldDefinition<Client, ObjectId>(c => c.Id);

            var clientField = new ExpressionFieldDefinition<ContractedStoreOrderReportItem, UserInfo>(o => o.Client);

            string renderedClientField = clientField.RenderField();

            var lookUpClientStage = PipelineStageDefinitionBuilder.Lookup<Order, BsonDocument, BsonDocument>(repository.Database
                .GetCollection<BsonDocument>(clientsCollectionName),
                orderClientId.RenderField(), clientId.RenderField(), @as: renderedClientField);

            var options = new AggregateUnwindOptions<ContractedStoreOrderReportItem>()
            {
                PreserveNullAndEmptyArrays = true
            };

            var unwindClientStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, ContractedStoreOrderReportItem>(renderedClientField, options);

            IAggregateFluent<ContractedStoreOrderReportItem> ordersAggregate = repository.Orders
                .Aggregate()
                .Match(ordersFilter)
                .AppendStage(lookUpClientStage)
                .AppendStage(unwindClientStage);

            string captainsCollectionName = DatabaseDocumentUtils.GetCollectionName<Captain>();

            var orderCaptainId = new ExpressionFieldDefinition<ContractedStoreOrderReportItem, ObjectId?>(c => c.CaptainId);

            var captainId = new ExpressionFieldDefinition<Captain, ObjectId>(o => o.Id);

            var captainField = new ExpressionFieldDefinition<ContractedStoreOrderReportItem, UserInfo>(o => o.Captain).RenderField();

            var lookupCaptainStage = PipelineStageDefinitionBuilder.Lookup<ContractedStoreOrderReportItem, BsonDocument, BsonDocument>(repository.Database
                .GetCollection<BsonDocument>(captainsCollectionName),
                orderCaptainId.RenderField(), captainId.RenderField(), @as: captainField);

            var unwindCaptainStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, ContractedStoreOrderReportItem>(captainField, options);

            ordersAggregate = ordersAggregate
                .AppendStage(lookupCaptainStage)
                .AppendStage(unwindCaptainStage);

            string storesDuesCollectionName = DatabaseDocumentUtils.GetCollectionName<StoreDue>();

            var orderId = new ExpressionFieldDefinition<ContractedStoreOrderReportItem, ObjectId>(o => o.Id);

            var storeDueOrderId = new ExpressionFieldDefinition<StoreDue, ObjectId?>(s => s.OrderId);

            var storeDueField = new ExpressionFieldDefinition<ContractedStoreOrderReportItem, StoreDueSummary>(o => o.StoreDue).RenderField();

            var lookupStoreDueStage = PipelineStageDefinitionBuilder.Lookup<ContractedStoreOrderReportItem, BsonDocument, BsonDocument>(repository.Database
                .GetCollection<BsonDocument>(storesDuesCollectionName),
                orderId.RenderField(), storeDueOrderId.RenderField(), @as: storeDueField);

            var unwindStoreDueStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, ContractedStoreOrderReportItem>(storeDueField, options);

            ordersAggregate = ordersAggregate
                .AppendStage(lookupStoreDueStage)
                .AppendStage(unwindStoreDueStage);

            List<ContractedStoreOrderReportItem> items = await ordersAggregate.ToListAsync();

            XSSFWorkbook workbook = new XSSFWorkbook();
            ISheet sheet = workbook.CreateSheet();

            IFont font = workbook.CreateFont();
            font.IsBold = true;

            XSSFCellStyle headerRowCellStyle = workbook.CreateCellStyle() as XSSFCellStyle;

            headerRowCellStyle.FillForegroundColorColor = new XSSFColor(IndexedColors.Yellow);
            headerRowCellStyle.FillPattern = FillPattern.SolidForeground;
            headerRowCellStyle.WrapText = true;
            headerRowCellStyle.Alignment = HorizontalAlignment.Center;
            headerRowCellStyle.VerticalAlignment = VerticalAlignment.Center;
            headerRowCellStyle.SetFont(font);
            headerRowCellStyle.BorderTop = headerRowCellStyle.BorderRight = headerRowCellStyle.BorderBottom = headerRowCellStyle.BorderLeft = BorderStyle.Double;

            XSSFCellStyle normalRowCellStyle = workbook.CreateCellStyle() as XSSFCellStyle;

            normalRowCellStyle.WrapText = true;
            normalRowCellStyle.Alignment = HorizontalAlignment.Center;
            normalRowCellStyle.VerticalAlignment = VerticalAlignment.Center;
            normalRowCellStyle.SetFont(font);
            normalRowCellStyle.BorderTop = normalRowCellStyle.BorderRight = normalRowCellStyle.BorderBottom = normalRowCellStyle.BorderLeft = BorderStyle.Double;

            IRow headerRow = sheet.CreateRow(0);

            headerRow.CreateCell(0, CellType.String, localizer["ID"], headerRowCellStyle);
            headerRow.CreateCell(1, CellType.String, localizer["serialNumber"], headerRowCellStyle);
            headerRow.CreateCell(2, CellType.String, localizer["orderStatus"], headerRowCellStyle);
            headerRow.CreateCell(3, CellType.String, localizer["client"], headerRowCellStyle);
            headerRow.CreateCell(4, CellType.String, localizer["mobileNumber"], headerRowCellStyle);
            headerRow.CreateCell(5, CellType.String, localizer["captain"], headerRowCellStyle);
            headerRow.CreateCell(6, CellType.String, localizer["mobileNumber"], headerRowCellStyle);
            headerRow.CreateCell(7, CellType.String, localizer["store"], headerRowCellStyle);
            headerRow.CreateCell(8, CellType.String, localizer["acceptanceTime"], headerRowCellStyle);
            headerRow.CreateCell(9, CellType.String, localizer["pickUpTime"], headerRowCellStyle);
            headerRow.CreateCell(10, CellType.String, localizer["dropOffTime"], headerRowCellStyle);
            headerRow.CreateCell(11, CellType.String, localizer["pickUpLocation"], headerRowCellStyle);
            headerRow.CreateCell(12, CellType.String, localizer["dropOffLocation"], headerRowCellStyle);
            headerRow.CreateCell(13, CellType.Numeric, localizer["clientPayments"], headerRowCellStyle);
            headerRow.CreateCell(14, CellType.Numeric, localizer["paymentMethod"], headerRowCellStyle);
            headerRow.CreateCell(15, CellType.Numeric, localizer["netAmount"], headerRowCellStyle);
            headerRow.CreateCell(16, CellType.Numeric, localizer["productsPrice"], headerRowCellStyle);
            headerRow.CreateCell(17, CellType.Numeric, localizer["electronicPaymentCost"], headerRowCellStyle);
            headerRow.CreateCell(18, CellType.Numeric, localizer["platformFees"], headerRowCellStyle);
            headerRow.CreateCell(19, CellType.Numeric, localizer["deliveryPrice"], headerRowCellStyle);
            headerRow.CreateCell(20, CellType.Numeric, localizer["coupon"], headerRowCellStyle);
            headerRow.CreateCell(21, CellType.String, localizer["couponName"], headerRowCellStyle);
            headerRow.CreateCell(22, CellType.Numeric, localizer["offer"], headerRowCellStyle);
            headerRow.CreateCell(23, CellType.String, localizer["offerName"], headerRowCellStyle);
            headerRow.CreateCell(24, CellType.Numeric, localizer["wallet"], headerRowCellStyle);

            bool isArabic = Thread.CurrentThread.CurrentCulture.TextInfo.IsRightToLeft;

            for (int i = 0; i < items.Count; i++)
            {
                ContractedStoreOrderReportItem item = items[i];

                IRow row = sheet.CreateRow(i + 1);
                row.RowStyle = normalRowCellStyle;

                row.CreateCell(0, CellType.String, item.Id.ToString(), normalRowCellStyle);
                row.CreateCell(1, CellType.String, item.SerialNumber, normalRowCellStyle);

                string orderStatus = "";

                switch (item.OrderStatus)
                {
                    case OrderStatus.UnConfirmed:
                        orderStatus = localizer["unconfirmedOrder"].Value;
                        break;
                    case OrderStatus.Confirmed:
                        orderStatus = localizer["orderConfirmed"].Value;
                        break;
                    case OrderStatus.AcceptedByCaptain:
                        orderStatus = localizer["acceptedByCaptain"].Value;
                        break;
                    case OrderStatus.CaptainPickedUp:
                        orderStatus = localizer["captainPickedUp"].Value;
                        break;
                    case OrderStatus.CaptainDroppedOff:
                        orderStatus = localizer["captainDroppedOff"].Value;
                        break;
                    case OrderStatus.CanceledByClient:
                        if (item.CaptainId != null)
                        {
                            orderStatus = $"{localizer["canceledByClient"].Value} ({localizer["fromSupport"]})";
                        }
                        else
                        {
                            orderStatus = localizer["canceledByClient"].Value;
                        }
                        break;
                    case OrderStatus.CanceledByCaptain:
                        if (item.CaptainId != null)
                        {
                            orderStatus = $"{localizer["canceledByCaptain"].Value} ({localizer["fromSupport"]})";
                        }
                        else
                        {
                            orderStatus = localizer["canceledByCaptain"].Value;
                        }
                        break;
                    case OrderStatus.NoCaptainsFound:
                        orderStatus = localizer["noCaptainsFound"].Value;
                        break;
                }

                row.CreateCell(2, CellType.String, orderStatus, normalRowCellStyle);

                row.CreateCell(3, CellType.String, item.Client?.Name ?? "-", normalRowCellStyle);
                row.CreateCell(4, CellType.String, item.Client?.MobileNumber ?? "-", normalRowCellStyle);
                row.CreateCell(5, CellType.String, item.Captain?.Name ?? "-", normalRowCellStyle);
                row.CreateCell(6, CellType.String, item.Captain?.MobileNumber ?? "-", normalRowCellStyle);
                row.CreateCell(7, CellType.String, item.PickUpLocation?.Name ?? "-", normalRowCellStyle);

                row.CreateCell(8, CellType.String, item.AcceptanceTime?
                    .ConvertTimeFromUtc(Application.LocalTimeZoneIdentifier)
                    .ToString(Formats.DisplayDateTime, CultureInfo.InvariantCulture) ?? "-", normalRowCellStyle);

                row.CreateCell(9, CellType.String, item.PickUpTime?
                    .ConvertTimeFromUtc(Application.LocalTimeZoneIdentifier)
                    .ToString(Formats.DisplayDateTime, CultureInfo.InvariantCulture) ?? "-", normalRowCellStyle);

                row.CreateCell(10, CellType.String, item.DropOffTime?
                    .ConvertTimeFromUtc(Application.LocalTimeZoneIdentifier)
                    .ToString(Formats.DisplayDateTime, CultureInfo.InvariantCulture) ?? "-", normalRowCellStyle);

                row.CreateCell(11, CellType.String, item.PickUpLocation?.Address ?? "-", normalRowCellStyle);
                row.CreateCell(12, CellType.String, item.DropOffLocation?.Address ?? "-", normalRowCellStyle);
                row.CreateCell(13, CellType.String, localizer[Order.GetClientPaymentStatusText(item.ClientOrderPaymentStatus)], normalRowCellStyle);

                string cardBrand;
                string paymentMethod;

                if (item.PaymentMethod != null)
                {
                    cardBrand = (item.PaymentDetails?.PaymentGatewayResponse as UrwayPaymentReponse)?.CardBrand?.ToUpperInvariant();
                    paymentMethod = PaymentUtils.GetPaymentMethodText(cardBrand, item.PaymentMethod.Value);
                }
                else
                {
                    cardBrand = null;
                    paymentMethod = "-";
                }

                row.CreateCell(14, CellType.String, localizer[paymentMethod], normalRowCellStyle);
                row.CreateCell(15, CellType.Numeric, (double)item.NetAmount, normalRowCellStyle);
                row.CreateCell(16, CellType.Numeric, (double)item.ProductsPrice, normalRowCellStyle);

                decimal electronicPaymentCost;

                if (item.ClientOrderPaymentStatus == ClientOrderPaymentStatus.ElectronicPayment)
                {
                    electronicPaymentCost = Math.Round(0.025M * item.NetAmount, 2, MidpointRounding.AwayFromZero);
                }
                else
                {
                    electronicPaymentCost = 0M;
                }

                row.CreateCell(17, CellType.Numeric, (double)electronicPaymentCost, normalRowCellStyle);
                row.CreateCell(18, CellType.Numeric, (double?)item.StoreDue?.Amount ?? 0.0, normalRowCellStyle);
                row.CreateCell(19, CellType.Numeric, (double)item.DeliveryPrice, normalRowCellStyle);
                row.CreateCell(20, CellType.Numeric, (double?)item.Coupon?.TotalValue ?? 0.0, normalRowCellStyle);
                row.CreateCell(21, CellType.String, item.Coupon?.SerialNumber, normalRowCellStyle);
                row.CreateCell(22, CellType.Numeric, (double?)item.Offer?.TotalValue ?? 0.0, normalRowCellStyle);
                row.CreateCell(23, CellType.Numeric, isArabic ? item.Offer?.ArabicTitle : item.Offer?.EnglishTitle, normalRowCellStyle);
                row.CreateCell(24, CellType.Numeric, (double?)item.Wallet ?? 0.0, normalRowCellStyle);
            }

            int dataEndRowIndex = items.Count + 1;

            IRow ordersCountRow = sheet.CreateRow(dataEndRowIndex + 5);

            ordersCountRow.CreateCell(0, CellType.String, localizer["ordersCount"], headerRowCellStyle);
            ordersCountRow.CreateCell(1, CellType.Numeric, items.Count, normalRowCellStyle);

            IRow totalProductsRow = sheet.CreateRow(dataEndRowIndex + 6);

            totalProductsRow.CreateCell(0, CellType.String, localizer["totalProducts"], headerRowCellStyle);
            totalProductsRow.CreateFormulaCell(1, $"SUM(Q2:Q{dataEndRowIndex})", normalRowCellStyle);

            IRow totalElectronicPaymentCostRow = sheet.CreateRow(dataEndRowIndex + 7);

            totalElectronicPaymentCostRow.CreateCell(0, CellType.String, localizer["totalElectronicPaymentCost"], headerRowCellStyle);
            totalElectronicPaymentCostRow.CreateFormulaCell(1, $"SUM(R2:R{dataEndRowIndex})", normalRowCellStyle);

            IRow totalPlatformFeesRow = sheet.CreateRow(dataEndRowIndex + 8);

            totalPlatformFeesRow.CreateCell(0, CellType.String, localizer["totalPlatformFees"], headerRowCellStyle);
            totalPlatformFeesRow.CreateFormulaCell(1, $"SUM(S2:S{dataEndRowIndex})", normalRowCellStyle);

            IRow netAmountRow = sheet.CreateRow(dataEndRowIndex + 9);

            netAmountRow.CreateCell(0, CellType.String, localizer["netAmount"], headerRowCellStyle);
            netAmountRow.CreateFormulaCell(1, $"B{totalProductsRow.RowNum + 1}-B{totalElectronicPaymentCostRow.RowNum + 1}-B{totalPlatformFeesRow.RowNum + 1}", normalRowCellStyle);

            XSSFFormulaEvaluator.EvaluateAllFormulaCells(workbook);

            sheet.AutoSizeColumnSafely(0, logger);
            sheet.AutoSizeColumnSafely(1, logger);
            sheet.AutoSizeColumnSafely(2, logger);
            sheet.AutoSizeColumnSafely(3, logger);
            sheet.AutoSizeColumnSafely(4, logger);
            sheet.AutoSizeColumnSafely(5, logger);
            sheet.AutoSizeColumnSafely(6, logger);
            sheet.AutoSizeColumnSafely(7, logger);
            sheet.AutoSizeColumnSafely(8, logger);
            sheet.AutoSizeColumnSafely(9, logger);
            sheet.AutoSizeColumnSafely(10, logger);
            sheet.AutoSizeColumnSafely(11, logger);
            sheet.AutoSizeColumnSafely(12, logger);
            sheet.AutoSizeColumnSafely(13, logger);
            sheet.AutoSizeColumnSafely(14, logger);
            sheet.AutoSizeColumnSafely(15, logger);
            sheet.AutoSizeColumnSafely(16, logger);
            sheet.AutoSizeColumnSafely(17, logger);
            sheet.AutoSizeColumnSafely(18, logger);
            sheet.AutoSizeColumnSafely(19, logger);
            sheet.AutoSizeColumnSafely(20, logger);
            sheet.AutoSizeColumnSafely(21, logger);
            sheet.AutoSizeColumnSafely(22, logger);
            sheet.AutoSizeColumnSafely(23, logger);
            sheet.AutoSizeColumnSafely(24, logger);

            MemoryStream reportFile = new MemoryStream();

            workbook.Write(reportFile, true);

            string fileName = isArabic ? storeSummary.ArabicName : storeSummary.EnglishName;

            if (!fileName.IsValidFileName())
            {
                fileName = storeSummary.Id.ToString();
            }

            return new ReportResultViewModel()
            {
                Title = fileName,
                FileName = $"{fileName}.xlsx",
                MimeType = Formats.ExcelSheetMimeType,
                File = reportFile
            };
        }

        public async Task<ReportResultViewModel> GetCaptainsReport(ReportViewModel model)
        {
            try
            {
                //ProjectionDefinition<Captain, CaptainsReportItem> projection = Builders<Captain>.Projection.As<CaptainsReportItem>();

                ProjectionDefinition<Captain, CaptainsReportItem> projection = Builders<Captain>.Projection.Expression(c => new CaptainsReportItem()
                {
                    Id = c.Id,
                    CompanyId = c.CompanyId,
                    Name = c.Name,
                    MobileNumber = c.MobileNumber,
                    Wallet = c.Wallet,
                    OrdersCount = c.OrdersCount,
                    Rating = c.Rating,
                    Availability = c.Availability,
                    IdNumber = c.IdNumber,
                    VehicleNumber = c.VehicleNumber,
                    AccountStatus = c.AccountStatus,
                    RegistrationDate = c.RegistrationDate
                });

                IAggregateFluent<CaptainsReportItem> aggregate = repository.Captains
                    .Aggregate()
                    .Project(projection);

                string captainCompanyIdField = new ExpressionFieldDefinition<CaptainsReportItem, ObjectId?>(c => c.CompanyId).RenderField();

                string companyIdField = new ExpressionFieldDefinition<Company, ObjectId>(c => c.Id).RenderField();

                string companyResultField = new ExpressionFieldDefinition<CaptainsReportItem, CompanyViewModel>(c => c.Company).RenderField();

                var lookupCompanyStage = PipelineStageDefinitionBuilder.Lookup<CaptainsReportItem, Company, BsonDocument>(repository.Database
                    .GetCollection<Company>(), captainCompanyIdField, companyIdField, @as: companyResultField);

                var options = new AggregateUnwindOptions<CaptainsReportItem>()
                {
                    PreserveNullAndEmptyArrays = true
                };

                var unwindCompanyStage = PipelineStageDefinitionBuilder.Unwind<BsonDocument, CaptainsReportItem>(companyResultField, options);

                aggregate = aggregate
                    .AppendStage(lookupCompanyStage)
                    .AppendStage(unwindCompanyStage);

                string captainIdField = new ExpressionFieldDefinition<Captain, ObjectId>(c => c.Id).RenderField();

                string orderCaptainIdField = new ExpressionFieldDefinition<Order, ObjectId?>(o => o.CaptainId).RenderField();

                string captainPaymentCaptainId = new ExpressionFieldDefinition<CaptainPayment, ObjectId>(c => c.CaptainId).RenderField();

                string captainDueCaptainId = new ExpressionFieldDefinition<CaptainDue, ObjectId>(c => c.CaptainId).RenderField();

                PipelineStageDefinition<CaptainsReportItem, BsonDocument> lookupPaymentsStage, lookupDuesStage;

                if (model.HasTimeRange)
                {
                    DateTime fromUtc = model.From.Value.ConvertTimeToUtc(Application.LocalTimeZoneIdentifier);
                    DateTime toUtc = model.To.Value.ConvertTimeToUtc(Application.LocalTimeZoneIdentifier);

                    string from = fromUtc.ToString("o", CultureInfo.InvariantCulture);
                    string to = toUtc.ToString("o", CultureInfo.InvariantCulture);

                    var let = new BsonDocument(new Dictionary<string, object>
                    {
                        { "selectedCaptainId", "$_id" }
                    });

                    string captainIdFilter = "{ $eq: [ \"$CaptainId\",  \"$$selectedCaptainId\" ] }";

                    string orderStatusFilter = string.Format(CultureInfo.InvariantCulture, "{{ $eq: [ \"$OrderStatus\", {0} ] }}", (int)OrderStatus.CaptainDroppedOff);

                    string ordersFromDateFilter = string.Format(CultureInfo.InvariantCulture, "{{ $gte: [ \"$ConfirmationTime\", ISODate(\"{0}\") ] }}", from);

                    string ordersToDateFilter = string.Format(CultureInfo.InvariantCulture, "{{ $lte: [ \"$ConfirmationTime\", ISODate(\"{0}\") ] }}", to);

                    string ordersMatchStage = string.Format(CultureInfo.InvariantCulture, "{{ $match: {{ $expr: {{ $and: [ {0}, {1}, {2}, {3} ] }} }} }}", captainIdFilter, orderStatusFilter, ordersFromDateFilter, ordersToDateFilter);

                    PipelineDefinition<Order, ObjectIdViewModel> ordersLookupPipeline = PipelineDefinition<Order, ObjectIdViewModel>.Create(
                        new BsonDocument[] {
                        BsonDocument.Parse(ordersMatchStage)
                        }
                    );

                    var lookUpOrdersStage = PipelineStageDefinitionBuilder.Lookup<CaptainsReportItem, Order, ObjectIdViewModel, List<ObjectIdViewModel>, BsonDocument>(repository.Orders, let, ordersLookupPipeline, "CaptainOrders");

                    var addCountFieldStage = new BsonDocumentPipelineStageDefinition<BsonDocument, CaptainsReportItem>(
                        BsonDocument.Parse("{ $addFields: { \"OrdersCount\": { $size: \"$CaptainOrders\" } } }")
                        );

                    aggregate = aggregate
                        .AppendStage(lookUpOrdersStage)
                        .AppendStage(addCountFieldStage);

                    string paymentsFromDateFilter = string.Format(CultureInfo.InvariantCulture, "{{ $gte: [ \"$PaymentTime\", ISODate(\"{0}\") ] }}", from);

                    string paymentsToDateFilter = string.Format(CultureInfo.InvariantCulture, "{{ $lte: [ \"$PaymentTime\", ISODate(\"{0}\") ] }}", to);

                    string paymentsMatchStage = string.Format(CultureInfo.InvariantCulture, "{{ $match: {{ $expr: {{ $and: [ {0}, {1}, {2} ] }} }} }}", captainIdFilter, paymentsFromDateFilter, paymentsToDateFilter);

                    PipelineDefinition<CaptainPayment, CaptainPayment> paymentsLookupPipeline = PipelineDefinition<CaptainPayment, CaptainPayment>.Create(
                        new BsonDocument[] {
                        BsonDocument.Parse(paymentsMatchStage)
                        }
                    );

                    lookupPaymentsStage = PipelineStageDefinitionBuilder.Lookup<CaptainsReportItem, CaptainPayment, CaptainPayment, List<CaptainPayment>, BsonDocument>(repository.CaptainsPayments, let, paymentsLookupPipeline, "CaptainPayments");

                    string duesFromDateFilter = string.Format(CultureInfo.InvariantCulture, "{{ $gte: [ \"$TimeAdded\", ISODate(\"{0}\") ] }}", from);

                    string duesToDateFilter = string.Format(CultureInfo.InvariantCulture, "{{ $lte: [ \"$TimeAdded\", ISODate(\"{0}\") ] }}", to);

                    string duesMatchStage = string.Format(CultureInfo.InvariantCulture, "{{ $match: {{ $expr: {{ $and: [ {0}, {1}, {2} ] }} }} }}", captainIdFilter, duesFromDateFilter, duesToDateFilter);

                    PipelineDefinition<CaptainDue, CaptainDue> duesLookupPipeline = PipelineDefinition<CaptainDue, CaptainDue>.Create(
                        new BsonDocument[] {
                        BsonDocument.Parse(duesMatchStage)
                        }
                    );

                    lookupDuesStage = PipelineStageDefinitionBuilder.Lookup<CaptainsReportItem, CaptainDue, CaptainDue, List<CaptainDue>, BsonDocument>(repository.CaptainsDues, let, duesLookupPipeline, "CaptainDues");
                }
                else
                {
                    lookupPaymentsStage = PipelineStageDefinitionBuilder.Lookup<CaptainsReportItem, CaptainPayment, BsonDocument>(repository.CaptainsPayments, captainIdField, captainPaymentCaptainId, "CaptainPayments");

                    lookupDuesStage = PipelineStageDefinitionBuilder.Lookup<CaptainsReportItem, CaptainDue, BsonDocument>(repository.CaptainsDues, captainIdField, captainDueCaptainId, "CaptainDues");
                }

                PipelineStageDefinition<BsonDocument, CaptainsReportItem> addTotalPaymentsFieldStage = new BsonDocumentPipelineStageDefinition<BsonDocument, CaptainsReportItem>(
                    BsonDocument.Parse("{ $addFields: { \"TotalPayments\": { $sum: \"$CaptainPayments.Amount\" } } }")
                    );

                PipelineStageDefinition<BsonDocument, CaptainsReportItem> addTotalDuesFieldStage = new BsonDocumentPipelineStageDefinition<BsonDocument, CaptainsReportItem>(
                    BsonDocument.Parse("{ $addFields: { \"TotalDues\": { $sum: \"$CaptainDues.Amount\" } } }")
                    );

                var setNetAmountFieldStage = new BsonDocumentPipelineStageDefinition<CaptainsReportItem, CaptainsReportItem>(
                    BsonDocument.Parse("{ $addFields: { \"NetAmount\": { $subtract: [ \"$TotalPayments\", \"$TotalDues\" ] } } }")
                    );

                aggregate = aggregate
                    .AppendStage(lookupPaymentsStage)
                    .AppendStage(addTotalPaymentsFieldStage)
                    .AppendStage(lookupDuesStage)
                    .AppendStage(addTotalDuesFieldStage)
                    .AppendStage(setNetAmountFieldStage);

                List<CaptainsReportItem> items = await aggregate.ToListAsync();

                XSSFWorkbook workbook = new XSSFWorkbook();
                ISheet sheet = workbook.CreateSheet();

                IFont font = workbook.CreateFont();
                font.IsBold = true;

                XSSFCellStyle headerRowCellStyle = workbook.CreateCellStyle() as XSSFCellStyle;

                headerRowCellStyle.FillForegroundColorColor = new XSSFColor(IndexedColors.Yellow);
                headerRowCellStyle.FillPattern = FillPattern.SolidForeground;
                headerRowCellStyle.WrapText = true;
                headerRowCellStyle.Alignment = HorizontalAlignment.Center;
                headerRowCellStyle.VerticalAlignment = VerticalAlignment.Center;
                headerRowCellStyle.SetFont(font);
                headerRowCellStyle.BorderTop = headerRowCellStyle.BorderRight = headerRowCellStyle.BorderBottom = headerRowCellStyle.BorderLeft = BorderStyle.Double;

                XSSFCellStyle normalRowCellStyle = workbook.CreateCellStyle() as XSSFCellStyle;

                //normalRowCellStyle.FillForegroundColorColor = new XSSFColor(IndexedColors.White);
                //normalRowCellStyle.FillPattern = FillPattern.SolidForeground;
                normalRowCellStyle.WrapText = true;
                normalRowCellStyle.Alignment = HorizontalAlignment.Center;
                normalRowCellStyle.VerticalAlignment = VerticalAlignment.Center;
                normalRowCellStyle.SetFont(font);
                normalRowCellStyle.BorderTop = normalRowCellStyle.BorderRight = normalRowCellStyle.BorderBottom = normalRowCellStyle.BorderLeft = BorderStyle.Double;

                IRow headerRow = sheet.CreateRow(0);

                headerRow.CreateCell(0, CellType.String, localizer["name"], headerRowCellStyle);
                headerRow.CreateCell(1, CellType.String, localizer["mobileNumber"], headerRowCellStyle);
                headerRow.CreateCell(2, CellType.String, localizer["captainCompany"], headerRowCellStyle);
                headerRow.CreateCell(3, CellType.String, localizer["registrationDate"], headerRowCellStyle);
                headerRow.CreateCell(4, CellType.String, localizer["idNumber"], headerRowCellStyle);
                headerRow.CreateCell(5, CellType.String, localizer["vehicleNumber"], headerRowCellStyle);
                headerRow.CreateCell(6, CellType.String, localizer["accountStatus"], headerRowCellStyle);
                headerRow.CreateCell(7, CellType.String, localizer["status"], headerRowCellStyle);
                headerRow.CreateCell(8, CellType.String, localizer["ordersCount"], headerRowCellStyle);
                headerRow.CreateCell(9, CellType.String, localizer["rating"], headerRowCellStyle);
                headerRow.CreateCell(10, CellType.String, localizer["totalPayments"], headerRowCellStyle);
                headerRow.CreateCell(11, CellType.String, localizer["totalDues"], headerRowCellStyle);
                headerRow.CreateCell(12, CellType.String, localizer["netAmount"], headerRowCellStyle);
                headerRow.CreateCell(13, CellType.String, localizer["wallet"], headerRowCellStyle);

                for (int i = 0; i < items.Count; i++)
                {
                    CaptainsReportItem item = items[i];

                    IRow row = sheet.CreateRow(i + 1);
                    //row.RowStyle = normalRowCellStyle;

                    row.CreateCell(0, CellType.String, item.Name, normalRowCellStyle);
                    row.CreateCell(1, CellType.String, item.MobileNumber, normalRowCellStyle);
                    row.CreateCell(2, CellType.String, item.Company?.Name ?? "-", normalRowCellStyle);

                    row.CreateCell(3, CellType.String, item.RegistrationDate
                        .ConvertTimeFromUtc(Application.LocalTimeZoneIdentifier)
                        .ToString(Formats.DisplayDateTime), normalRowCellStyle);

                    row.CreateCell(4, CellType.String, item.IdNumber, normalRowCellStyle);
                    row.CreateCell(5, CellType.String, item.VehicleNumber, normalRowCellStyle);

                    string accountStatus = "";

                    switch (item.AccountStatus)
                    {
                        case AccountStatus.Active:
                            accountStatus = localizer["active"];
                            break;
                        case AccountStatus.Pending:
                            accountStatus = localizer["pending"];
                            break;
                        case AccountStatus.Blocked:
                            accountStatus = localizer["blocked"];
                            break;
                    }

                    row.CreateCell(6, CellType.String, accountStatus, normalRowCellStyle);
                    row.CreateCell(7, CellType.String, localizer[item.Availability ? "connected" : "disconnected"], normalRowCellStyle);
                    row.CreateCell(8, CellType.Numeric, item.OrdersCount, normalRowCellStyle);
                    row.CreateCell(9, CellType.Numeric, item.Rating, normalRowCellStyle);
                    row.CreateCell(10, CellType.Numeric, (double)item.TotalPayments, normalRowCellStyle);
                    row.CreateCell(11, CellType.Numeric, (double)item.TotalDues, normalRowCellStyle);
                    row.CreateCell(12, CellType.Numeric, (double)item.NetAmount, normalRowCellStyle);
                    row.CreateCell(13, CellType.Numeric, (double)item.Wallet, normalRowCellStyle);
                }

                sheet.AutoSizeColumnSafely(0, logger);
                sheet.AutoSizeColumnSafely(1, logger);
                sheet.AutoSizeColumnSafely(2, logger);
                sheet.AutoSizeColumnSafely(3, logger);
                sheet.AutoSizeColumnSafely(4, logger);
                sheet.AutoSizeColumnSafely(5, logger);
                sheet.AutoSizeColumnSafely(6, logger);
                sheet.AutoSizeColumnSafely(7, logger);
                sheet.AutoSizeColumnSafely(8, logger);
                sheet.AutoSizeColumnSafely(9, logger);
                sheet.AutoSizeColumnSafely(10, logger);
                sheet.AutoSizeColumnSafely(11, logger);
                sheet.AutoSizeColumnSafely(12, logger);
                sheet.AutoSizeColumnSafely(13, logger);

                MemoryStream reportFile = new MemoryStream();

                workbook.Write(reportFile, true);

                return new ReportResultViewModel()
                {
                    Title = localizer["captainsAccountingReport"],
                    FileName = "captains-report.xlsx",
                    MimeType = Formats.ExcelSheetMimeType,
                    File = reportFile
                };
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.ReportsService, ex, "Error in reports service, can't get captains report data");
            }

            return null;
        }

        public async Task<ReportResultViewModel> GetStoresReport(ReportViewModel model)
        {
            try
            {
                bool isArabic = Thread.CurrentThread.CurrentCulture.TextInfo.IsRightToLeft;

                string fieldName = isArabic ? "$ArabicName" : "$EnglishName";

                string projectionString = string.Format(CultureInfo.InvariantCulture, "{{ \"_id\" : 1, \"Name\" : \"{0}\" }}", fieldName);

                ProjectionDefinition<Store, StoresReportItem> projection =
                    new BsonDocumentProjectionDefinition<Store, StoresReportItem>(
                        BsonDocument.Parse(projectionString)
                    );

                IAggregateFluent<StoresReportItem> aggregate = repository.Stores
                    .Aggregate()
                    .Project(projection);

                string storeIdField = new ExpressionFieldDefinition<Store, ObjectId>(s => s.Id).RenderField();

                string orderStoreIdField = new ExpressionFieldDefinition<Order, ObjectId?>(o => o.StoreId).RenderField();

                var let = new BsonDocument(new Dictionary<string, object>
                    {
                        { "selectedStoreId", "$_id" }
                    });

                string storeIdFilter = "{ $eq: [ \"$StoreId\",  \"$$selectedStoreId\" ] }";

                string orderStatusFilter = string.Format(CultureInfo.InvariantCulture, "{{ $eq: [ \"$OrderStatus\", {0} ] }}", (int)OrderStatus.CaptainDroppedOff);

                string ordersMatchStage;

                string storePaymentStoreId = new ExpressionFieldDefinition<StorePayment, ObjectId>(s => s.StoreId).RenderField();

                string storeDueStoreId = new ExpressionFieldDefinition<StoreDue, ObjectId>(s => s.StoreId).RenderField();

                PipelineStageDefinition<StoresReportItem, BsonDocument> lookupPaymentsStage, lookupDuesStage;

                if (model.HasTimeRange)
                {
                    DateTime fromUtc = model.From.Value.ConvertTimeToUtc(Application.LocalTimeZoneIdentifier);
                    DateTime toUtc = model.To.Value.ConvertTimeToUtc(Application.LocalTimeZoneIdentifier);

                    string from = fromUtc.ToString("o", CultureInfo.InvariantCulture);
                    string to = toUtc.ToString("o", CultureInfo.InvariantCulture);

                    string ordersFromDateFilter = string.Format(CultureInfo.InvariantCulture, "{{ $gte: [ \"$ConfirmationTime\", ISODate(\"{0}\") ] }}", from);

                    string ordersToDateFilter = string.Format(CultureInfo.InvariantCulture, "{{ $lte: [ \"$ConfirmationTime\", ISODate(\"{0}\") ] }}", to);

                    ordersMatchStage = string.Format(CultureInfo.InvariantCulture, "{{ $match: {{ $expr: {{ $and: [ {0}, {1}, {2}, {3} ] }} }} }}", storeIdFilter, orderStatusFilter, ordersFromDateFilter, ordersToDateFilter);

                    string paymentsFromDateFilter = string.Format(CultureInfo.InvariantCulture, "{{ $gte: [ \"$PaymentTime\", ISODate(\"{0}\") ] }}", from);

                    string paymentsToDateFilter = string.Format(CultureInfo.InvariantCulture, "{{ $lte: [ \"$PaymentTime\", ISODate(\"{0}\") ] }}", to);

                    string paymentsMatchStage = string.Format(CultureInfo.InvariantCulture, "{{ $match: {{ $expr: {{ $and: [ {0}, {1}, {2} ] }} }} }}", storeIdFilter, paymentsFromDateFilter, paymentsToDateFilter);

                    PipelineDefinition<StorePayment, StorePayment> paymentsLookupPipeline = PipelineDefinition<StorePayment, StorePayment>.Create(
                        new BsonDocument[] {
                        BsonDocument.Parse(paymentsMatchStage)
                        }
                    );

                    lookupPaymentsStage = PipelineStageDefinitionBuilder.Lookup<StoresReportItem, StorePayment, StorePayment, List<StorePayment>, BsonDocument>(repository.StoresPayments, let, paymentsLookupPipeline, "StorePayments");

                    string duesFromDateFilter = string.Format(CultureInfo.InvariantCulture, "{{ $gte: [ \"$TimeAdded\", ISODate(\"{0}\") ] }}", from);

                    string duesToDateFilter = string.Format(CultureInfo.InvariantCulture, "{{ $lte: [ \"$TimeAdded\", ISODate(\"{0}\") ] }}", to);

                    string duesMatchStage = string.Format(CultureInfo.InvariantCulture, "{{ $match: {{ $expr: {{ $and: [ {0}, {1}, {2} ] }} }} }}", storeIdFilter, duesFromDateFilter, duesToDateFilter);

                    PipelineDefinition<StoreDue, StoreDue> duesLookupPipeline = PipelineDefinition<StoreDue, StoreDue>.Create(
                        new BsonDocument[] {
                        BsonDocument.Parse(duesMatchStage)
                        }
                    );

                    lookupDuesStage = PipelineStageDefinitionBuilder.Lookup<StoresReportItem, StoreDue, StoreDue, List<StoreDue>, BsonDocument>(repository.StoresDues, let, duesLookupPipeline, "StoreDues");
                }
                else
                {
                    ordersMatchStage = string.Format(CultureInfo.InvariantCulture, "{{ $match: {{ $expr: {{ $and: [ {0}, {1} ] }} }} }}", storeIdFilter, orderStatusFilter);

                    lookupPaymentsStage = PipelineStageDefinitionBuilder.Lookup<StoresReportItem, StorePayment, BsonDocument>(repository.StoresPayments, storeIdField, storePaymentStoreId, "StorePayments");

                    lookupDuesStage = PipelineStageDefinitionBuilder.Lookup<StoresReportItem, StoreDue, BsonDocument>(repository.StoresDues, storeIdField, storeDueStoreId, "StoreDues");
                }

                PipelineDefinition<Order, ObjectIdViewModel> ordersLookupPipeline = PipelineDefinition<Order, ObjectIdViewModel>.Create(
                    new BsonDocument[] {
                        BsonDocument.Parse(ordersMatchStage)
                    }
                );

                var lookUpOrdersStage = PipelineStageDefinitionBuilder.Lookup<StoresReportItem, Order, ObjectIdViewModel, List<ObjectIdViewModel>, BsonDocument>(repository.Orders, let, ordersLookupPipeline, "StoreOrders");

                var addCountFieldStage = new BsonDocumentPipelineStageDefinition<BsonDocument, StoresReportItem>(
                    BsonDocument.Parse("{ $addFields: { \"OrdersCount\": { $size: \"$StoreOrders\" } } }")
                    );

                aggregate = aggregate
                    .AppendStage(lookUpOrdersStage)
                    .AppendStage(addCountFieldStage);

                PipelineStageDefinition<BsonDocument, StoresReportItem> addTotalPaymentsFieldStage = new BsonDocumentPipelineStageDefinition<BsonDocument, StoresReportItem>(
                    BsonDocument.Parse("{ $addFields: { \"TotalPayments\": { $sum: \"$StorePayments.Amount\" } } }")
                    );

                PipelineStageDefinition<BsonDocument, StoresReportItem> addTotalDuesFieldStage = new BsonDocumentPipelineStageDefinition<BsonDocument, StoresReportItem>(
                    BsonDocument.Parse("{ $addFields: { \"TotalDues\": { $sum: \"$StoreDues.Amount\" } } }")
                    );

                var setNetAmountFieldStage = new BsonDocumentPipelineStageDefinition<StoresReportItem, StoresReportItem>(
                    BsonDocument.Parse("{ $addFields: { \"NetAmount\": { $subtract: [ \"$TotalPayments\", \"$TotalDues\" ] } } }")
                    );

                aggregate = aggregate
                    .AppendStage(lookupPaymentsStage)
                    .AppendStage(addTotalPaymentsFieldStage)
                    .AppendStage(lookupDuesStage)
                    .AppendStage(addTotalDuesFieldStage)
                    .AppendStage(setNetAmountFieldStage);

                List<StoresReportItem> items = await aggregate.ToListAsync();

                XSSFWorkbook workbook = new XSSFWorkbook();
                ISheet sheet = workbook.CreateSheet();

                IRow headerRow = sheet.CreateRow(0);

                headerRow.CreateCell(0, CellType.String).SetCellValue(localizer["name"]);
                headerRow.CreateCell(1, CellType.Numeric).SetCellValue(localizer["ordersCount"]);
                headerRow.CreateCell(2, CellType.String).SetCellValue(localizer["totalPayments"]);
                headerRow.CreateCell(3, CellType.String).SetCellValue(localizer["totalDues"]);
                headerRow.CreateCell(4, CellType.String).SetCellValue(localizer["netAmount"]);

                for (int i = 0; i < items.Count; i++)
                {
                    StoresReportItem item = items[i];

                    IRow row = sheet.CreateRow(i + 1);

                    row.CreateCell(0, CellType.String).SetCellValue(item.Name);
                    row.CreateCell(1, CellType.Numeric).SetCellValue(item.OrdersCount);
                    row.CreateCell(2, CellType.String).SetCellValue(item.TotalPayments.ToString(CultureInfo.InvariantCulture));
                    row.CreateCell(3, CellType.String).SetCellValue(item.TotalDues.ToString(CultureInfo.InvariantCulture));
                    row.CreateCell(4, CellType.String).SetCellValue(item.NetAmount.ToString(CultureInfo.InvariantCulture));
                }

                sheet.AutoSizeColumnSafely(0, logger);
                sheet.AutoSizeColumnSafely(1, logger);
                sheet.AutoSizeColumnSafely(2, logger);
                sheet.AutoSizeColumnSafely(3, logger);
                sheet.AutoSizeColumnSafely(4, logger);

                MemoryStream reportFile = new MemoryStream();

                workbook.Write(reportFile, true);

                return new ReportResultViewModel()
                {
                    Title = localizer["storesAccountingReport"],
                    FileName = "stores-report.xlsx",
                    MimeType = Formats.ExcelSheetMimeType,
                    File = reportFile
                };
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.ReportsService, ex, "Error in reports service, can't get stores report data");
            }

            return null;
        }

        public async Task<ReportResultViewModel> GetStoresDetailsReport(string storesStatus, string search, string storesType, string sort)
        {
            try
            {
                FilterDefinition<Store> storesFilter = null;

                switch (storesStatus)
                {
                    case "active":
                        storesFilter = Builders<Store>.Filter.Eq(s => s.IsActive, true);
                        break;
                    case "inactive":
                        storesFilter = Builders<Store>.Filter.Eq(s => s.IsActive, false);
                        break;
                    default:
                        storesFilter = null;
                        break;
                }

                if (!string.IsNullOrWhiteSpace(search))
                {
                    FilterDefinition<Store> storesNameFilter = Builders<Store>.Filter.Where(s => s.ArabicName.Contains(search) || s.EnglishName.Contains(search));

                    if (storesFilter != null)
                    {
                        storesFilter &= storesNameFilter;
                    }
                    else
                    {
                        storesFilter = storesNameFilter;
                    }
                }

                Expression<Func<StoresDetailsReportItem, bool>> storesViewModelFilter;

                switch (storesType)
                {
                    case "contracted":
                        storesViewModelFilter = s => s.Branches.Any(b => b.EmployeeId != null);
                        break;
                    case "notContracted":
                        storesViewModelFilter = s => !s.Branches.Any(b => b.EmployeeId != null);
                        break;
                    default:
                        storesViewModelFilter = null;
                        break;
                }

                //Branches Stage
                var storeId = new ExpressionFieldDefinition<Store, ObjectId>(s => s.Id);

                var branchStoreId = new ExpressionFieldDefinition<Branch, ObjectId?>(sc => sc.StoreId);

                string branchesField = new ExpressionFieldDefinition<StoresDetailsReportItem, List<BranchWithEmployee>>(s => s.Branches).RenderField();

                var lookUpBranchesStage = PipelineStageDefinitionBuilder.Lookup<Store, Branch, StoresDetailsReportItem>(repository.Database
                    .GetCollection<Branch>(), storeId, branchStoreId, @as: branchesField);

                //Orders Stage
                var storeViewModelId = new ExpressionFieldDefinition<StoresDetailsReportItem, ObjectId>(s => s.Id);

                var orderStoreId = new ExpressionFieldDefinition<Order, ObjectId?>(sc => sc.StoreId);

                string ordersField = new ExpressionFieldDefinition<StoresDetailsReportItem, OrderWithStatusViewModel[]>(s => s.Orders).RenderField();

                var lookUpOrdersStage = PipelineStageDefinitionBuilder.Lookup<StoresDetailsReportItem, Order, StoresDetailsReportItem>(repository.Database
                    .GetCollection<Order>(), storeViewModelId, orderStoreId, @as: ordersField);

                var storesAggregate = repository.Database
                    .GetCollection<Store>()
                    .Aggregate();

                if (storesFilter != null)
                {
                    storesAggregate = storesAggregate.Match(storesFilter);
                }

                var storesViewModelAggregate = storesAggregate
                    .AppendStage(lookUpBranchesStage);

                if (storesViewModelFilter != null)
                {
                    storesViewModelAggregate = storesViewModelAggregate.Match(storesViewModelFilter);
                }

                storesViewModelAggregate = storesViewModelAggregate
                    .AppendStage(lookUpOrdersStage);

                var addFieldStage = new BsonDocumentPipelineStageDefinition<StoresDetailsReportItem, StoresDetailsReportItem>(
                    BsonDocument.Parse("""{ $addFields: { OrdersCount: { $size: { $filter: { input: "$Orders", cond: { $ne: [ "$$this.OrderStatus", 0 ] } } } }, UnconfirmedOrdersCount: { $size: { $filter: { input: "$Orders", cond: { $eq: [ "$$this.OrderStatus", 0 ] } } } } } }"""));

                storesViewModelAggregate = storesViewModelAggregate
                    .AppendStage(addFieldStage);

                PipelineStageDefinition<StoresDetailsReportItem, StoresDetailsReportItem> sortStage;

                switch (sort)
                {
                    case "oldestToNewest":
                        sortStage = PipelineStageDefinitionBuilder.Sort(Builders<StoresDetailsReportItem>.Sort.Ascending(d => d.Id));
                        break;
                    case "withMostOrders":
                        sortStage = PipelineStageDefinitionBuilder.Sort(Builders<StoresDetailsReportItem>.Sort.Descending(s => s.OrdersCount));
                        break;
                    case "withMostViews":
                        sortStage = PipelineStageDefinitionBuilder.Sort(Builders<StoresDetailsReportItem>.Sort.Descending(s => s.UnconfirmedOrdersCount));
                        break;
                    case "withLowestBalance":
                        sortStage = PipelineStageDefinitionBuilder.Sort(Builders<StoresDetailsReportItem>.Sort.Ascending(d => d.Wallet));
                        break;
                    default:
                        sortStage = PipelineStageDefinitionBuilder.Sort(Builders<StoresDetailsReportItem>.Sort.Descending(d => d.Id));
                        break;
                }

                storesViewModelAggregate = storesViewModelAggregate
                    .AppendStage(sortStage);

                List<StoresDetailsReportItem> items = await storesViewModelAggregate
                    .ToListAsync();

                XSSFWorkbook workbook = new XSSFWorkbook();
                ISheet sheet = workbook.CreateSheet();

                IFont font = workbook.CreateFont();
                font.IsBold = true;

                XSSFCellStyle headerRowCellStyle = workbook.CreateCellStyle() as XSSFCellStyle;

                headerRowCellStyle.FillForegroundColorColor = new XSSFColor(IndexedColors.Yellow);
                headerRowCellStyle.FillPattern = FillPattern.SolidForeground;
                headerRowCellStyle.WrapText = true;
                headerRowCellStyle.Alignment = HorizontalAlignment.Center;
                headerRowCellStyle.VerticalAlignment = VerticalAlignment.Center;
                headerRowCellStyle.SetFont(font);
                headerRowCellStyle.BorderTop = headerRowCellStyle.BorderRight = headerRowCellStyle.BorderBottom = headerRowCellStyle.BorderLeft = BorderStyle.Double;

                XSSFCellStyle normalRowCellStyle = workbook.CreateCellStyle() as XSSFCellStyle;

                //normalRowCellStyle.FillForegroundColorColor = new XSSFColor(IndexedColors.White);
                //normalRowCellStyle.FillPattern = FillPattern.SolidForeground;
                normalRowCellStyle.WrapText = true;
                normalRowCellStyle.Alignment = HorizontalAlignment.Center;
                normalRowCellStyle.VerticalAlignment = VerticalAlignment.Center;
                normalRowCellStyle.SetFont(font);
                normalRowCellStyle.BorderTop = normalRowCellStyle.BorderRight = normalRowCellStyle.BorderBottom = normalRowCellStyle.BorderLeft = BorderStyle.Double;

                IRow headerRow = sheet.CreateRow(0);

                headerRow.CreateCell(0, CellType.String, "ID", headerRowCellStyle);
                headerRow.CreateCell(1, CellType.String, localizer["arabicName"], headerRowCellStyle);
                headerRow.CreateCell(2, CellType.String, localizer["englishName"], headerRowCellStyle);
                headerRow.CreateCell(3, CellType.Numeric, localizer["ordersCount"], headerRowCellStyle);
                headerRow.CreateCell(4, CellType.String, localizer["viewsCount"], headerRowCellStyle);
                headerRow.CreateCell(5, CellType.String, localizer["branches"], headerRowCellStyle);
                headerRow.CreateCell(6, CellType.String, localizer["storeStatus"], headerRowCellStyle);
                headerRow.CreateCell(7, CellType.String, localizer["status"], headerRowCellStyle);
                headerRow.CreateCell(8, CellType.String, localizer["storePerOrderCommission"], headerRowCellStyle);
                headerRow.CreateCell(9, CellType.String, localizer["paymentMethod"], headerRowCellStyle);
                headerRow.CreateCell(10, CellType.String, localizer["email"], headerRowCellStyle);

                for (int i = 0; i < items.Count; i++)
                {
                    StoresDetailsReportItem item = items[i];

                    IRow row = sheet.CreateRow(i + 1);

                    row.CreateCell(0, CellType.String, item.Id.ToString(), normalRowCellStyle);
                    row.CreateCell(1, CellType.String, item.ArabicName, normalRowCellStyle);
                    row.CreateCell(2, CellType.String, item.EnglishName, normalRowCellStyle);
                    row.CreateCell(3, CellType.Numeric, item.OrdersCount, normalRowCellStyle);
                    row.CreateCell(4, CellType.Numeric, item.UnconfirmedOrdersCount, normalRowCellStyle);
                    row.CreateCell(5, CellType.Numeric, item.Branches.Count, normalRowCellStyle);

                    string contractedWithText = item.Branches.Count(b => b.EmployeeId != null) > 0 ? "contractedWith" : "notContractedWith";

                    row.CreateCell(6, CellType.String, localizer[contractedWithText], normalRowCellStyle);
                    row.CreateCell(7, CellType.String, localizer[item.IsActive ? "active" : "inactive"], normalRowCellStyle);

                    string storeCommissionText = item.CommissionType != null && item.CommissionAmount != null ? string.Format(CultureInfo.InvariantCulture, "{0} - {1}", item.CommissionAmount, localizer[item.CommissionType == AmountType.Value ? "fixedValue" : "percentage"]) : "";

                    row.CreateCell(8, CellType.Numeric, storeCommissionText, normalRowCellStyle);
                    row.CreateCell(9, CellType.String, localizer[item.IsCashOnly ? "cash" : "postpaid"], normalRowCellStyle);
                    row.CreateCell(10, CellType.String, item.Email, normalRowCellStyle);
                }

                sheet.AutoSizeColumnSafely(0, logger);
                sheet.AutoSizeColumnSafely(1, logger);
                sheet.AutoSizeColumnSafely(2, logger);
                sheet.AutoSizeColumnSafely(3, logger);
                sheet.AutoSizeColumnSafely(4, logger);
                sheet.AutoSizeColumnSafely(5, logger);
                sheet.AutoSizeColumnSafely(6, logger);
                sheet.AutoSizeColumnSafely(7, logger);
                sheet.AutoSizeColumnSafely(8, logger);
                sheet.AutoSizeColumnSafely(9, logger);
                sheet.AutoSizeColumnSafely(10, logger);

                MemoryStream reportFile = new MemoryStream();

                workbook.Write(reportFile, true);

                return new ReportResultViewModel()
                {
                    Title = localizer["storesReport"],
                    FileName = "stores-report.xlsx",
                    MimeType = Formats.ExcelSheetMimeType,
                    File = reportFile
                };
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.ReportsService, ex, "Error in reports service, can't get stores report data");
            }

            return null;
        }

        public async Task<ReportResultViewModel> GetOneCaptainReport(ReportViewModel model)
        {
            try
            {
                ObjectId captainId = new ObjectId(model.TargetCaptain);

                FilterDefinition<CaptainPayment> paymentsFilter = Builders<CaptainPayment>.Filter.Eq(cp => cp.CaptainId, captainId);
                FilterDefinition<CaptainDue> duesFilter = Builders<CaptainDue>.Filter.Eq(cd => cd.CaptainId, captainId);

                if (model.HasTimeRange)
                {
                    DateTime from = model.From.Value.ConvertTimeToUtc(Application.LocalTimeZoneIdentifier);

                    DateTime to = model.To.Value.ConvertTimeToUtc(Application.LocalTimeZoneIdentifier);

                    paymentsFilter = paymentsFilter & Builders<CaptainPayment>.Filter.Gte(cp => cp.PaymentTime, from)
                        & Builders<CaptainPayment>.Filter.Lte(cp => cp.PaymentTime, to);

                    duesFilter = duesFilter & Builders<CaptainDue>.Filter.Gte(cd => cd.TimeAdded, from)
                        & Builders<CaptainDue>.Filter.Lte(cd => cd.TimeAdded, to);
                }

                ProjectionDefinition<CaptainPayment, CaptainReportItem> paymentsProjection = new BsonDocumentProjectionDefinition<CaptainPayment, CaptainReportItem>(
                        BsonDocument.Parse("{ \"_id\" : 1, \"Date\" : \"$PaymentTime\", \"Amount\" : 1, \"SerialNumber\" : 1, \"TransactionType\": { $literal: 0 }, \"Type\": \"$PaymentType\", \"OtherType\": \"$OtherPaymentType\", \"Note\" : 1 }")
                    );

                ProjectionDefinition<CaptainDue, CaptainReportItem> duesProjection =
                    new BsonDocumentProjectionDefinition<CaptainDue, CaptainReportItem>(
                        BsonDocument.Parse("{ \"_id\" : 1, \"Date\" : \"$TimeAdded\", \"Amount\" : 1, \"SerialNumber\" : 1, \"TransactionType\": { $literal: 1 }, \"Type\": \"$DueType\", \"OtherType\": \"$OtherDueType\", \"Note\" : 1 }")
                    );

                var duesPipeline = PipelineDefinition<CaptainDue, CaptainReportItem>.Create(new IPipelineStageDefinition[]
                    {
                        PipelineStageDefinitionBuilder.Match(duesFilter),
                        PipelineStageDefinitionBuilder.Project(duesProjection)
                    });

                IAggregateFluent<CaptainReportItem> aggregate = repository.CaptainsPayments
                    .Aggregate()
                    .Match(paymentsFilter)
                    .Project(paymentsProjection)
                    .UnionWith(repository.CaptainsDues, duesPipeline);

                List<CaptainReportItem> items = await aggregate.ToListAsync();

                XSSFWorkbook workbook = new XSSFWorkbook();
                ISheet sheet = workbook.CreateSheet();

                IRow headerRow = sheet.CreateRow(0);

                headerRow.CreateCell(0, CellType.String).SetCellValue(localizer["date"]);
                headerRow.CreateCell(1, CellType.String).SetCellValue(localizer["amount"]);
                headerRow.CreateCell(2, CellType.String).SetCellValue(localizer["serialNumber"]);
                headerRow.CreateCell(3, CellType.String).SetCellValue(localizer["transactionType"]);
                headerRow.CreateCell(4, CellType.String).SetCellValue(localizer["description"]);
                headerRow.CreateCell(5, CellType.String).SetCellValue(localizer["note"]);

                for (int i = 0; i < items.Count; i++)
                {
                    CaptainReportItem item = items[i];

                    IRow row = sheet.CreateRow(i + 1);

                    string transactionType, description;

                    if (item.TransactionType == 0)
                    {
                        transactionType = "payment";
                        description = CaptainPayment.GetPaymentTypeDescription(item.Type, item.OtherType);
                    }
                    else
                    {
                        transactionType = "due";
                        description = CaptainDue.GetDueTypeDescription(item.Type, item.OtherType);
                    }

                    DateTime localDateTime = item.Date.ConvertTimeFromUtc(Application.LocalTimeZoneIdentifier);

                    string formattedLocalDateTime = localDateTime.ToString(Formats.DisplayDateTime, CultureInfo.InvariantCulture);

                    row.CreateCell(0, CellType.String).SetCellValue(formattedLocalDateTime);
                    row.CreateCell(1, CellType.String).SetCellValue(item.Amount.ToString(CultureInfo.InvariantCulture));
                    row.CreateCell(2, CellType.String).SetCellValue(item.SerialNumber);
                    row.CreateCell(3, CellType.String).SetCellValue(localizer[transactionType]);
                    row.CreateCell(4, CellType.String).SetCellValue(localizer[description]);
                    row.CreateCell(5, CellType.String).SetCellValue(item.Note);
                }

                sheet.AutoSizeColumnSafely(0, logger);
                sheet.AutoSizeColumnSafely(1, logger);
                sheet.AutoSizeColumnSafely(2, logger);
                sheet.AutoSizeColumnSafely(3, logger);
                sheet.AutoSizeColumnSafely(4, logger);
                sheet.AutoSizeColumnSafely(5, logger);

                MemoryStream reportFile = new MemoryStream();

                workbook.Write(reportFile, true);

                return new ReportResultViewModel()
                {
                    Title = localizer["oneCaptainAccountingReport"],
                    FileName = "captain-report.xlsx",
                    MimeType = Formats.ExcelSheetMimeType,
                    File = reportFile
                };
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.ReportsService, ex, "Error in reports service, can't get captain report data");
            }

            return null;
        }

        public async Task<ReportResultViewModel> GetOneStoreReport(ReportViewModel model)
        {
            try
            {
                ObjectId storeId = new ObjectId(model.TargetStore);

                FilterDefinition<StorePayment> paymentsFilter = Builders<StorePayment>.Filter.Eq(sp => sp.StoreId, storeId);
                FilterDefinition<StoreDue> duesFilter = Builders<StoreDue>.Filter.Eq(sd => sd.StoreId, storeId);

                if (model.HasTimeRange)
                {
                    DateTime from = model.From.Value.ConvertTimeToUtc(Application.LocalTimeZoneIdentifier);
                    DateTime to = model.To.Value.ConvertTimeToUtc(Application.LocalTimeZoneIdentifier);

                    paymentsFilter = paymentsFilter & Builders<StorePayment>.Filter.Gte(sp => sp.PaymentTime, from)
                        & Builders<StorePayment>.Filter.Lte(sp => sp.PaymentTime, to);

                    duesFilter = duesFilter & Builders<StoreDue>.Filter.Gte(sd => sd.TimeAdded, from)
                        & Builders<StoreDue>.Filter.Lte(sd => sd.TimeAdded, to);
                }

                ProjectionDefinition<StorePayment, StoreReportItem> paymentsProjection = new BsonDocumentProjectionDefinition<StorePayment, StoreReportItem>(
                        BsonDocument.Parse("{ \"_id\" : 1, \"Date\" : \"$PaymentTime\", \"Amount\" : 1, \"SerialNumber\" : 1, \"TransactionType\": { $literal: 0 }, \"Type\": \"$PaymentType\", \"OtherType\": \"$OtherPaymentType\", \"Note\" : 1 }")
                    );

                ProjectionDefinition<StoreDue, StoreReportItem> duesProjection =
                    new BsonDocumentProjectionDefinition<StoreDue, StoreReportItem>(
                        BsonDocument.Parse("{ \"_id\" : 1, \"Date\" : \"$TimeAdded\", \"Amount\" : 1, \"SerialNumber\" : 1, \"TransactionType\": { $literal: 1 }, \"Type\": \"$DueType\", \"OtherType\": \"$OtherDueType\", \"Note\" : 1 }")
                    );

                var duesPipeline = PipelineDefinition<StoreDue, StoreReportItem>.Create(new IPipelineStageDefinition[]
                    {
                        PipelineStageDefinitionBuilder.Match(duesFilter),
                        PipelineStageDefinitionBuilder.Project(duesProjection)
                    });

                IAggregateFluent<StoreReportItem> aggregate = repository.StoresPayments
                    .Aggregate()
                    .Match(paymentsFilter)
                    .Project(paymentsProjection)
                    .UnionWith(repository.StoresDues, duesPipeline);

                List<StoreReportItem> items = await aggregate.ToListAsync();

                XSSFWorkbook workbook = new XSSFWorkbook();
                ISheet sheet = workbook.CreateSheet();

                IRow headerRow = sheet.CreateRow(0);

                headerRow.CreateCell(0, CellType.String).SetCellValue(localizer["date"]);
                headerRow.CreateCell(1, CellType.String).SetCellValue(localizer["amount"]);
                headerRow.CreateCell(2, CellType.String).SetCellValue(localizer["serialNumber"]);
                headerRow.CreateCell(3, CellType.String).SetCellValue(localizer["transactionType"]);
                headerRow.CreateCell(4, CellType.String).SetCellValue(localizer["description"]);
                headerRow.CreateCell(5, CellType.String).SetCellValue(localizer["note"]);

                for (int i = 0; i < items.Count; i++)
                {
                    StoreReportItem item = items[i];

                    IRow row = sheet.CreateRow(i + 1);

                    string transactionType, description;

                    if (item.TransactionType == 0)
                    {
                        transactionType = "payment";
                        description = StorePayment.GetPaymentTypeDescription(item.Type, item.OtherType);
                    }
                    else
                    {
                        transactionType = "due";
                        description = StoreDue.GetDueTypeDescription(item.Type, item.OtherType);
                    }

                    DateTime localDateTime = item.Date.ConvertTimeFromUtc(Application.LocalTimeZoneIdentifier);

                    string formattedLocalDateTime = localDateTime.ToString(Formats.DisplayDateTime, CultureInfo.InvariantCulture);

                    row.CreateCell(0, CellType.String).SetCellValue(formattedLocalDateTime);
                    row.CreateCell(1, CellType.String).SetCellValue(item.Amount.ToString(CultureInfo.InvariantCulture));
                    row.CreateCell(2, CellType.String).SetCellValue(item.SerialNumber);
                    row.CreateCell(3, CellType.String).SetCellValue(localizer[transactionType]);
                    row.CreateCell(4, CellType.String).SetCellValue(localizer[description]);
                    row.CreateCell(5, CellType.String).SetCellValue(item.Note);
                }

                sheet.AutoSizeColumnSafely(0, logger);
                sheet.AutoSizeColumnSafely(1, logger);
                sheet.AutoSizeColumnSafely(2, logger);
                sheet.AutoSizeColumnSafely(3, logger);
                sheet.AutoSizeColumnSafely(4, logger);
                sheet.AutoSizeColumnSafely(5, logger);

                MemoryStream reportFile = new MemoryStream();

                workbook.Write(reportFile, true);

                return new ReportResultViewModel()
                {
                    Title = localizer["oneStoreAccountingReport"],
                    FileName = "store-report.xlsx",
                    MimeType = Formats.ExcelSheetMimeType,
                    File = reportFile
                };
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.ReportsService, ex, "Error in reports service, can't get store report data");
            }

            return null;
        }

        public async Task<ReportResultViewModel> GetEmployeesReport()
        {
            try
            {
                ProjectionDefinition<Employee, EmployeeReportItem> employeesProjection = new BsonDocumentProjectionDefinition<Employee, EmployeeReportItem>(
                        BsonDocument.Parse("{ \"_id\" : 1, \"Username\" : 1, \"Name\" : 1, \"MobileNumber\" : 1, \"Email\" : 1, \"Permissions\" : 1, \"ProfilePhoto\" : 1, \"AccountStatus\" : 1, \"DeviceType\" : 1, \"Uid\" : 1,\"Branches\": { $literal: [] } }")
                    );

                IAggregateFluent<EmployeeReportItem> aggregation = repository.Employees
                    .Aggregate()
                    .Sort(Builders<Employee>.Sort.Descending(d => d.Id))
                    .Project(employeesProjection);

                //Branches lookup stage
                string employeeIdField = new ExpressionFieldDefinition<EmployeeReportItem, ObjectId>(e => e.Id).RenderField();

                string branchEmployeeIdField = new ExpressionFieldDefinition<Branch, ObjectId?>(b => b.EmployeeId).RenderField();

                string branchResultField = new ExpressionFieldDefinition<EmployeeReportItem, List<EmployeeBranch>>(c => c.Branches).RenderField();

                var branchLookUpAggregate = aggregation.Lookup<Branch, BsonDocument>(DatabaseDocumentUtils.GetCollectionName<Branch>(), employeeIdField, branchEmployeeIdField, @as: branchResultField);

                //Store lookup stage
                string branchStoreIdKey = "Branches.StoreId";

                var storeIdKey = new ExpressionFieldDefinition<Store, ObjectId>(s => s.Id);

                var storeResultField = new ExpressionFieldDefinition<EmployeeDetailsViewModel, List<StoreDataViewModel>>(e => e.Stores);

                var storeLookUpAggregate = branchLookUpAggregate.Lookup<Store, EmployeeDetailsViewModel>(DatabaseDocumentUtils.GetCollectionName<Store>(), branchStoreIdKey, storeIdKey, @as: storeResultField);

                List<EmployeeDetailsViewModel> items = await storeLookUpAggregate.ToListAsync();

                XSSFWorkbook workbook = new XSSFWorkbook();
                ISheet sheet = workbook.CreateSheet();

                IFont font = workbook.CreateFont();
                font.IsBold = true;

                XSSFCellStyle headerRowCellStyle = workbook.CreateCellStyle() as XSSFCellStyle;

                headerRowCellStyle.FillForegroundColorColor = new XSSFColor(IndexedColors.Yellow);
                headerRowCellStyle.FillPattern = FillPattern.SolidForeground;
                headerRowCellStyle.WrapText = true;
                headerRowCellStyle.Alignment = HorizontalAlignment.Center;
                headerRowCellStyle.VerticalAlignment = VerticalAlignment.Center;
                headerRowCellStyle.SetFont(font);
                headerRowCellStyle.BorderTop = headerRowCellStyle.BorderRight = headerRowCellStyle.BorderBottom = headerRowCellStyle.BorderLeft = BorderStyle.Double;

                XSSFCellStyle normalRowCellStyle = workbook.CreateCellStyle() as XSSFCellStyle;

                //normalRowCellStyle.FillForegroundColorColor = new XSSFColor(IndexedColors.White);
                //normalRowCellStyle.FillPattern = FillPattern.SolidForeground;
                normalRowCellStyle.WrapText = true;
                normalRowCellStyle.Alignment = HorizontalAlignment.Center;
                normalRowCellStyle.VerticalAlignment = VerticalAlignment.Center;
                normalRowCellStyle.SetFont(font);
                normalRowCellStyle.BorderTop = normalRowCellStyle.BorderRight = normalRowCellStyle.BorderBottom = normalRowCellStyle.BorderLeft = BorderStyle.Double;

                IRow headerRow = sheet.CreateRow(0);

                headerRow.CreateCell(0, CellType.String, localizer["ID"], headerRowCellStyle);
                headerRow.CreateCell(1, CellType.String, localizer["name"], headerRowCellStyle);
                headerRow.CreateCell(2, CellType.String, localizer["mobileNumber"], headerRowCellStyle);
                headerRow.CreateCell(3, CellType.String, localizer["email"], headerRowCellStyle);
                headerRow.CreateCell(4, CellType.String, localizer["status"], headerRowCellStyle);
                headerRow.CreateCell(5, CellType.String, localizer["deviceType"], headerRowCellStyle);
                headerRow.CreateCell(6, CellType.String, localizer["branches"], headerRowCellStyle);
                headerRow.CreateCell(7, CellType.String, localizer["additionDate"], headerRowCellStyle);

                bool isArabic = Thread.CurrentThread.CurrentCulture.TextInfo.IsRightToLeft;

                for (int i = 0; i < items.Count; i++)
                {
                    EmployeeDetailsViewModel item = items[i];

                    IRow row = sheet.CreateRow(i + 1);

                    row.CreateCell(0, CellType.String, item.Id.ToString(), normalRowCellStyle);
                    row.CreateCell(1, CellType.String, item.Name, normalRowCellStyle);
                    row.CreateCell(2, CellType.String, item.MobileNumber, normalRowCellStyle);
                    row.CreateCell(3, CellType.String, item.Email, normalRowCellStyle);

                    string status = localizer[item.Uid != null ? "signedIn" : "signedOut"];

                    row.CreateCell(4, CellType.String, status, normalRowCellStyle);
                    row.CreateCell(5, CellType.String, localizer[item.DeviceType == DeviceType.Android ? "android" : "iOS"], normalRowCellStyle);

                    string branches = string.Join("\n", item.Branches.Select(b =>
                    {
                        var store = item.Stores.FirstOrDefault(s => s.Id == b.StoreId);
                        return $"{(isArabic ? store?.ArabicName : store?.EnglishName ?? "")} - {b?.Address ?? ""}";
                    }));

                    row.CreateCell(6, CellType.String, branches, normalRowCellStyle);
                    row.CreateCell(7, CellType.String, item.Id.CreationTime.ToString("o", CultureInfo.InvariantCulture), normalRowCellStyle);
                }

                sheet.AutoSizeColumnSafely(0, logger);
                sheet.AutoSizeColumnSafely(1, logger);
                sheet.AutoSizeColumnSafely(2, logger);
                sheet.AutoSizeColumnSafely(3, logger);
                sheet.AutoSizeColumnSafely(4, logger);
                sheet.AutoSizeColumnSafely(5, logger);
                sheet.AutoSizeColumnSafely(6, logger);
                sheet.AutoSizeColumnSafely(7, logger);

                MemoryStream reportFile = new MemoryStream();

                workbook.Write(reportFile, true);

                return new ReportResultViewModel()
                {
                    Title = localizer["employeesReport"],
                    FileName = "employees-report.xlsx",
                    MimeType = Formats.ExcelSheetMimeType,
                    File = reportFile
                };
            }
            catch (Exception ex)
            {
                logger.LogWarning(LoggingEvents.ReportsService, ex, "Error in reports service, can't get employees report data");
            }

            return null;
        }
    }
}

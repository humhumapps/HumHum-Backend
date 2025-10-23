using HumHum.Backend.ApiModels;
using HumHum.Backend.ApiModels.Clients.Orders;
using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Filters;
using HumHum.Backend.Interfaces;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using HumHum.Backend.Resources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using static HumHum.Backend.Misc.Const;

namespace HumHum.Backend.Areas.Clients.Controllers
{
    [Area("Clients")]
    [Authorize(AuthenticationSchemes = Global.ClientsScheme, Policy = Global.ClientPolicy, Roles = Global.ClientRole)]
    public class CartController : Controller
    {
        private readonly IDatabaseRepository<Client> clientsRepository;
        private readonly IDatabaseRepository<Order> ordersRepository;
        private readonly IDatabaseRepository<StoreProducts> storesProductsRepository;
        private readonly IDatabaseRepository<GrubtechBranchProducts> grubtechProductsRepository;
        private readonly IFeesCalculator fareCalculator;
        private readonly IAccountService accountService;
        private readonly IStringLocalizer<SharedResource> localizer;

        public CartController(IDatabaseRepository<Client> clientsRepository, IDatabaseRepository<Order> ordersRepository, IDatabaseRepository<StoreProducts> storesProductsRepository, IDatabaseRepository<GrubtechBranchProducts> grubtechProductsRepository, IFeesCalculator fareCalculator, IAccountService accountService, IStringLocalizer<SharedResource> localizer)
        {
            this.clientsRepository = clientsRepository;
            this.ordersRepository = ordersRepository;
            this.storesProductsRepository = storesProductsRepository;
            this.grubtechProductsRepository = grubtechProductsRepository;
            this.fareCalculator = fareCalculator;
            this.accountService = accountService;
            this.localizer = localizer;
        }

        [HttpPost]
        [AccountFilter]
        [ModelFilter]
        public async Task<JsonResult> AddToCart([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromBody] AddToCartModel Model)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Client, bool>> filter = c => c.Uid == uid;

            Client client = await clientsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckClientAccount(client);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { localizer[accountCheckResult.Message] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId orderId = new ObjectId(Model.OrderId);

            FilterDefinition<Order> orderFilter = Builders<Order>.Filter.Eq(o => o.Id, orderId);

            Order order = await ordersRepository.GetOneAsync(orderFilter);

            if (order == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new() { localizer["errorOrderNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.ClientId != client.Id)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OtherClientOrder,
                    Messages = new() { localizer["errorOtherClientOrder"] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.OrderStatus != OrderStatus.UnConfirmed)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.InvalidOrderStatus,
                    Messages = new() { localizer[Order.GetOrderStatusDescription(order.OrderStatus)] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId productId = new ObjectId(Model.ProductId);

            Product product;

            if (order.OrdersReceivingPlatform == BranchOrdersReceivingPlatform.HumHumPartnersApp)
            {
                FilterDefinition<Product> productFilter = Builders<Product>.Filter.Eq(p => p.Id, productId);

                FilterDefinition<StoreProducts> storeProductsFilter = Builders<StoreProducts>.Filter.ElemMatch(sp => sp.Products, productFilter);

                StoreProducts storeProducts = await storesProductsRepository.GetOneAsync(storeProductsFilter);

                product = storeProducts?.Products.FirstOrDefault(p => p.Id == productId);
            }
            else
            {
                FilterDefinition<GrubtechBranchProducts> grubtechProductsFilter = Builders<GrubtechBranchProducts>.Filter.Eq(g => g.BranchId, order.BranchId);

                GrubtechBranchProducts storeProducts = await grubtechProductsRepository.GetOneAsync(grubtechProductsFilter);

                DateTime nowLocal = DateTime.UtcNow.ConvertTimeFromUtc(Application.LocalTimeZoneIdentifier);
                nowLocal = DateTime.SpecifyKind(nowLocal, DateTimeKind.Utc);

                product = GrubtechUtilities.GetStoreProduct(storeProducts, productId, nowLocal.DayOfWeek);
            }

            if (product == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new() { localizer["errorProductNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            order = fareCalculator.AddProductToCart(order, product, Model);

            UpdateDefinition<Order> update = Builders<Order>.Update
                .Set(o => o.Cart, order.Cart)
                .Set(o => o.ProductsPrice, order.ProductsPrice)
                .Set(o => o.NetAmount, order.NetAmount)
                .Set(o => o.Offer, order.Offer);

            DatabaseOperationResult operation = await ordersRepository.FindAndUpdateOneAsync(orderFilter, update);

            if (operation.Result && operation.Data != null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
                    Data = operation.Data
                };
            }
            else
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { localizer["errorGeneral"] }
                };
            }

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        [ModelFilter]
        public async Task<JsonResult> UpdateCart([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromBody] UpdateCartModel Model)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Client, bool>> filter = c => c.Uid == uid;

            Client client = await clientsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckClientAccount(client);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { localizer[accountCheckResult.Message] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId orderId = new ObjectId(Model.OrderId);

            FilterDefinition<Order> orderFilter = Builders<Order>.Filter.Eq(o => o.Id, orderId);

            Order order = await ordersRepository.GetOneAsync(orderFilter);

            if (order == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new() { localizer["errorOrderNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.ClientId != client.Id)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OtherClientOrder,
                    Messages = new() { localizer["errorOtherClientOrder"] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.OrderStatus != OrderStatus.UnConfirmed)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.InvalidOrderStatus,
                    Messages = new() { localizer[Order.GetOrderStatusDescription(order.OrderStatus)] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId productCartId = new ObjectId(Model.CartProductId);

            if (!order.Cart.Any(p => p.Id == productCartId))
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.CartProductNotFound,
                    Messages = new() { localizer["errorCartProductNotFound"] },
                    Data = order
                };

                return new JsonResult(apiResponse);
            }

            ObjectId productId = new ObjectId(Model.ProductId);

            Product product;

            if (order.OrdersReceivingPlatform == BranchOrdersReceivingPlatform.HumHumPartnersApp)
            {
                FilterDefinition<Product> productFilter = Builders<Product>.Filter.Eq(p => p.Id, productId);

                FilterDefinition<StoreProducts> storeProductsFilter = Builders<StoreProducts>.Filter.ElemMatch(sp => sp.Products, productFilter);

                StoreProducts storeProducts = await storesProductsRepository.GetOneAsync(storeProductsFilter);

                product = storeProducts?.Products.FirstOrDefault(p => p.Id == productId);
            }
            else
            {
                FilterDefinition<GrubtechBranchProducts> grubtechProductsFilter = Builders<GrubtechBranchProducts>.Filter.Eq(g => g.BranchId, order.BranchId);

                GrubtechBranchProducts storeProducts = await grubtechProductsRepository.GetOneAsync(grubtechProductsFilter);

                DateTime nowLocal = DateTime.UtcNow.ConvertTimeFromUtc(Application.LocalTimeZoneIdentifier);
                nowLocal = DateTime.SpecifyKind(nowLocal, DateTimeKind.Utc);

                product = GrubtechUtilities.GetStoreProduct(storeProducts, productId, nowLocal.DayOfWeek);
            }

            if (product == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new() { localizer["errorProductNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            order = fareCalculator.UpdateCart(order, product, Model);

            UpdateDefinition<Order> update = Builders<Order>.Update
                .Set(o => o.Cart, order.Cart)
                .Set(o => o.ProductsPrice, order.ProductsPrice)
                .Set(o => o.Offer, order.Offer)
                .Set(o => o.NetAmount, order.NetAmount);

            DatabaseOperationResult operation = await ordersRepository.FindAndUpdateOneAsync(orderFilter, update);

            if (operation.Result && operation.Data != null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
                    Data = operation.Data
                };
            }
            else
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { localizer["errorGeneral"] }
                };
            }

            return new JsonResult(apiResponse);
        }

        [HttpPost]
        [AccountFilter]
        [ModelFilter]
        public async Task<JsonResult> DeleteFromCart([FromHeader(Name = Application.UidHeader)] string Uid,
            [FromBody] DeleteFromCartModel Model)
        {
            ApiResponse apiResponse;

            ObjectId uid = new ObjectId(Uid);

            Expression<Func<Client, bool>> filter = c => c.Uid == uid;

            Client client = await clientsRepository.GetOneAsync(filter);

            AccountCheckResult accountCheckResult = accountService.CheckClientAccount(client);

            if (accountCheckResult.Error)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = accountCheckResult.Code,
                    Messages = new() { localizer[accountCheckResult.Message] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId orderId = new ObjectId(Model.OrderId);

            FilterDefinition<Order> orderFilter = Builders<Order>.Filter.Eq(o => o.Id, orderId);

            Order order = await ordersRepository.GetOneAsync(orderFilter);

            if (order == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new() { localizer["errorOrderNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.ClientId != client.Id)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OtherClientOrder,
                    Messages = new() { localizer["errorOtherClientOrder"] }
                };

                return new JsonResult(apiResponse);
            }

            if (order.OrderStatus != OrderStatus.UnConfirmed)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.InvalidOrderStatus,
                    Messages = new() { localizer[Order.GetOrderStatusDescription(order.OrderStatus)] }
                };

                return new JsonResult(apiResponse);
            }

            ObjectId productCartId = new ObjectId(Model.CartProductId);

            if (!order.Cart.Any(p => p.Id == productCartId))
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.CartProductNotFound,
                    Messages = new() { localizer["errorCartProductNotFound"] },
                    Data = order
                };

                return new JsonResult(apiResponse);
            }

            ObjectId productId = new ObjectId(Model.ProductId);

            Product product;

            if (order.OrdersReceivingPlatform == BranchOrdersReceivingPlatform.HumHumPartnersApp)
            {
                FilterDefinition<Product> productFilter = Builders<Product>.Filter.Eq(p => p.Id, productId);

                FilterDefinition<StoreProducts> storeProductsFilter = Builders<StoreProducts>.Filter.ElemMatch(sp => sp.Products, productFilter);

                StoreProducts storeProducts = await storesProductsRepository.GetOneAsync(storeProductsFilter);

                product = storeProducts?.Products.FirstOrDefault(p => p.Id == productId);
            }
            else
            {
                FilterDefinition<GrubtechBranchProducts> grubtechProductsFilter = Builders<GrubtechBranchProducts>.Filter.Eq(g => g.BranchId, order.BranchId);

                GrubtechBranchProducts storeProducts = await grubtechProductsRepository.GetOneAsync(grubtechProductsFilter);

                DateTime nowLocal = DateTime.UtcNow.ConvertTimeFromUtc(Application.LocalTimeZoneIdentifier);
                nowLocal = DateTime.SpecifyKind(nowLocal, DateTimeKind.Utc);

                product = GrubtechUtilities.GetStoreProduct(storeProducts, productId, nowLocal.DayOfWeek);
            }

            if (product == null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.OrderNotFound,
                    Messages = new() { localizer["errorProductNotFound"] }
                };

                return new JsonResult(apiResponse);
            }

            order = fareCalculator.DeleteFromCart(order, product, Model);

            UpdateDefinition<Order> update = Builders<Order>.Update
                .Set(o => o.Cart, order.Cart)
                .Set(o => o.ProductsPrice, order.ProductsPrice)
                .Set(o => o.Offer, order.Offer)
                .Set(o => o.NetAmount, order.NetAmount);

            DatabaseOperationResult operation = await ordersRepository.FindAndUpdateOneAsync(orderFilter, update);

            if (operation.Result && operation.Data != null)
            {
                apiResponse = new ApiResponse()
                {
                    Error = false,
                    Code = ApiCodes.Success,
                    Data = operation.Data
                };
            }
            else
            {
                apiResponse = new ApiResponse()
                {
                    Error = true,
                    Code = ApiCodes.UnknownError,
                    Messages = new() { localizer["errorGeneral"] }
                };
            }

            return new JsonResult(apiResponse);
        }
    }
}

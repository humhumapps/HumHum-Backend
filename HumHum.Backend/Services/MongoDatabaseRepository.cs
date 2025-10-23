using HumHum.Backend.DataModels;
using HumHum.Backend.Extensions;
using HumHum.Backend.Misc;
using HumHum.Backend.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.Linq;
using System;
using System.Threading.Tasks;

namespace HumHum.Backend.Services
{
    public class MongoDatabaseRepository
    {
        private readonly IMongoDatabase database;
        private readonly ILogger logger;

        public IMongoDatabase Database { get { return database; } }

        public IMongoCollection<Admin> Admins => database.GetCollection<Admin>();

        public IMongoCollection<AdminNotification> AdminsNotifications => database.GetCollection<AdminNotification>();

        public IMongoCollection<Advertisement> Advertisements => database.GetCollection<Advertisement>();

        public IMongoCollection<ApiKey> ApiKeys => database.GetCollection<ApiKey>();

        public IMongoCollection<Branch> Branches => database.GetCollection<Branch>();

        public IMongoCollection<Captain> Captains => database.GetCollection<Captain>();

        public IMongoCollection<CaptainAccountDeletionReason> CaptainAccountDeletionReasons => database.GetCollection<CaptainAccountDeletionReason>();

        public IMongoCollection<CaptainAttendanceRecord> CaptainsAttendanceRecords => database.GetCollection<CaptainAttendanceRecord>();

        public IMongoCollection<CaptainDirectPayout> CaptainsDirectPayouts => database.GetCollection<CaptainDirectPayout>();

        public IMongoCollection<CaptainDocumentCategory> CaptainsDocumentsCategories => database.GetCollection<CaptainDocumentCategory>();

        public IMongoCollection<CaptainDue> CaptainsDues => database.GetCollection<CaptainDue>();

        public IMongoCollection<CaptainNotification> CaptainsNotifications => database.GetCollection<CaptainNotification>();

        public IMongoCollection<CaptainOrderCancellationReason> CaptainOrderCancellationReasons => database.GetCollection<CaptainOrderCancellationReason>();

        public IMongoCollection<CaptainPayment> CaptainsPayments => database.GetCollection<CaptainPayment>();

        public IMongoCollection<CaptainPaymentCard> CaptainsPaymentsCards => database.GetCollection<CaptainPaymentCard>();

        public IMongoCollection<CaptainRating> CaptainsRatings => database.GetCollection<CaptainRating>();

        public IMongoCollection<CaptainSupportTicket> CaptainsSupportTickets => database.GetCollection<CaptainSupportTicket>();

        public IMongoCollection<CaptainSupportTicketCategory> CaptainSupportTicketCategories => database.GetCollection<CaptainSupportTicketCategory>();

        public IMongoCollection<Company> Companies => database.GetCollection<Company>();

        public IMongoCollection<CompanyDue> CompaniesDues => database.GetCollection<CompanyDue>();

        public IMongoCollection<CompanyPayment> CompaniesPayments => database.GetCollection<CompanyPayment>();

        public IMongoCollection<City> Cities => database.GetCollection<City>();

        public IMongoCollection<Client> Clients => database.GetCollection<Client>();

        public IMongoCollection<ClientAccountDeletionReason> ClientAccountDeletionReasons => database.GetCollection<ClientAccountDeletionReason>();

        public IMongoCollection<ClientDue> ClientsDues => database.GetCollection<ClientDue>();

        public IMongoCollection<ClientNotification> ClientsNotifications => database.GetCollection<ClientNotification>();

        public IMongoCollection<ClientOrderCancellationReason> ClientOrderCancellationReasons => database.GetCollection<ClientOrderCancellationReason>();

        public IMongoCollection<ClientPayment> ClientsPayments => database.GetCollection<ClientPayment>();

        public IMongoCollection<ClientPaymentCard> ClientsPaymentsCards => database.GetCollection<ClientPaymentCard>();

        public IMongoCollection<ClientRating> ClientsRatings => database.GetCollection<ClientRating>();

        public IMongoCollection<ClientSupportTicket> ClientsSupportTickets => database.GetCollection<ClientSupportTicket>();

        public IMongoCollection<ClientSupportTicketCategory> ClientSupportTicketCategories => database.GetCollection<ClientSupportTicketCategory>();

        public IMongoCollection<Coupon> Coupons => database.GetCollection<Coupon>();

        public IMongoCollection<Employee> Employees => database.GetCollection<Employee>();

        public IMongoCollection<EmployeeSupportChat> EmployeesSupportChats => database.GetCollection<EmployeeSupportChat>();

        public IMongoCollection<GrubtechBranchProducts> GrubtechBranchesProducts => database.GetCollection<GrubtechBranchProducts>();

        public IMongoCollection<Offer> Offers => database.GetCollection<Offer>();

        public IMongoCollection<Order> Orders => database.GetCollection<Order>();

        public IMongoCollection<OrderChat> OrdersChats => database.GetCollection<OrderChat>();

        public IMongoCollection<Store> Stores => database.GetCollection<Store>();

        public IMongoCollection<StoreCategory> StoresCategories => database.GetCollection<StoreCategory>();

        public IMongoCollection<StoreDue> StoresDues => database.GetCollection<StoreDue>();

        public IMongoCollection<StorePayment> StoresPayments => database.GetCollection<StorePayment>();

        public IMongoCollection<StoreProducts> StoresProducts => database.GetCollection<StoreProducts>();

        public IMongoCollection<StoreRating> StoresRatings => database.GetCollection<StoreRating>();

        public IMongoCollection<RecycleBin> RecycleBin => database.GetCollection<RecycleBin>();

        public IMongoCollection<TaxIncome> TaxesIncomes => database.GetCollection<TaxIncome>();

        public IMongoCollection<VehicleBrand> VehiclesBrands => database.GetCollection<VehicleBrand>();

        public IMongoCollection<WorkScheduleCategory> WorkScheduleCategories => database.GetCollection<WorkScheduleCategory>();

        public MongoDatabaseRepository(IOptions<MongoConnectionSettings> settingsOptions, ILogger logger)
        {
            this.logger = logger;

            try
            {
                var settings = settingsOptions.Value;

                var clientSettings = MongoClientSettings.FromConnectionString(settings.Url);
                clientSettings.LinqProvider = LinqProvider.V2;

                var client = new MongoClient(clientSettings);

                database = client.GetDatabase(settings.Database);
            }
            catch (Exception ex)
            {
                logger.LogCritical(LoggingEvents.DatabaseIsDown, ex, "Can not access Mongo Database server.");
            }
        }

        public async Task InstallAsync(Admin admin)
        {
            await CreateCollectionsAsync();

            //var options = new CreateIndexOptions() { Unique = true, Sparse = true,  };

            //Admins Indexes
            var adminMobileNumberIndex = new IndexKeysDefinitionBuilder<Admin>().Ascending(a => a.MobileNumber);
            var adminMobileNumberIndexModel = new CreateIndexModel<Admin>(adminMobileNumberIndex, new CreateIndexOptions<Admin>()
            {
                Unique = true,
                Name = Admin.MobileNumberUniqueIndex,
                PartialFilterExpression = Builders<Admin>.Filter.Type(a => a.MobileNumber, BsonType.String)
            });

            var adminEmailIndex = new IndexKeysDefinitionBuilder<Admin>().Ascending(a => a.Email);
            var adminEmailIndexModel = new CreateIndexModel<Admin>(adminEmailIndex, new CreateIndexOptions<Admin>()
            {
                Unique = true,
                Name = Admin.EmailUniqueIndex,
                PartialFilterExpression = Builders<Admin>.Filter.Type(a => a.Email, BsonType.String)
            });

            await Admins.Indexes.CreateIndexesIfNotExistAsync(new CreateIndexModel<Admin>[]
            {
                adminMobileNumberIndexModel, adminEmailIndexModel
            }, logger);

            //Api Keys Indexes
            var apiKeyIndex = new IndexKeysDefinitionBuilder<ApiKey>().Ascending(ak => ak.Key);
            var apiKeyIndexModel = new CreateIndexModel<ApiKey>(apiKeyIndex, new CreateIndexOptions<ApiKey>()
            {
                Unique = true,
                Name = ApiKey.KeyUniqueIndex,
                PartialFilterExpression = Builders<ApiKey>.Filter.Type(ak => ak.Key, BsonType.String)
            });

            //Branches Indexes
            var branchLocationIndex = new IndexKeysDefinitionBuilder<Branch>().Geo2DSphere(b => b.Location);
            var branchLocationIndexModel = new CreateIndexModel<Branch>(branchLocationIndex);

            var branchExternalIdNumberIndex = new IndexKeysDefinitionBuilder<Branch>().Ascending(b => b.ExternalBranchId);
            var branchExternalIdNumberIndexModel = new CreateIndexModel<Branch>(branchExternalIdNumberIndex, new CreateIndexOptions<Branch>()
            {
                Unique = true,
                Name = Branch.ExternalBranchIdUniqueIndex,
                PartialFilterExpression = Builders<Branch>.Filter.Type(b => b.ExternalBranchId, BsonType.String)
            });

            await Branches.Indexes.CreateIndexesIfNotExistAsync(new CreateIndexModel<Branch>[]
            {
                branchLocationIndexModel, branchExternalIdNumberIndexModel
            }, logger);

            //Captains Indexes
            var captainMobileNumberIndex = new IndexKeysDefinitionBuilder<Captain>().Ascending(c => c.MobileNumber);
            var captainMobileNumberIndexModel = new CreateIndexModel<Captain>(captainMobileNumberIndex, new CreateIndexOptions<Captain>()
            {
                Unique = true,
                Name = Captain.MobileNumberUniqueIndex,
                PartialFilterExpression = Builders<Captain>.Filter.Type(c => c.MobileNumber, BsonType.String)
            });

            var captainEmailIndex = new IndexKeysDefinitionBuilder<Captain>().Ascending(c => c.Email);
            var captainEmailIndexModel = new CreateIndexModel<Captain>(captainEmailIndex, new CreateIndexOptions<Captain>()
            {
                Unique = true,
                Name = Captain.EmailUniqueIndex,
                PartialFilterExpression = Builders<Captain>.Filter.Type(c => c.Email, BsonType.String)
            });

            var captainIdNumberIndex = new IndexKeysDefinitionBuilder<Captain>().Ascending(c => c.IdNumber);
            var captainIdNumberIndexModel = new CreateIndexModel<Captain>(captainIdNumberIndex, new CreateIndexOptions<Captain>()
            {
                Unique = true,
                Name = Captain.IdNumberUniqueIndex,
                PartialFilterExpression = Builders<Captain>.Filter.Type(c => c.IdNumber, BsonType.String)
            });

            var captainLocationIndex = new IndexKeysDefinitionBuilder<Captain>().Geo2DSphere(c => c.Location);
            var captainLocationIndexModel = new CreateIndexModel<Captain>(captainLocationIndex);

            await Captains.Indexes.CreateIndexesIfNotExistAsync(new CreateIndexModel<Captain>[]
            {
                captainMobileNumberIndexModel, captainEmailIndexModel, captainIdNumberIndexModel, captainLocationIndexModel
            }, logger);

            //Captains Accounts Deletion Reasons Indexes
            var captainAccountDeletionReasonArabicNameIndex = new IndexKeysDefinitionBuilder<CaptainAccountDeletionReason>().Ascending(ca => ca.ArabicName);
            var captainAccountDeletionReasonArabicNameIndexModel = new CreateIndexModel<CaptainAccountDeletionReason>(captainAccountDeletionReasonArabicNameIndex, new CreateIndexOptions<CaptainAccountDeletionReason>()
            {
                Unique = true,
                Name = CaptainAccountDeletionReason.ArabicNameUniqueIndex,
                PartialFilterExpression = Builders<CaptainAccountDeletionReason>.Filter.Type(ca => ca.ArabicName, BsonType.String)
            });

            var captainAccountDeletionReasonEnglishNameIndex = new IndexKeysDefinitionBuilder<CaptainAccountDeletionReason>().Ascending(ca => ca.EnglishName);
            var captainAccountDeletionReasonEnglishNameIndexModel = new CreateIndexModel<CaptainAccountDeletionReason>(captainAccountDeletionReasonEnglishNameIndex, new CreateIndexOptions<CaptainAccountDeletionReason>()
            {
                Unique = true,
                Name = CaptainAccountDeletionReason.EnglishNameUniqueIndex,
                PartialFilterExpression = Builders<CaptainAccountDeletionReason>.Filter.Type(ca => ca.EnglishName, BsonType.String)
            });

            await CaptainAccountDeletionReasons.Indexes.CreateIndexesIfNotExistAsync(new CreateIndexModel<CaptainAccountDeletionReason>[]
            {
                captainAccountDeletionReasonArabicNameIndexModel, captainAccountDeletionReasonEnglishNameIndexModel
            }, logger);

            //Captains Direct Payouts Indexes
            var captainsDirectPayoutsSerialNumberIndex = new IndexKeysDefinitionBuilder<CaptainDirectPayout>().Ascending(cp => cp.SerialNumber);
            var captainsDirectPayoutsSerialNumberIndexModel = new CreateIndexModel<CaptainDirectPayout>(captainsDirectPayoutsSerialNumberIndex, new CreateIndexOptions<CaptainDirectPayout>()
            {
                Unique = true,
                Name = CaptainDirectPayout.SerialNumberUniqueIndex,
                PartialFilterExpression = Builders<CaptainDirectPayout>.Filter.Type(cp => cp.SerialNumber, BsonType.String)
            });

            await CaptainsDirectPayouts.Indexes.CreateIndexIfNotExistsAsync(captainsDirectPayoutsSerialNumberIndexModel, logger);

            //Captains Documents Categories Indexes
            var documentCategoryArabicNameIndex = new IndexKeysDefinitionBuilder<CaptainDocumentCategory>().Ascending(c => c.ArabicName);
            var documentCategoryArabicNameIndexModel = new CreateIndexModel<CaptainDocumentCategory>(documentCategoryArabicNameIndex, new CreateIndexOptions<CaptainDocumentCategory>()
            {
                Unique = true,
                Name = CaptainDocumentCategory.ArabicNameUniqueIndex,
                PartialFilterExpression = Builders<CaptainDocumentCategory>.Filter.Type(cd => cd.ArabicName, BsonType.String)
            });

            var documentCategoryNameIndex = new IndexKeysDefinitionBuilder<CaptainDocumentCategory>().Ascending(s => s.EnglishName);
            var documentCategoryNameIndexModel = new CreateIndexModel<CaptainDocumentCategory>(documentCategoryNameIndex, new CreateIndexOptions<CaptainDocumentCategory>()
            {
                Unique = true,
                Name = CaptainDocumentCategory.EnglishNameUniqueIndex,
                PartialFilterExpression = Builders<CaptainDocumentCategory>.Filter.Type(cd => cd.EnglishName, BsonType.String)
            });

            await CaptainsDocumentsCategories.Indexes.CreateIndexesIfNotExistAsync(new CreateIndexModel<CaptainDocumentCategory>[]
            {
                documentCategoryArabicNameIndexModel, documentCategoryNameIndexModel
            }, logger);

            //Captains Dues Indexes
            var captainsDueSerialNumberIndex = new IndexKeysDefinitionBuilder<CaptainDue>().Ascending(cd => cd.SerialNumber);
            var captainsDueSerialNumberIndexModel = new CreateIndexModel<CaptainDue>(captainsDueSerialNumberIndex, new CreateIndexOptions<CaptainDue>()
            {
                Unique = true,
                Name = CaptainDue.SerialNumberUniqueIndex,
                PartialFilterExpression = Builders<CaptainDue>.Filter.Type(cd => cd.SerialNumber, BsonType.String)
            });

            await CaptainsDues.Indexes.CreateIndexIfNotExistsAsync(captainsDueSerialNumberIndexModel, logger);

            //Captains Orders Cancellation Reasons Indexes
            var captainOrderCancellationReasonArabicNameIndex = new IndexKeysDefinitionBuilder<CaptainOrderCancellationReason>().Ascending(co => co.ArabicName);
            var captainOrderCancellationReasonArabicNameIndexModel = new CreateIndexModel<CaptainOrderCancellationReason>(captainOrderCancellationReasonArabicNameIndex, new CreateIndexOptions<CaptainOrderCancellationReason>()
            {
                Unique = true,
                Name = CaptainOrderCancellationReason.ArabicNameUniqueIndex,
                PartialFilterExpression = Builders<CaptainOrderCancellationReason>.Filter.Type(co => co.ArabicName, BsonType.String)
            });

            var captainOrderCancellationReasonEnglishNameIndex = new IndexKeysDefinitionBuilder<CaptainOrderCancellationReason>().Ascending(co => co.EnglishName);
            var captainOrderCancellationReasonEnglishNameIndexModel = new CreateIndexModel<CaptainOrderCancellationReason>(captainOrderCancellationReasonEnglishNameIndex, new CreateIndexOptions<CaptainOrderCancellationReason>()
            {
                Unique = true,
                Name = CaptainOrderCancellationReason.EnglishNameUniqueIndex,
                PartialFilterExpression = Builders<CaptainOrderCancellationReason>.Filter.Type(co => co.EnglishName, BsonType.String)
            });

            await CaptainOrderCancellationReasons.Indexes.CreateIndexesIfNotExistAsync(new CreateIndexModel<CaptainOrderCancellationReason>[]
            {
                captainOrderCancellationReasonArabicNameIndexModel, captainOrderCancellationReasonEnglishNameIndexModel
            }, logger);

            //Captains Payments Indexes
            var captainsPaymentSerialNumberIndex = new IndexKeysDefinitionBuilder<CaptainPayment>().Ascending(cp => cp.SerialNumber);
            var captainsPaymentSerialNumberIndexModel = new CreateIndexModel<CaptainPayment>(captainsPaymentSerialNumberIndex, new CreateIndexOptions<CaptainPayment>()
            {
                Unique = true,
                Name = CaptainPayment.SerialNumberUniqueIndex,
                PartialFilterExpression = Builders<CaptainPayment>.Filter.Type(cp => cp.SerialNumber, BsonType.String)
            });

            await CaptainsPayments.Indexes.CreateIndexIfNotExistsAsync(captainsPaymentSerialNumberIndexModel, logger);

            //Captains Ratings Indexes
            var captainsRatingOrderIdIndex = new IndexKeysDefinitionBuilder<CaptainRating>().Ascending(cr => cr.OrderId);
            var captainsRatingOrderIdIndexModel = new CreateIndexModel<CaptainRating>(captainsRatingOrderIdIndex, new CreateIndexOptions<CaptainRating>()
            {
                Unique = true,
                Name = CaptainRating.OrderIdUniqueIndex
            });

            await CaptainsRatings.Indexes.CreateIndexIfNotExistsAsync(captainsRatingOrderIdIndexModel, logger);

            //Captains Support Tickets Indexes
            var captainsSupportTicketSerialNumberIndex = new IndexKeysDefinitionBuilder<CaptainSupportTicket>().Ascending(cs => cs.SerialNumber);
            var captainsSupportTicketSerialNumberIndexModel = new CreateIndexModel<CaptainSupportTicket>(captainsSupportTicketSerialNumberIndex, new CreateIndexOptions<CaptainSupportTicket>()
            {
                Unique = true,
                Name = CaptainSupportTicket.SerialNumberUniqueIndex,
                PartialFilterExpression = Builders<CaptainSupportTicket>.Filter.Type(cs => cs.SerialNumber, BsonType.String)
            });

            await CaptainsSupportTickets.Indexes.CreateIndexIfNotExistsAsync(captainsSupportTicketSerialNumberIndexModel, logger);

            //Captains Support Ticket Categories Indexes
            var captainSupportTicketCategoryArabicNameIndex = new IndexKeysDefinitionBuilder<CaptainSupportTicketCategory>().Ascending(cs => cs.ArabicName);
            var captainSupportTicketCategoryArabicNameIndexModel = new CreateIndexModel<CaptainSupportTicketCategory>(captainSupportTicketCategoryArabicNameIndex, new CreateIndexOptions<CaptainSupportTicketCategory>()
            {
                Unique = true,
                Name = CaptainSupportTicketCategory.ArabicNameUniqueIndex,
                PartialFilterExpression = Builders<CaptainSupportTicketCategory>.Filter.Type(cs => cs.ArabicName, BsonType.String)
            });

            var captainSupportTicketCategoryEnglishNameIndex = new IndexKeysDefinitionBuilder<CaptainSupportTicketCategory>().Ascending(cs => cs.EnglishName);
            var captainSupportTicketCategoryEnglishNameIndexModel = new CreateIndexModel<CaptainSupportTicketCategory>(captainSupportTicketCategoryEnglishNameIndex, new CreateIndexOptions<CaptainSupportTicketCategory>()
            {
                Unique = true,
                Name = CaptainSupportTicketCategory.EnglishNameUniqueIndex,
                PartialFilterExpression = Builders<CaptainSupportTicketCategory>.Filter.Type(cs => cs.EnglishName, BsonType.String)
            });

            await CaptainSupportTicketCategories.Indexes.CreateIndexesIfNotExistAsync(new CreateIndexModel<CaptainSupportTicketCategory>[]
            {
                captainSupportTicketCategoryArabicNameIndexModel, captainSupportTicketCategoryEnglishNameIndexModel
            }, logger);

            //Cities Indexes
            var cityArabicNameIndex = new IndexKeysDefinitionBuilder<City>().Ascending(c => c.ArabicName);
            var cityArabicNameIndexModel = new CreateIndexModel<City>(cityArabicNameIndex, new CreateIndexOptions<City>()
            {
                Unique = true,
                Name = City.ArabicNameUniqueIndex,
                PartialFilterExpression = Builders<City>.Filter.Type(c => c.ArabicName, BsonType.String)
            });

            var cityEnglishNameIndex = new IndexKeysDefinitionBuilder<City>().Ascending(c => c.EnglishName);
            var cityEnglishNameIndexModel = new CreateIndexModel<City>(cityEnglishNameIndex, new CreateIndexOptions<City>()
            {
                Unique = true,
                Name = City.EnglishNameUniqueIndex,
                PartialFilterExpression = Builders<City>.Filter.Type(c => c.EnglishName, BsonType.String)
            });

            var cityServiceZoneIndex = new IndexKeysDefinitionBuilder<City>().Geo2DSphere(c => c.ServiceZone);
            var cityServiceZoneIndexModel = new CreateIndexModel<City>(cityServiceZoneIndex);

            await Cities.Indexes.CreateIndexesIfNotExistAsync(new CreateIndexModel<City>[]
            {
                cityArabicNameIndexModel, cityEnglishNameIndexModel, cityServiceZoneIndexModel
            }, logger);

            //Clients Indexes
            var clientMobileNumberIndex = new IndexKeysDefinitionBuilder<Client>().Ascending(c => c.MobileNumber);
            var clientMobileNumberIndexModel = new CreateIndexModel<Client>(clientMobileNumberIndex, new CreateIndexOptions<Client>()
            {
                Unique = true,
                Name = Client.MobileNumberUniqueIndex,
                PartialFilterExpression = Builders<Client>.Filter.Type(c => c.MobileNumber, BsonType.String)
            });

            var clientEmailIndex = new IndexKeysDefinitionBuilder<Client>().Ascending(c => c.Email);
            var clientEmailIndexModel = new CreateIndexModel<Client>(clientEmailIndex, new CreateIndexOptions<Client>()
            {
                Unique = true,
                Name = Client.EmailUniqueIndex,
                PartialFilterExpression = Builders<Client>.Filter.Type(c => c.Email, BsonType.String)
            });

            await Clients.Indexes.CreateIndexesIfNotExistAsync(new CreateIndexModel<Client>[]
            {
                clientMobileNumberIndexModel, clientEmailIndexModel
            }, logger);

            //Clients Accounts Deletion Reasons Indexes
            var clientAccountDeletionReasonArabicNameIndex = new IndexKeysDefinitionBuilder<ClientAccountDeletionReason>().Ascending(ca => ca.ArabicName);
            var clientAccountDeletionReasonArabicNameIndexModel = new CreateIndexModel<ClientAccountDeletionReason>(clientAccountDeletionReasonArabicNameIndex, new CreateIndexOptions<ClientAccountDeletionReason>()
            {
                Unique = true,
                Name = ClientAccountDeletionReason.ArabicNameUniqueIndex,
                PartialFilterExpression = Builders<ClientAccountDeletionReason>.Filter.Type(ca => ca.ArabicName, BsonType.String)
            });

            var clientAccountDeletionReasonEnglishNameIndex = new IndexKeysDefinitionBuilder<ClientAccountDeletionReason>().Ascending(ca => ca.EnglishName);
            var clientAccountDeletionReasonEnglishNameIndexModel = new CreateIndexModel<ClientAccountDeletionReason>(clientAccountDeletionReasonEnglishNameIndex, new CreateIndexOptions<ClientAccountDeletionReason>()
            {
                Unique = true,
                Name = ClientAccountDeletionReason.EnglishNameUniqueIndex,
                PartialFilterExpression = Builders<ClientAccountDeletionReason>.Filter.Type(ca => ca.EnglishName, BsonType.String)
            });

            await ClientAccountDeletionReasons.Indexes.CreateIndexesIfNotExistAsync(new CreateIndexModel<ClientAccountDeletionReason>[]
            {
                clientAccountDeletionReasonArabicNameIndexModel, clientAccountDeletionReasonEnglishNameIndexModel
            }, logger);

            //Clients Dues Indexes
            var clientsDueSerialNumberIndex = new IndexKeysDefinitionBuilder<ClientDue>().Ascending(cd => cd.SerialNumber);
            var clientsDueSerialNumberIndexModel = new CreateIndexModel<ClientDue>(clientsDueSerialNumberIndex, new CreateIndexOptions<ClientDue>()
            {
                Unique = true,
                Name = ClientDue.SerialNumberUniqueIndex,
                PartialFilterExpression = Builders<ClientDue>.Filter.Type(cd => cd.SerialNumber, BsonType.String)
            });

            await ClientsDues.Indexes.CreateIndexIfNotExistsAsync(clientsDueSerialNumberIndexModel, logger);

            //Clients Orders Cancellation Reasons Indexes
            var clientOrderCancellationReasonArabicNameIndex = new IndexKeysDefinitionBuilder<ClientOrderCancellationReason>().Ascending(co => co.ArabicName);
            var clientOrderCancellationReasonArabicNameIndexModel = new CreateIndexModel<ClientOrderCancellationReason>(clientOrderCancellationReasonArabicNameIndex, new CreateIndexOptions<ClientOrderCancellationReason>()
            {
                Unique = true,
                Name = ClientOrderCancellationReason.ArabicNameUniqueIndex,
                PartialFilterExpression = Builders<ClientOrderCancellationReason>.Filter.Type(co => co.ArabicName, BsonType.String)
            });

            var clientOrderCancellationReasonEnglishNameIndex = new IndexKeysDefinitionBuilder<ClientOrderCancellationReason>().Ascending(co => co.EnglishName);
            var clientOrderCancellationReasonEnglishNameIndexModel = new CreateIndexModel<ClientOrderCancellationReason>(clientOrderCancellationReasonEnglishNameIndex, new CreateIndexOptions<ClientOrderCancellationReason>()
            {
                Unique = true,
                Name = ClientOrderCancellationReason.EnglishNameUniqueIndex,
                PartialFilterExpression = Builders<ClientOrderCancellationReason>.Filter.Type(co => co.EnglishName, BsonType.String)
            });

            await ClientOrderCancellationReasons.Indexes.CreateIndexesIfNotExistAsync(new CreateIndexModel<ClientOrderCancellationReason>[]
            {
                clientOrderCancellationReasonArabicNameIndexModel, clientOrderCancellationReasonEnglishNameIndexModel
            }, logger);

            //Clients Payments Indexes
            var clientsPaymentSerialNumberIndex = new IndexKeysDefinitionBuilder<ClientPayment>().Ascending(cp => cp.SerialNumber);
            var clientsPaymentSerialNumberIndexModel = new CreateIndexModel<ClientPayment>(clientsPaymentSerialNumberIndex, new CreateIndexOptions<ClientPayment>()
            {
                Unique = true,
                Name = ClientPayment.SerialNumberUniqueIndex,
                PartialFilterExpression = Builders<ClientPayment>.Filter.Type(cp => cp.SerialNumber, BsonType.String)
            });

            await ClientsPayments.Indexes.CreateIndexIfNotExistsAsync(clientsPaymentSerialNumberIndexModel, logger);

            //Clients Ratings Indexes
            var clientsRatingOrderIdIndex = new IndexKeysDefinitionBuilder<ClientRating>().Ascending(cr => cr.OrderId);
            var clientsRatingOrderIdIndexModel = new CreateIndexModel<ClientRating>(clientsRatingOrderIdIndex, new CreateIndexOptions<ClientRating>()
            {
                Unique = true,
                Name = ClientRating.OrderIdUniqueIndex,
            });

            await ClientsRatings.Indexes.CreateIndexIfNotExistsAsync(clientsRatingOrderIdIndexModel, logger);

            //Clients Support Tickets Indexes
            var clientsSupportTicketSerialNumberIndex = new IndexKeysDefinitionBuilder<ClientSupportTicket>().Ascending(cs => cs.SerialNumber);
            var clientsSupportTicketSerialNumberIndexModel = new CreateIndexModel<ClientSupportTicket>(clientsSupportTicketSerialNumberIndex, new CreateIndexOptions<ClientSupportTicket>()
            {
                Unique = true,
                Name = ClientSupportTicket.SerialNumberUniqueIndex,
                PartialFilterExpression = Builders<ClientSupportTicket>.Filter.Type(cs => cs.SerialNumber, BsonType.String)
            });

            await ClientsSupportTickets.Indexes.CreateIndexIfNotExistsAsync(clientsSupportTicketSerialNumberIndexModel, logger);

            //Clients Support Ticket Categories Indexes
            var clientSupportTicketCategoryArabicNameIndex = new IndexKeysDefinitionBuilder<ClientSupportTicketCategory>().Ascending(cs => cs.ArabicName);
            var clientSupportTicketCategoryArabicNameIndexModel = new CreateIndexModel<ClientSupportTicketCategory>(clientSupportTicketCategoryArabicNameIndex, new CreateIndexOptions<ClientSupportTicketCategory>()
            {
                Unique = true,
                Name = ClientSupportTicketCategory.ArabicNameUniqueIndex,
                PartialFilterExpression = Builders<ClientSupportTicketCategory>.Filter.Type(cs => cs.ArabicName, BsonType.String)
            });

            var clientSupportTicketCategoryEnglishNameIndex = new IndexKeysDefinitionBuilder<ClientSupportTicketCategory>().Ascending(cs => cs.EnglishName);
            var clientSupportTicketCategoryEnglishNameIndexModel = new CreateIndexModel<ClientSupportTicketCategory>(clientSupportTicketCategoryEnglishNameIndex, new CreateIndexOptions<ClientSupportTicketCategory>()
            {
                Unique = true,
                Name = ClientSupportTicketCategory.EnglishNameUniqueIndex,
                PartialFilterExpression = Builders<ClientSupportTicketCategory>.Filter.Type(cs => cs.EnglishName, BsonType.String)
            });

            await ClientSupportTicketCategories.Indexes.CreateIndexesIfNotExistAsync(new CreateIndexModel<ClientSupportTicketCategory>[]
            {
                clientSupportTicketCategoryArabicNameIndexModel, clientSupportTicketCategoryEnglishNameIndexModel
            }, logger);

            //Companies Indexes
            var companyNameIndex = new IndexKeysDefinitionBuilder<Company>().Ascending(c => c.Name);
            var companyNameIndexModel = new CreateIndexModel<Company>(companyNameIndex, new CreateIndexOptions<Company>()
            {
                Unique = true,
                Name = Company.NameUniqueIndex,
                PartialFilterExpression = Builders<Company>.Filter.Type(c => c.Name, BsonType.String)
            });

            var companyMobileNumberIndex = new IndexKeysDefinitionBuilder<Company>().Ascending(c => c.ManagerMobileNumber);
            var companyMobileNumberIndexModel = new CreateIndexModel<Company>(companyMobileNumberIndex, new CreateIndexOptions<Company>()
            {
                Unique = true,
                Name = Company.ManagerMobileNumberUniqueIndex,
                PartialFilterExpression = Builders<Company>.Filter.Type(c => c.ManagerMobileNumber, BsonType.String)
            });

            var companyEmailIndex = new IndexKeysDefinitionBuilder<Company>().Ascending(c => c.ManagerEmail);
            var companyEmailIndexModel = new CreateIndexModel<Company>(companyEmailIndex, new CreateIndexOptions<Company>()
            {
                Unique = true,
                Name = Company.ManagerEmailUniqueIndex,
                PartialFilterExpression = Builders<Company>.Filter.Type(c => c.ManagerEmail, BsonType.String)
            });

            await Companies.Indexes.CreateIndexesIfNotExistAsync(new CreateIndexModel<Company>[]
            {
                companyNameIndexModel, companyMobileNumberIndexModel, companyEmailIndexModel
            }, logger);

            //Companies Dues Indexes
            var companiesDueSerialNumberIndex = new IndexKeysDefinitionBuilder<CompanyDue>().Ascending(cd => cd.SerialNumber);
            var companiesDueSerialNumberIndexModel = new CreateIndexModel<CompanyDue>(companiesDueSerialNumberIndex, new CreateIndexOptions<CompanyDue>()
            {
                Unique = true,
                Name = CompanyDue.SerialNumberUniqueIndex,
                PartialFilterExpression = Builders<CompanyDue>.Filter.Type(cd => cd.SerialNumber, BsonType.String)
            });

            await CompaniesDues.Indexes.CreateIndexIfNotExistsAsync(companiesDueSerialNumberIndexModel, logger);

            //Companies Payments Indexes
            var companiesPaymentSerialNumberIndex = new IndexKeysDefinitionBuilder<CompanyPayment>().Ascending(cp => cp.SerialNumber);
            var companiesPaymentSerialNumberIndexModel = new CreateIndexModel<CompanyPayment>(companiesPaymentSerialNumberIndex, new CreateIndexOptions<CompanyPayment>()
            {
                Unique = true,
                Name = CompanyPayment.SerialNumberUniqueIndex,
                PartialFilterExpression = Builders<CompanyPayment>.Filter.Type(cp => cp.SerialNumber, BsonType.String)
            });

            await CompaniesPayments.Indexes.CreateIndexIfNotExistsAsync(companiesPaymentSerialNumberIndexModel, logger);

            //Coupons Indexes
            var couponSerialNumberIndex = new IndexKeysDefinitionBuilder<Coupon>().Ascending(c => c.SerialNumber);
            var couponSerialNumberIndexModel = new CreateIndexModel<Coupon>(couponSerialNumberIndex, new CreateIndexOptions<Coupon>()
            {
                Unique = true,
                Name = Coupon.SerialNumberUniqueIndex,
                PartialFilterExpression = Builders<Coupon>.Filter.Type(c => c.SerialNumber, BsonType.String)
            });

            await Coupons.Indexes.CreateIndexIfNotExistsAsync(couponSerialNumberIndexModel, logger);

            //Employees Indexes
            var employeeUsernameIndex = new IndexKeysDefinitionBuilder<Employee>().Ascending(e => e.Username);
            var employeeUsernameIndexModel = new CreateIndexModel<Employee>(employeeUsernameIndex, new CreateIndexOptions<Employee>()
            {
                Unique = true,
                Name = Employee.UsernameUniqueIndex,
                PartialFilterExpression = Builders<Employee>.Filter.Type(e => e.Username, BsonType.String)
            });

            var employeeMobileNumberIndex = new IndexKeysDefinitionBuilder<Employee>().Ascending(e => e.MobileNumber);
            var employeeMobileNumberIndexModel = new CreateIndexModel<Employee>(employeeMobileNumberIndex, new CreateIndexOptions<Employee>()
            {
                Unique = true,
                Name = Employee.MobileNumberUniqueIndex,
                PartialFilterExpression = Builders<Employee>.Filter.Type(e => e.MobileNumber, BsonType.String)
            });

            var employeeEmailIndex = new IndexKeysDefinitionBuilder<Employee>().Ascending(e => e.Email);
            var employeeEmailIndexModel = new CreateIndexModel<Employee>(employeeEmailIndex, new CreateIndexOptions<Employee>()
            {
                Unique = true,
                Name = Employee.EmailUniqueIndex,
                PartialFilterExpression = Builders<Employee>.Filter.Type(e => e.Email, BsonType.String)
            });

            await Employees.Indexes.CreateIndexesIfNotExistAsync(new CreateIndexModel<Employee>[]
            {
                employeeUsernameIndexModel, employeeMobileNumberIndexModel, employeeEmailIndexModel
            }, logger);

            //Employees Support Chats Indexes
            var employeesSupportChatEmployeeIdIndex = new IndexKeysDefinitionBuilder<EmployeeSupportChat>().Ascending(es => es.EmployeeId);
            var employeesSupportChatEmployeeIdIndexModel = new CreateIndexModel<EmployeeSupportChat>(employeesSupportChatEmployeeIdIndex, new CreateIndexOptions<EmployeeSupportChat>()
            {
                Unique = true,
                Name = EmployeeSupportChat.EmployeeIdUniqueIndex,
                PartialFilterExpression = Builders<EmployeeSupportChat>.Filter.Type(es => es.EmployeeId, BsonType.ObjectId)
            });

            await EmployeesSupportChats.Indexes.CreateIndexIfNotExistsAsync(employeesSupportChatEmployeeIdIndexModel, logger);

            //Orders Indexes
            var orderSerialNumberIndex = new IndexKeysDefinitionBuilder<Order>().Ascending(o => o.SerialNumber);
            var orderSerialNumberIndexModel = new CreateIndexModel<Order>(orderSerialNumberIndex, new CreateIndexOptions<Order>()
            {
                Unique = true,
                Name = Order.SerialNumberUniqueIndex,
                PartialFilterExpression = Builders<Order>.Filter.Type(o => o.SerialNumber, BsonType.String)
            });

            var orderPickUpLocationIndex = new IndexKeysDefinitionBuilder<Order>().Geo2DSphere(c => c.PickUpLocation.Location);
            var orderPickUpLocationIndexModel = new CreateIndexModel<Order>(orderPickUpLocationIndex);

            var orderDropOffLocationIndex = new IndexKeysDefinitionBuilder<Order>().Geo2DSphere(c => c.DropOffLocation.Location);
            var orderDropOffLocationIndexModel = new CreateIndexModel<Order>(orderDropOffLocationIndex);

            var orderCaptainLocationIndex = new IndexKeysDefinitionBuilder<Order>().Geo2DSphere(c => c.CaptainLocation);
            var orderCaptainLocationIndexModel = new CreateIndexModel<Order>(orderCaptainLocationIndex);

            await Orders.Indexes.CreateIndexesIfNotExistAsync(new CreateIndexModel<Order>[]
            {
                orderSerialNumberIndexModel, orderPickUpLocationIndexModel, orderDropOffLocationIndexModel, orderCaptainLocationIndexModel
            }, logger);

            //Orders Chats Indexes
            var orderChatOrderIdIndex = new IndexKeysDefinitionBuilder<OrderChat>().Combine(
                new IndexKeysDefinitionBuilder<OrderChat>().Ascending(r => r.OrderId),
                new IndexKeysDefinitionBuilder<OrderChat>().Ascending(r => r.ClientId),
                new IndexKeysDefinitionBuilder<OrderChat>().Ascending(r => r.CaptainId)
            );

            var orderChatOrderIdIndexModel = new CreateIndexModel<OrderChat>(orderChatOrderIdIndex, new CreateIndexOptions<OrderChat>()
            {
                Unique = true,
                Name = OrderChat.OrderIdUniqueIndex
            });

            await OrdersChats.Indexes.CreateIndexIfNotExistsAsync(orderChatOrderIdIndexModel, logger);

            /*            //Stores Indexes
                        options.Name = Store.ArabicNameUniqueIndex;
                        var storeArabicNameIndex = new IndexKeysDefinitionBuilder<Store>().Ascending(s => s.ArabicName);
                        var storeArabicNameIndexModel = new CreateIndexModel<Store>(storeArabicNameIndex, options);

                        options.Name = Store.EnglishNameUniqueIndex;
                        var storeEnglishNameIndex = new IndexKeysDefinitionBuilder<Store>().Ascending(s => s.EnglishName);
                        var storeEnglishNameIndexModel = new CreateIndexModel<Store>(storeEnglishNameIndex, options);

                        await Stores.Indexes.CreateIndexesIfNotExistAsync(new CreateIndexModel<Store>[]
                        {
                            storeArabicNameIndexModel, storeEnglishNameIndexModel
                        }, logger);*/

            //Stores Categories Indexes
            var storeCategoriesArabicNameIndex = new IndexKeysDefinitionBuilder<StoreCategory>().Ascending(sc => sc.ArabicName);
            var storeCategoriesArabicNameIndexModel = new CreateIndexModel<StoreCategory>(storeCategoriesArabicNameIndex, new CreateIndexOptions<StoreCategory>()
            {
                Unique = true,
                Name = StoreCategory.ArabicNameUniqueIndex,
                PartialFilterExpression = Builders<StoreCategory>.Filter.Type(sc => sc.ArabicName, BsonType.String)
            });

            var storeCategoriesEnglishNameIndex = new IndexKeysDefinitionBuilder<StoreCategory>().Ascending(sc => sc.EnglishName);
            var storeCategoriesEnglishNameIndexModel = new CreateIndexModel<StoreCategory>(storeCategoriesEnglishNameIndex, new CreateIndexOptions<StoreCategory>()
            {
                Unique = true,
                Name = StoreCategory.EnglishNameUniqueIndex,
                PartialFilterExpression = Builders<StoreCategory>.Filter.Type(sc => sc.EnglishName, BsonType.String)
            });

            await StoresCategories.Indexes.CreateIndexesIfNotExistAsync(new CreateIndexModel<StoreCategory>[]
            {
                storeCategoriesArabicNameIndexModel, storeCategoriesEnglishNameIndexModel
            }, logger);

            //Stores Products Indexes
            var storeProductsCategoriesArabicNameIndex = new IndexKeysDefinitionBuilder<StoreProducts>().Combine(
                new IndexKeysDefinitionBuilder<StoreProducts>().Ascending(sp => sp.StoreId),
                new IndexKeysDefinitionBuilder<StoreProducts>().Ascending(sp => sp.CategoryArabicName)
            );
            var storeProductsCategoriesArabicNameIndexModel = new CreateIndexModel<StoreProducts>(storeProductsCategoriesArabicNameIndex, new CreateIndexOptions<StoreProducts>()
            {
                Unique = true,
                Name = StoreProducts.CategoryArabicNameUniqueIndex,
                PartialFilterExpression = Builders<StoreProducts>.Filter.Type(sc => sc.CategoryArabicName, BsonType.String)
            });

            var storeProductsCategoriesEnglishNameIndex = new IndexKeysDefinitionBuilder<StoreProducts>().Combine(
                new IndexKeysDefinitionBuilder<StoreProducts>().Ascending(sp => sp.StoreId),
                new IndexKeysDefinitionBuilder<StoreProducts>().Ascending(sp => sp.CategoryEnglishName)
            );
            var storeProductsCategoriesEnglishNameIndexModel = new CreateIndexModel<StoreProducts>(storeProductsCategoriesEnglishNameIndex, new CreateIndexOptions<StoreProducts>()
            {
                Unique = true,
                Name = StoreProducts.CategoryEnglishNameUniqueIndex,
                PartialFilterExpression = Builders<StoreProducts>.Filter.Type(sc => sc.CategoryEnglishName, BsonType.String)
            });

            await StoresProducts.Indexes.CreateIndexesIfNotExistAsync(new CreateIndexModel<StoreProducts>[]
            {
                storeProductsCategoriesArabicNameIndexModel, storeProductsCategoriesEnglishNameIndexModel
            }, logger);

            //Stores Dues Indexes
            var storesDueSerialNumberIndex = new IndexKeysDefinitionBuilder<StoreDue>().Ascending(sd => sd.SerialNumber);
            var storesDueSerialNumberIndexModel = new CreateIndexModel<StoreDue>(storesDueSerialNumberIndex, new CreateIndexOptions<StoreDue>()
            {
                Unique = true,
                Name = StoreDue.SerialNumberUniqueIndex,
                PartialFilterExpression = Builders<StoreDue>.Filter.Type(sd => sd.SerialNumber, BsonType.String)
            });

            await StoresDues.Indexes.CreateIndexIfNotExistsAsync(storesDueSerialNumberIndexModel, logger);

            //Stores Payments Indexes
            var storesPaymentSerialNumberIndex = new IndexKeysDefinitionBuilder<StorePayment>().Ascending(sp => sp.SerialNumber);
            var storesPaymentSerialNumberIndexModel = new CreateIndexModel<StorePayment>(storesPaymentSerialNumberIndex, new CreateIndexOptions<StorePayment>()
            {
                Unique = true,
                Name = StorePayment.SerialNumberUniqueIndex,
                PartialFilterExpression = Builders<StorePayment>.Filter.Type(sp => sp.SerialNumber, BsonType.String)
            });

            await StoresPayments.Indexes.CreateIndexIfNotExistsAsync(storesPaymentSerialNumberIndexModel, logger);

            //Stores Ratings Indexes
            var storesRatingOrderIdIndex = new IndexKeysDefinitionBuilder<StoreRating>().Ascending(sr => sr.OrderId);
            var storesRatingOrderIdIndexModel = new CreateIndexModel<StoreRating>(storesRatingOrderIdIndex, new CreateIndexOptions<StoreRating>()
            {
                Unique = true,
                Name = StoreRating.OrderIdUniqueIndex,
            });

            await StoresRatings.Indexes.CreateIndexIfNotExistsAsync(storesRatingOrderIdIndexModel, logger);

            //Taxes Incomes Indexes
            var taxIncomeSerialNumberIndex = new IndexKeysDefinitionBuilder<TaxIncome>().Ascending(ti => ti.SerialNumber);
            var taxIncomeSerialNumberIndexModel = new CreateIndexModel<TaxIncome>(taxIncomeSerialNumberIndex, new CreateIndexOptions<TaxIncome>()
            {
                Unique = true,
                Name = TaxIncome.SerialNumberUniqueIndex,
                PartialFilterExpression = Builders<TaxIncome>.Filter.Type(ti => ti.SerialNumber, BsonType.String)
            });

            await TaxesIncomes.Indexes.CreateIndexIfNotExistsAsync(taxIncomeSerialNumberIndexModel, logger);

            //Work Schedule Categories Indexes
            var workScheduleCategoryCategoriesArabicNameIndex = new IndexKeysDefinitionBuilder<WorkScheduleCategory>().Ascending(ws => ws.ArabicName);
            var workScheduleCategoryCategoriesArabicNameIndexModel = new CreateIndexModel<WorkScheduleCategory>(workScheduleCategoryCategoriesArabicNameIndex, new CreateIndexOptions<WorkScheduleCategory>()
            {
                Unique = true,
                Name = WorkScheduleCategory.ArabicNameUniqueIndex,
                PartialFilterExpression = Builders<WorkScheduleCategory>.Filter.Type(ws => ws.ArabicName, BsonType.String)
            });

            var workScheduleCategoryCategoriesEnglishNameIndex = new IndexKeysDefinitionBuilder<WorkScheduleCategory>().Ascending(ws => ws.EnglishName);
            var workScheduleCategoryCategoriesEnglishNameIndexModel = new CreateIndexModel<WorkScheduleCategory>(workScheduleCategoryCategoriesEnglishNameIndex, new CreateIndexOptions<WorkScheduleCategory>()
            {
                Unique = true,
                Name = WorkScheduleCategory.EnglishNameUniqueIndex,
                PartialFilterExpression = Builders<WorkScheduleCategory>.Filter.Type(ws => ws.EnglishName, BsonType.String)
            });

            await WorkScheduleCategories.Indexes.CreateIndexesIfNotExistAsync(new CreateIndexModel<WorkScheduleCategory>[]
            {
                workScheduleCategoryCategoriesArabicNameIndexModel, workScheduleCategoryCategoriesEnglishNameIndexModel
            }, logger);

            //Vehicles Brands Indexes
            var vehicleBrandsNameIndex = new IndexKeysDefinitionBuilder<VehicleBrand>().Ascending(vb => vb.Name);
            var vehicleBrandsNameIndexModel = new CreateIndexModel<VehicleBrand>(vehicleBrandsNameIndex, new CreateIndexOptions<VehicleBrand>()
            {
                Unique = true,
                Name = VehicleBrand.NameUniqueIndex,
                PartialFilterExpression = Builders<VehicleBrand>.Filter.Type(vb => vb.Name, BsonType.String)
            });

            await VehiclesBrands.Indexes.CreateIndexIfNotExistsAsync(vehicleBrandsNameIndexModel, logger);

            long count = await Admins.CountDocumentsAsync(Builders<Admin>.Filter.Empty);

            if (count < 1)
                await Admins.InsertOneAsync(admin);
        }

        private async Task CreateCollectionsAsync()
        {
            await database.CreateCollectionIfNotExistAsync<Admin>(logger);

            await database.CreateCollectionIfNotExistAsync<AdminNotification>(logger);

            await database.CreateCollectionIfNotExistAsync<Advertisement>(logger);

            await database.CreateCollectionIfNotExistAsync<ApiKey>(logger);

            await database.CreateCollectionIfNotExistAsync<Branch>(logger);

            await database.CreateCollectionIfNotExistAsync<Captain>(logger);

            await database.CreateCollectionIfNotExistAsync<CaptainAccountDeletionReason>(logger);

            await database.CreateCollectionIfNotExistAsync<CaptainAttendanceRecord>(logger);

            await database.CreateCollectionIfNotExistAsync<CaptainDirectPayout>(logger);

            await database.CreateCollectionIfNotExistAsync<CaptainDocumentCategory>(logger);

            await database.CreateCollectionIfNotExistAsync<CaptainDue>(logger);

            await database.CreateCollectionIfNotExistAsync<CaptainNotification>(logger);

            await database.CreateCollectionIfNotExistAsync<CaptainOrderCancellationReason>(logger);

            await database.CreateCollectionIfNotExistAsync<CaptainPayment>(logger);

            await database.CreateCollectionIfNotExistAsync<CaptainPaymentCard>(logger);

            await database.CreateCollectionIfNotExistAsync<CaptainRating>(logger);

            await database.CreateCollectionIfNotExistAsync<CaptainSupportTicket>(logger);

            await database.CreateCollectionIfNotExistAsync<CaptainSupportTicketCategory>(logger);

            await database.CreateCollectionIfNotExistAsync<City>(logger);

            await database.CreateCollectionIfNotExistAsync<Client>(logger);

            await database.CreateCollectionIfNotExistAsync<ClientAccountDeletionReason>(logger);

            await database.CreateCollectionIfNotExistAsync<ClientDue>(logger);

            await database.CreateCollectionIfNotExistAsync<ClientNotification>(logger);

            await database.CreateCollectionIfNotExistAsync<ClientOrderCancellationReason>(logger);

            await database.CreateCollectionIfNotExistAsync<ClientPayment>(logger);

            await database.CreateCollectionIfNotExistAsync<ClientPaymentCard>(logger);

            await database.CreateCollectionIfNotExistAsync<ClientRating>(logger);

            await database.CreateCollectionIfNotExistAsync<ClientSupportTicket>(logger);

            await database.CreateCollectionIfNotExistAsync<ClientSupportTicketCategory>(logger);

            await database.CreateCollectionIfNotExistAsync<Company>(logger);

            await database.CreateCollectionIfNotExistAsync<CompanyPayment>(logger);

            await database.CreateCollectionIfNotExistAsync<CompanyDue>(logger);

            await database.CreateCollectionIfNotExistAsync<Coupon>(logger);

            await database.CreateCollectionIfNotExistAsync<Employee>(logger);

            await database.CreateCollectionIfNotExistAsync<EmployeeSupportChat>(logger);

            await database.CreateCollectionIfNotExistAsync<GrubtechBranchProducts>(logger);

            await database.CreateCollectionIfNotExistAsync<Offer>(logger);

            await database.CreateCollectionIfNotExistAsync<Order>(logger);

            await database.CreateCollectionIfNotExistAsync<OrderChat>(logger);

            await database.CreateCollectionIfNotExistAsync<RecycleBin>(logger);

            await database.CreateCollectionIfNotExistAsync<Store>(logger);

            await database.CreateCollectionIfNotExistAsync<StoreProducts>(logger);

            await database.CreateCollectionIfNotExistAsync<StoreDue>(logger);

            await database.CreateCollectionIfNotExistAsync<StorePayment>(logger);

            await database.CreateCollectionIfNotExistAsync<StoreCategory>(logger);

            await database.CreateCollectionIfNotExistAsync<StoreRating>(logger);

            await database.CreateCollectionIfNotExistAsync<TaxIncome>(logger);

            await database.CreateCollectionIfNotExistAsync<VehicleBrand>(logger);

            await database.CreateCollectionIfNotExistAsync<WorkScheduleCategory>(logger);
        }

        public async Task<IClientSessionHandle> GetSessionAsync(TimeSpan? maxCommitTime = null)
        {
            try
            {
                var clientSessionOptions = new ClientSessionOptions()
                {
                    DefaultTransactionOptions = new TransactionOptions(readConcern: ReadConcern.Majority, readPreference: ReadPreference.Primary, writeConcern: WriteConcern.WMajority, maxCommitTime: maxCommitTime),
                    CausalConsistency = true,
                };

                return await database.Client.StartSessionAsync(clientSessionOptions);
            }
            catch (Exception ex)
            {
                logger.LogCritical(LoggingEvents.DatabaseIsDown, ex, "Failed to create transaction session");
            }

            return null;
        }
    }
}

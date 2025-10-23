namespace HumHum.Backend.ApiModels.Foodics.Auth
{
    public class FoodicsAccessTokenRequest
    {
        public string GrantType { get => "authorization_code"; }

        public string Code { get; set; }

        public string ClientId { get; set; }

        public string ClientSecret { get; set; }

        public string RedirectUri { get; set; }
    }
}

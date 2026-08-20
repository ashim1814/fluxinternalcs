using System;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace AotForms
{
    public static class WhitelistHelper
    {
        public static async Task<bool> CheckWhitelist(string uid)
        {
            try
            {
                using var client = new HttpClient();
                client.Timeout = TimeSpan.FromSeconds(10);

                string url = Config.ApiUrl + uid;
                string response = await client.GetStringAsync(url);
                JObject json = JObject.Parse(response);

                return json["success"]?.Value<bool>() ?? false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Whitelist check failed: {ex.Message}");
                return false;
            }
        }
    }
}
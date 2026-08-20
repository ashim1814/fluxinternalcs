// SultanAuth C# Client — .NET 6+
using System;
using System.Net.Http;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace SultanAuth {
    public class AuthResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = "";
        public string Status { get; set; } = "";
        public string? SessionToken { get; set; }
        public string? Username { get; set; }      // ← ADD THIS
        public string? Subscription { get; set; }   // ← ADD THIS
        public long Expires { get; set; }           // ← ADD THIS (Unix timestamp)
    }

    public class Client {
        private const string BaseUrl = "https://sultanauth.lovable.app/api/public";
        private readonly HttpClient _http = new HttpClient();
        private readonly string _app, _version, _secret, _ownerId;
        public string? SessionToken { get; private set; }

        public Client(string app, string version, string secret, string ownerId = "") {
            _app = app; _version = version; _secret = secret; _ownerId = ownerId;
        }

        public static string GetHWID()
        {
            try
            {
                return System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;
            }
            catch
            {
                return "UNKNOWN_HWID";
            }
        }

        private async Task<AuthResult> PostAsync(string path, JObject node) {
            // app_name + secret are required on EVERY request (owner_id when set)
            if (node["app_name"] == null) node["app_name"] = _app;
            if (node["secret"] == null) node["secret"] = _secret;
            if (!string.IsNullOrEmpty(_ownerId) && node["owner_id"] == null) node["owner_id"] = _ownerId;
            
            var req = new HttpRequestMessage(HttpMethod.Post, BaseUrl + path) {
                Content = new StringContent(node.ToString(Formatting.None), Encoding.UTF8, "application/json")
            };
            req.Headers.Add("x-app-secret", _secret);
            
            var resp = await _http.SendAsync(req);
            var doc = JObject.Parse(await resp.Content.ReadAsStringAsync());

            var r = new AuthResult
            {
                Success = doc["success"]?.ToObject<bool>() ?? false,
                Message = doc["message"]?.ToString() ?? "",
                Status = doc["status"]?.ToString() ?? "",
                Username = doc["username"]?.ToString() ?? "",
                Subscription = doc["subscription"]?.ToString() ?? "",
                Expires = doc["expires"]?.ToObject<long>() ?? 0
            };

            if (doc["session_token"] != null)
                SessionToken = doc["session_token"]?.ToString();
            return r;
        }

        public Task<AuthResult> LoginAsync(string user, string pass, string hwid = "") =>
            PostAsync("/login", new JObject { ["app_name"] = _app, ["version"] = _version, ["username"] = user, ["password"] = pass, ["hwid"] = hwid });
            
        public Task<AuthResult> LoginWithKeyAsync(string key, string hwid = "") =>
            PostAsync("/login", new JObject { ["app_name"] = _app, ["version"] = _version, ["secret"] = _secret, ["key"] = key, ["hwid"] = hwid });
            
        public Task<AuthResult> RegisterAsync(string user, string pass, string license, string email = "", string hwid = "") =>
            PostAsync("/register", new JObject { ["app_name"] = _app, ["version"] = _version, ["username"] = user, ["password"] = pass, ["license"] = license, ["email"] = email, ["hwid"] = hwid });
            
        public Task<AuthResult> RedeemAsync(string user, string license) =>
            PostAsync("/redeem-license", new JObject { ["app_name"] = _app, ["username"] = user, ["license"] = license });
            
        public Task<AuthResult> LogoutAsync() =>
            PostAsync("/logout", new JObject { ["session_token"] = SessionToken });
    }
}

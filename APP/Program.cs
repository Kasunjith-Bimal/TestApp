using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Net.Http.Headers;
using System.Text;

namespace SampleApp
{
    public  class Program
    {
        private static readonly string _BaseUrl = "https://localhost:7031";
        private static readonly string _Username = "admin";
        private static readonly string _Password = "password123";
        static void Main(string[] args)
        {
            try
            {
                string jwtToken = LoginAndGetJwt();
                Console.WriteLine(jwtToken);
                CreateOrder(jwtToken);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Login failed: {ex.Message}");
            }
        }

        private static string LoginAndGetJwt()
        {
            using (var client = new HttpClient())
            {
                var loginUrl = _BaseUrl+"/login"; 
                var loginPayload = new
                {
                    Username = _Username,
                    Password = _Password
                };

                var content = new StringContent(JsonConvert.SerializeObject(loginPayload), Encoding.UTF8, "application/json");
                var response = client.PostAsync(loginUrl, content).Result;

                if (response.IsSuccessStatusCode)
                {
                    var result = response.Content.ReadAsStringAsync().Result;
                    var jwtToken = JObject.Parse(result)["token"].ToString(); // Adjust field name if different
                    Console.WriteLine("Login successful. JWT token obtained.");
                    return jwtToken;
                }
                else
                {
                    throw new Exception($"Login failed: {response.Content.ReadAsStringAsync().Result}");
                }
            }
        }

        private static void CreateOrder(string jwtToken)
        {
            using (var client = new HttpClient())
            {
                var orderUrl = _BaseUrl + "/orders"; // Replace with your order API URL

                // Include JWT token in Authorization header
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwtToken);
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                // Sample order payload
                var orderPayload = new
                {
                    CardCode = "C20000",
                    PaymentGroupCode = "P1",
                    U_WebOrderID = "WEB12345",
                    Freight = 50.0,
                    DocumentLines = new[]
                    {
                    new { ItemCode = "A1000", Quantity = 10, Price = 100, WarehouseCode = "WH1" },
                    new { ItemCode = "B2000", Quantity = 5, Price = 200, WarehouseCode = "WH2" },
                    new { ItemCode = "C3000", Quantity = 2, Price = 500, WarehouseCode = "WH1" }
                }
                };

                var content = new StringContent(JsonConvert.SerializeObject(orderPayload), Encoding.UTF8, "application/json");
                var response = client.PostAsync(orderUrl, content).Result;

                if (response.IsSuccessStatusCode)
                {
                    var result = response.Content.ReadAsStringAsync().Result;
                    Console.WriteLine($"Order created successfully: {result}");
                }
                else
                {
                    var error = response.Content.ReadAsStringAsync().Result;
                    Console.WriteLine($"Failed to create order: {error}");
                }
            }
        }
    }
}

using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

// Create builder
var builder = WebApplication.CreateBuilder(args);

// Secret key for JWT (store securely in production!)
// Prefer supplying via environment variable or configuration. Fallback here is a 32+ character secret.
var jwtSecretKey = "MyVeryLongHardCodedJwtSecretKey_ChangeMe_AtLeast32Chars!";


builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// JWT Authentication setup
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecretKey))
    };
});

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.UseAuthentication();
app.UseAuthorization();


// ------------------ LOGIN API ------------------
app.MapPost("/login", async (HttpContext http) =>
{
    try
    {
        var loginRequest = await http.Request.ReadFromJsonAsync<LoginRequest>();

        // Dummy validation (replace with DB check in production)
        if (loginRequest != null && loginRequest.Username == "admin" && loginRequest.Password == "password123")
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.UTF8.GetBytes(jwtSecretKey);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.Name, loginRequest.Username)
                }),
                Expires = DateTime.UtcNow.AddHours(1),
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            var jwtToken = tokenHandler.WriteToken(token);

            return Results.Json(new { token = jwtToken });
        }
        else
        {
            return Results.Unauthorized();
        }
    }
    catch (Exception)
    {
        return Results.Unauthorized();
    }

});


// ------------------ CREATE ORDER API ------------------
app.MapPost("/orders", [Microsoft.AspNetCore.Authorization.Authorize] async (HttpContext http) =>
{
    try
    {
        var order = await http.Request.ReadFromJsonAsync<SalesOrder>();

        // Validate payload
        if (order == null || order.DocumentLines == null || order.DocumentLines.Count == 0)
        {
            return Results.BadRequest("Order lines are required.");
        }

        // Logging to console
        Console.WriteLine($"Creating order for customer: {order.CardCode}");
        Console.WriteLine($"Payment terms: {order.PaymentGroupCode}");
        Console.WriteLine($"Freight: {order.Freight}");
        foreach (var line in order.DocumentLines)
        {
            Console.WriteLine($"Item: {line.ItemCode}, Qty: {line.Quantity}, Warehouse: {line.WarehouseCode}");
        }

        // Return fake DocEntry for demo
        var docEntry = new Random().Next(1000, 9999);

        return Results.Ok(new { DocEntry = docEntry, message = "Order created successfully." });
    }
    catch (Exception ex)
    {
        return Results.Problem($"Error creating order: {ex.Message}");
    }
});

app.Run();


// ------------------ MODELS ------------------
public record LoginRequest(string Username, string Password);

public record SalesOrder
{
    public string CardCode { get; set; }
    public string DocDate { get; set; }
    public string DocDueDate { get; set; }
    public string PaymentGroupCode { get; set; }
    public string U_WebOrderID { get; set; }
    public double Freight { get; set; }
    public List<OrderLine> DocumentLines { get; set; }
}

public record OrderLine
{
    public string ItemCode { get; set; }
    public double Quantity { get; set; }
    public double Price { get; set; }
    public string WarehouseCode { get; set; }
}
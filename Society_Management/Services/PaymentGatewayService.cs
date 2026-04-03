using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Society_Management.Models.DTOs.Payment;

namespace Society_Management.Services;

// Mock payment gateway service for demonstration
// In production, you would implement specific gateway services like Razorpay, PayU, etc.
public class MockPaymentGatewayService : IPaymentGatewayService
{
    private readonly ILogger<MockPaymentGatewayService> _logger;
    private readonly IConfiguration _configuration;

    public MockPaymentGatewayService(ILogger<MockPaymentGatewayService> logger, IConfiguration configuration)
    {
        _logger = logger;
        _configuration = configuration;
    }

    public async Task<GatewayPaymentResponse> CreatePaymentIntentAsync(GatewayPaymentRequest request)
    {
        try
        {
            // Simulate gateway processing delay
            await Task.Delay(500);

            var gatewayTransactionId = $"TXN_{DateTime.UtcNow:yyyyMMddHHmmss}_{Random.Shared.Next(100000, 999999)}";

            var response = new GatewayPaymentResponse
            {
                IsSuccess = true,
                GatewayTransactionId = gatewayTransactionId,
                GatewayName = "MockGateway",
                AdditionalData = new Dictionary<string, string>()
            };

            // Generate method-specific responses
            switch (request.PaymentMethod.ToUpper())
            {
                case "UPI":
                    response.UpiDeepLink = $"upi://pay?pa=merchant@mockpay&pn=Society Management&am={request.Amount}&cu=INR&tn={request.Description}&tr={gatewayTransactionId}";
                    response.UpiQrCode = GenerateMockQrCode(request);
                    response.AdditionalData["upi_vpa"] = "merchant@mockpay";
                    break;

                case "CARD":
                    response.RedirectUrl = $"https://mockgateway.com/checkout/{gatewayTransactionId}";
                    response.AdditionalData["session_id"] = Guid.NewGuid().ToString();
                    break;

                case "NETBANKING":
                    response.RedirectUrl = $"https://mockgateway.com/netbanking/{gatewayTransactionId}";
                    response.AdditionalData["bank_code"] = request.BankCode ?? "SBIN";
                    response.AdditionalData["bank_name"] = GetBankName(request.BankCode ?? "SBIN");
                    break;

                case "WALLET":
                    response.RedirectUrl = $"https://mockgateway.com/wallet/{gatewayTransactionId}";
                    response.AdditionalData["wallet_type"] = "Paytm";
                    break;

                default:
                    response.IsSuccess = false;
                    response.ErrorMessage = "Unsupported payment method";
                    break;
            }

            _logger.LogInformation("Mock payment intent created: {GatewayTransactionId} for amount: {Amount}", 
                gatewayTransactionId, request.Amount);

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating mock payment intent");
            return new GatewayPaymentResponse
            {
                IsSuccess = false,
                ErrorMessage = "Gateway service unavailable"
            };
        }
    }

    public async Task<bool> VerifyCallbackSignatureAsync(PaymentCallbackDto callback)
    {
        try
        {
            // Mock signature verification
            await Task.Delay(100);

            // In real implementation, you would verify the signature using the webhook secret
            var expectedSignature = GenerateMockSignature(callback);
            var isValid = callback.Signature == expectedSignature;

            _logger.LogInformation("Signature verification for {PaymentIntentId}: {IsValid}", 
                callback.PaymentIntentId, isValid);

            return isValid;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error verifying callback signature");
            return false;
        }
    }

    public async Task<GatewayVerificationResponse> VerifyPaymentAsync(string gatewayTransactionId)
    {
        try
        {
            // Simulate gateway API call
            await Task.Delay(200);

            // Mock verification logic
            var isSuccess = Random.Shared.Next(1, 101) <= 85; // 85% success rate
            var status = isSuccess ? "Success" : "Failed";
            var amount = Random.Shared.Next(100, 50000); // Mock amount

            return new GatewayVerificationResponse
            {
                IsVerified = true,
                Status = status,
                Amount = amount,
                PaymentDate = isSuccess ? DateTime.UtcNow.AddMinutes(-Random.Shared.Next(1, 30)) : null,
                Message = isSuccess ? "Payment verified successfully" : "Payment verification failed",
                AdditionalData = new Dictionary<string, object>
                {
                    ["gateway_response_code"] = isSuccess ? "SUCCESS" : "FAILED",
                    ["gateway_message"] = isSuccess ? "Transaction successful" : "Transaction failed"
                }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error verifying payment with gateway");
            return new GatewayVerificationResponse
            {
                IsVerified = false,
                Status = "Unknown",
                Message = "Verification service unavailable"
            };
        }
    }

    public async Task<GatewayRefundResponse> ProcessRefundAsync(string gatewayTransactionId, decimal refundAmount, string reason)
    {
        try
        {
            // Simulate refund processing
            await Task.Delay(1000);

            var isSuccess = Random.Shared.Next(1, 101) <= 90; // 90% success rate for refunds
            var refundId = $"REF_{DateTime.UtcNow:yyyyMMddHHmmss}_{Random.Shared.Next(100000, 999999)}";

            return new GatewayRefundResponse
            {
                IsSuccess = isSuccess,
                RefundId = isSuccess ? refundId : string.Empty,
                Status = isSuccess ? "Success" : "Failed",
                ErrorMessage = isSuccess ? null : "Refund processing failed"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing refund with gateway");
            return new GatewayRefundResponse
            {
                IsSuccess = false,
                ErrorMessage = "Refund service unavailable"
            };
        }
    }

    private string GenerateMockQrCode(GatewayPaymentRequest request)
    {
        // In real implementation, generate actual QR code image as Base64
        var qrData = $"upi://pay?pa=merchant@mockpay&pn=Society Management&am={request.Amount}&cu=INR&tn={request.Description}";
        var qrBytes = Encoding.UTF8.GetBytes($"MOCK_QR_CODE_FOR_{qrData}");
        return Convert.ToBase64String(qrBytes);
    }

    private string GenerateMockSignature(PaymentCallbackDto callback)
    {
        // Mock signature generation
        var dataToSign = $"{callback.PaymentIntentId}|{callback.GatewayTransactionId}|{callback.Status}|{callback.Amount}";
        var secretKey = _configuration["PaymentGateway:WebhookSecret"] ?? "mock_secret_key";
        
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secretKey));
        var signatureBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(dataToSign));
        return Convert.ToHexString(signatureBytes).ToLower();
    }

    private static string GetBankName(string bankCode)
    {
        return bankCode switch
        {
            "SBIN" => "State Bank of India",
            "HDFCBANK" => "HDFC Bank",
            "ICICIBANK" => "ICICI Bank",
            "AXISBANK" => "Axis Bank",
            "KOTAKBANK" => "Kotak Mahindra Bank",
            "PNB" => "Punjab National Bank",
            "CANBK" => "Canara Bank",
            "UNIONBANK" => "Union Bank of India",
            _ => "Unknown Bank"
        };
    }
}

// Razorpay implementation (example)
public class RazorpayGatewayService : IPaymentGatewayService
{
    private readonly ILogger<RazorpayGatewayService> _logger;
    private readonly IConfiguration _configuration;
    private readonly HttpClient _httpClient;

    public RazorpayGatewayService(ILogger<RazorpayGatewayService> logger, IConfiguration configuration, HttpClient httpClient)
    {
        _logger = logger;
        _configuration = configuration;
        _httpClient = httpClient;
    }

    public async Task<GatewayPaymentResponse> CreatePaymentIntentAsync(GatewayPaymentRequest request)
    {
        try
        {
            var apiKey = _configuration["Razorpay:ApiKey"];
            var apiSecret = _configuration["Razorpay:ApiSecret"];

            // Prepare Razorpay order creation request
            var orderRequest = new
            {
                amount = (int)(request.Amount * 100), // Razorpay expects amount in paise
                currency = request.Currency,
                receipt = request.PaymentIntentId,
                payment_capture = 1,
                notes = new
                {
                    payment_intent_id = request.PaymentIntentId,
                    customer_name = request.CustomerName,
                    customer_email = request.CustomerEmail
                }
            };

            var json = JsonSerializer.Serialize(orderRequest);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            // Set authentication
            var auth = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{apiKey}:{apiSecret}"));
            _httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", auth);

            var response = await _httpClient.PostAsync("https://api.razorpay.com/v1/orders", content);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var orderResponse = JsonSerializer.Deserialize<JsonElement>(responseContent);
                var orderId = orderResponse.GetProperty("id").GetString();

                return new GatewayPaymentResponse
                {
                    IsSuccess = true,
                    GatewayTransactionId = orderId!,
                    GatewayName = "Razorpay",
                    RedirectUrl = GenerateRazorpayCheckoutUrl(orderId!, request),
                    AdditionalData = new Dictionary<string, string>
                    {
                        ["order_id"] = orderId!,
                        ["amount"] = orderResponse.GetProperty("amount").GetInt32().ToString(),
                        ["currency"] = orderResponse.GetProperty("currency").GetString()!
                    }
                };
            }
            else
            {
                _logger.LogError("Razorpay order creation failed: {Response}", responseContent);
                return new GatewayPaymentResponse
                {
                    IsSuccess = false,
                    ErrorMessage = "Failed to create payment order"
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating Razorpay payment intent");
            return new GatewayPaymentResponse
            {
                IsSuccess = false,
                ErrorMessage = "Payment service unavailable"
            };
        }
    }

    public async Task<bool> VerifyCallbackSignatureAsync(PaymentCallbackDto callback)
    {
        try
        {
            var webhookSecret = _configuration["Razorpay:WebhookSecret"];
            
            // Razorpay signature verification logic
            var expectedSignature = callback.Signature;
            var payloadBody = callback.GatewayResponse ?? "";
            
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(webhookSecret!));
            var computedSignature = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(payloadBody))).ToLower();
            
            return computedSignature == expectedSignature;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error verifying Razorpay signature");
            return false;
        }
    }

    public async Task<GatewayVerificationResponse> VerifyPaymentAsync(string gatewayTransactionId)
    {
        try
        {
            var apiKey = _configuration["Razorpay:ApiKey"];
            var apiSecret = _configuration["Razorpay:ApiSecret"];

            var auth = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{apiKey}:{apiSecret}"));
            _httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", auth);

            var response = await _httpClient.GetAsync($"https://api.razorpay.com/v1/orders/{gatewayTransactionId}");
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var orderResponse = JsonSerializer.Deserialize<JsonElement>(responseContent);
                var status = orderResponse.GetProperty("status").GetString();
                var amount = orderResponse.GetProperty("amount").GetInt32() / 100m; // Convert paise to rupees

                return new GatewayVerificationResponse
                {
                    IsVerified = true,
                    Status = MapRazorpayStatus(status!),
                    Amount = amount,
                    PaymentDate = status == "paid" ? DateTime.UtcNow : null,
                    Message = "Payment verified with Razorpay"
                };
            }
            else
            {
                return new GatewayVerificationResponse
                {
                    IsVerified = false,
                    Status = "Unknown",
                    Message = "Failed to verify with Razorpay"
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error verifying payment with Razorpay");
            return new GatewayVerificationResponse
            {
                IsVerified = false,
                Status = "Unknown",
                Message = "Verification service unavailable"
            };
        }
    }

    public async Task<GatewayRefundResponse> ProcessRefundAsync(string gatewayTransactionId, decimal refundAmount, string reason)
    {
        try
        {
            var apiKey = _configuration["Razorpay:ApiKey"];
            var apiSecret = _configuration["Razorpay:ApiSecret"];

            var refundRequest = new
            {
                amount = (int)(refundAmount * 100), // Convert to paise
                notes = new
                {
                    reason = reason,
                    refund_date = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss")
                }
            };

            var json = JsonSerializer.Serialize(refundRequest);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var auth = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{apiKey}:{apiSecret}"));
            _httpClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", auth);

            var response = await _httpClient.PostAsync($"https://api.razorpay.com/v1/payments/{gatewayTransactionId}/refund", content);
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var refundResponse = JsonSerializer.Deserialize<JsonElement>(responseContent);
                var refundId = refundResponse.GetProperty("id").GetString();

                return new GatewayRefundResponse
                {
                    IsSuccess = true,
                    RefundId = refundId!,
                    Status = "Success"
                };
            }
            else
            {
                return new GatewayRefundResponse
                {
                    IsSuccess = false,
                    ErrorMessage = "Refund processing failed"
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing Razorpay refund");
            return new GatewayRefundResponse
            {
                IsSuccess = false,
                ErrorMessage = "Refund service unavailable"
            };
        }
    }

    private string GenerateRazorpayCheckoutUrl(string orderId, GatewayPaymentRequest request)
    {
        // In a real implementation, you might return a hosted checkout URL
        // or return data for client-side Razorpay integration
        return $"https://checkout.razorpay.com/v1/checkout?order_id={orderId}";
    }

    private static string MapRazorpayStatus(string razorpayStatus)
    {
        return razorpayStatus switch
        {
            "created" => "Created",
            "attempted" => "Pending",
            "paid" => "Success",
            "partially_paid" => "Success",
            _ => "Failed"
        };
    }
}
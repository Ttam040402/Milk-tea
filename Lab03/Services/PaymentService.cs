using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Linq;
using Microsoft.Extensions.Configuration;

namespace Lab03.Services
{
    public interface IPaymentService
    {
        Task<bool> CheckBankingTransaction(string orderCode, decimal amount);
    }

    public class PaymentService : IPaymentService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public PaymentService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
        }

        public async Task<bool> CheckBankingTransaction(string orderCode, decimal amount)
        {
            try
            {
                var apiKey = _configuration["Payment:Casso:ApiKey"];

                if (string.IsNullOrEmpty(apiKey))
                {
                    Console.WriteLine("❌ Thiếu API Key trong appsettings.json");
                    return false;
                }

                // Lấy giao dịch trong 2 ngày gần nhất
                var fromDate = DateTime.Now.AddDays(-2).ToString("yyyy-MM-dd");
                var toDate = DateTime.Now.AddDays(1).ToString("yyyy-MM-dd");

                var url = $"https://oauth.casso.vn/v2/transactions?fromDate={fromDate}&toDate={toDate}&pageSize=100&sort=DESC";

                var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.Add("Authorization", $"Apikey {apiKey}");

                Console.WriteLine($"🔍 Kiểm tra orderCode: [{orderCode}]");
                Console.WriteLine($"💰 Số tiền cần: {amount:N0} VNĐ");
                Console.WriteLine($"📅 Từ {fromDate} đến {toDate}");

                var response = await _httpClient.SendAsync(request);
                var content = await response.Content.ReadAsStringAsync();

                Console.WriteLine($"📡 API Status: {response.StatusCode}");

                if (!response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"❌ Lỗi API: {content}");
                    return false;
                }

                Console.WriteLine($"📡 Response: {content.Substring(0, Math.Min(500, content.Length))}...");

                var jsonResponse = JsonSerializer.Deserialize<CassoResponse>(content, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (jsonResponse?.Data?.Records == null || jsonResponse.Data.Records.Length == 0)
                {
                    Console.WriteLine("⚠️ Không có giao dịch nào");
                    return false;
                }

                Console.WriteLine($"📊 Có {jsonResponse.Data.Records.Length} giao dịch");

                // ✅ SỬA ĐÂY: Cải thiện logic so khớp

                // Chuẩn hóa orderCode để so sánh
                var cleanOrderCode = orderCode.Replace(" ", "").Replace("-", "").ToUpper();

                // Lấy 20 ký tự đầu của orderCode để so sánh (trường hợp bị cắt)
                var shortOrderCode = cleanOrderCode.Length > 20
                    ? cleanOrderCode.Substring(0, 20)
                    : cleanOrderCode;

                foreach (var transaction in jsonResponse.Data.Records)
                {
                    var desc = (transaction.Description ?? "").Trim();
                    var transAmount = transaction.Amount;

                    Console.WriteLine($"💳 GD #{transaction.Id}: [{desc}] - {transAmount:N0} VNĐ - {transaction.When}");

                    // Chuẩn hóa description
                    var cleanDesc = desc.Replace(" ", "").Replace("-", "").ToUpper();

                    // ✅ CẢI THIỆN: Kiểm tra 3 cách
                    bool contentMatch = false;

                    // Cách 1: Khớp chính xác 100%
                    if (cleanDesc.Contains(cleanOrderCode))
                    {
                        Console.WriteLine($"✅ Khớp chính xác 100%");
                        contentMatch = true;
                    }
                    // Cách 2: Khớp 20 ký tự đầu (trường hợp bị cắt)
                    else if (cleanDesc.Contains(shortOrderCode))
                    {
                        Console.WriteLine($"✅ Khớp phần đầu (20 ký tự)");
                        contentMatch = true;
                    }
                    // Cách 3: Kiểm tra UUID (phần cuối của PendingOrder_xxx)
                    else
                    {
                        // Lấy phần UUID từ orderCode
                        var parts = orderCode.Split('_');
                        if (parts.Length > 1)
                        {
                            var uuid = parts[1].Replace("-", "").ToUpper();
                            var shortUuid = uuid.Substring(0, Math.Min(12, uuid.Length)); // 12 ký tự đầu

                            if (cleanDesc.Contains(shortUuid))
                            {
                                Console.WriteLine($"✅ Khớp UUID (12 ký tự)");
                                contentMatch = true;
                            }
                        }
                    }

                    if (contentMatch)
                    {
                        // Kiểm tra số tiền (cho phép sai số 10,000đ)
                        var diff = Math.Abs(transAmount - amount);
                        Console.WriteLine($"💵 So sánh số tiền: {transAmount:N0} vs {amount:N0} (chênh {diff:N0})");

                        if (diff <= 10000)
                        {
                            Console.WriteLine($"✅✅✅ TÌM THẤY GIAO DỊCH KHỚP!");
                            Console.WriteLine($"   ID: {transaction.Id}");
                            Console.WriteLine($"   Nội dung gốc: [{desc}]");
                            Console.WriteLine($"   Số tiền: {transAmount:N0} VNĐ");
                            Console.WriteLine($"   Thời gian: {transaction.When}");
                            return true;
                        }
                        else
                        {
                            Console.WriteLine($"⚠️ Nội dung khớp nhưng số tiền sai (chênh {diff:N0})");
                        }
                    }
                }

                Console.WriteLine($"❌ Không tìm thấy giao dịch khớp");
                Console.WriteLine($"   OrderCode tìm: [{orderCode}]");
                Console.WriteLine($"   Chuẩn hóa: [{cleanOrderCode}]");
                Console.WriteLine($"   20 ký tự đầu: [{shortOrderCode}]");

                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Exception: {ex.Message}");
                Console.WriteLine($"❌ StackTrace: {ex.StackTrace}");
                return false;
            }
        }
    }


    // DTO Classes cho Casso API Response
    public class CassoResponse
    {
        public CassoData Data { get; set; }
    }

    public class CassoData
    {
        public CassoTransaction[] Records { get; set; }
    }

    public class CassoTransaction
    {
        public int Id { get; set; }
        public string Tid { get; set; }
        public string Description { get; set; }
        public decimal Amount { get; set; }
        public string When { get; set; }
        public int BankSubAccId { get; set; }
        public string BankName { get; set; }
        public string BankAbbreviation { get; set; }
        public string SubAccId { get; set; }
    }
}
namespace prjMeteoStyle.Services.Orders
{
    // 背景服務：跟網站一起啟動，每 1 分鐘檢查一次「待付款、付款期限已過」的訂單，自動取消並還庫存
    // 在 Program.cs 用 builder.Services.AddHostedService<OrderTimeoutService>() 註冊
    public class OrderTimeoutService : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<OrderTimeoutService> _logger;

        public OrderTimeoutService(IServiceScopeFactory scopeFactory, ILogger<OrderTimeoutService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(Interval);

            // 啟動時先檢查一次，之後每分鐘一次；網站關閉時 stoppingToken 會通知迴圈結束
            do
            {
                try
                {
                    // 背景服務活得跟網站一樣久，但 DbContext / OrderService 是「每次請求一份」（Scoped）
                    // 所以每一輪自己開一個 scope，用完就丟，下一輪拿新的
                    using var scope = _scopeFactory.CreateScope();
                    var orderService = scope.ServiceProvider.GetRequiredService<IOrderService>();

                    var count = await orderService.CancelExpiredOrdersAsync();
                    if (count > 0)
                    {
                        _logger.LogInformation("逾時自動取消了 {Count} 筆訂單", count);
                    }
                }
                catch (Exception ex)
                {
                    // 一定要接住：沒接住的錯誤會讓整個網站停下來
                    // 記下錯誤，下一分鐘再試
                    _logger.LogError(ex, "逾時自動取消訂單失敗，下一分鐘再試");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}

namespace prjMeteoStyle.Services.Community
{
    // 社群模組的 DI 註冊集中在這裡，Program.cs 只需要加一行 builder.Services.AddCommunity();
    public static class CommunityServiceCollectionExtensions
    {
        public static IServiceCollection AddCommunity(this IServiceCollection services)
        {
            services.AddHttpContextAccessor();
            services.AddScoped<ICurrentActor, CurrentActor>();
            services.AddScoped<ActorGuard>();
            services.AddScoped<IStyleThemeService, StyleThemeService>();
            services.AddScoped<IOutfitService, OutfitService>();
            services.AddScoped<IOutfitReportService, OutfitReportService>();
            services.AddSingleton<OutfitImageStore>();
            services.AddHostedService<OutfitImageLegacyRename>();
            return services;
        }
    }
}

using Microsoft.EntityFrameworkCore;
using prjMeteoStyle.Common;
using prjMeteoStyle.Data;
using prjMeteoStyle.DTOs.Products;
using prjMeteoStyle.Models;

namespace prjMeteoStyle.Services.SizeCharts
{
    public class SizeChartService : ISizeChartService
    {
        private readonly MeteoStyleContext _context;

        public SizeChartService(MeteoStyleContext context)
        {
            _context = context;
        }

        public async Task<ServiceResponse<ProductSizeChartDto>> CreateAsync(ProductSizeChartCreateDto dto)
        {
            var product = await _context.Products.AnyAsync(p => p.ProductId == dto.ProductId);
            if (!product)
            {
                return new ServiceResponse<ProductSizeChartDto>
                {
                    Result = ServiceResult.BadRequest,
                    Message = "商品不存在"
                };
            }

            dto.SizeLabel = dto.SizeLabel.ToUpper().Trim();
            var isExist = await _context.ProductSizeCharts.AnyAsync(s => s.SizeLabel == dto.SizeLabel && s.ProductId == dto.ProductId);
            if (isExist)
            {
                return new ServiceResponse<ProductSizeChartDto>
                {
                    Result = ServiceResult.Conflict,
                    Message = "尺寸標籤已存在"
                };
            }

            var sizeChart = new ProductSizeChart
            {
                ProductId = dto.ProductId,
                SizeLabel = dto.SizeLabel,
                ChestCm = dto.ChestCm,
                WaistCm = dto.WaistCm,
                LengthCm = dto.LengthCm,
                ShoulderCm = dto.ShoulderCm,
            };
            _context.ProductSizeCharts.Add(sizeChart);
            await _context.SaveChangesAsync();

            return new ServiceResponse<ProductSizeChartDto>
            {
                Result = ServiceResult.Success,
                Message = "尺寸圖表建立成功",
                Data = new ProductSizeChartDto
                {
                    ChartId = sizeChart.ChartId,
                    SizeLabel = sizeChart.SizeLabel,
                    ChestCm = sizeChart.ChestCm,
                    WaistCm = sizeChart.WaistCm,
                    LengthCm = sizeChart.LengthCm,
                    ShoulderCm = sizeChart.ShoulderCm
                }

            };
        }
        
        public async Task<ServiceResult> UpdateAsync(long id, ProductSizeChartUpdateDto dto)
        {
            var sizeChart = await _context.ProductSizeCharts.FindAsync(id);
            if (sizeChart == null)
            {
                return ServiceResult.NotFound;
            }
            dto.SizeLabel = dto.SizeLabel.ToUpper().Trim();
            var isExist = await _context.ProductSizeCharts.AnyAsync(p => p.SizeLabel == dto.SizeLabel && p.ProductId == sizeChart.ProductId && p.ChartId != id);

            if (isExist)
            {
                return ServiceResult.Conflict;
            }
            sizeChart.SizeLabel = dto.SizeLabel;
            sizeChart.ChestCm = dto.ChestCm;
            sizeChart.WaistCm = dto.WaistCm;
            sizeChart.LengthCm = dto.LengthCm;
            sizeChart.ShoulderCm = dto.ShoulderCm;
            await _context.SaveChangesAsync();
            return ServiceResult.Success;
        }
        public async Task<ServiceResult> DeleteAsync(long id)
        {
            var sizeChart = await _context.ProductSizeCharts.FindAsync(id);
            if (sizeChart == null)
            {
                return ServiceResult.NotFound;
            }
            _context.ProductSizeCharts.Remove(sizeChart);
            await _context.SaveChangesAsync();
            return ServiceResult.Success;
        }
    }
}

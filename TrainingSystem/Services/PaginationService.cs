using Microsoft.EntityFrameworkCore;
using TrainingSystem.Models.DTOs;

namespace TrainingSystem.Services
{
    public class PaginationService
    {
        //分頁
        public async Task<PagedResultDto<T>> PaginateAsync<T>(
            IQueryable<T> query,
            int page = 1,
            int pageSize = 10)
        {
            // 總筆數
            var totalCount = await query.CountAsync();

            // 總頁數
            var totalPages = (int)Math.Ceiling(
                totalCount / (double)pageSize);

            // 頁碼防呆
            if (page < 1)
            {
                page = 1;
            }

            if (totalPages > 0 && page > totalPages)
            {
                page = totalPages;
            }

            // 取得目前頁面的資料
            var items = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResultDto<T>
            {
                Items = items,
                CurrentPage = page,
                TotalPages = totalPages,
                TotalCount = totalCount
            };
        }
    }
}
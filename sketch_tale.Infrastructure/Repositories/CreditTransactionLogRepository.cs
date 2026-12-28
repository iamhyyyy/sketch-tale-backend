using Microsoft.EntityFrameworkCore;
using sketch_tale.Application.Interfaces.Repositories;
using sketch_tale.Domain.Entities;
using sketch_tale.Domain.Enums;
using sketch_tale.Domain.Interfaces;
using sketch_tale.Infrastructure.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sketch_tale.Infrastructure.Repositories
{
    public class CreditTransactionLogRepository : GenericRepository<CreditTransactionLog>, ICreditTransactionLogRepository
    {
        public CreditTransactionLogRepository(AppDbContext context) : base(context)
        {
        }

        public async Task<List<CreditTransactionLog>> GetByUserIdAsync(Guid userId)
        {
            return await _context.CreditTransactionLogs
                .Where(c => c.CreateBy == userId)
                .ToListAsync();
        }

        public async Task<List<CreditTransactionLog>> GetByParentIdAsync(Guid parentId)
        {
            return await _context.CreditTransactionLogs
                .Where(c => c.ParentProfileId == parentId)
                .ToListAsync();
        }

        public async Task<bool> HasCustomStoryChargeAsync(Guid parentProfileId, Guid storyCustomId)
        {
            var marker = $"StoryCustomId: {storyCustomId}";
            return await _context.CreditTransactionLogs.AnyAsync(c =>
                c.ParentProfileId == parentProfileId &&
                c.ActionType == ActionType.Spend &&
                c.FeatureKey == "CustomStory" &&
                c.Description.Contains(marker));
        }
    }
}

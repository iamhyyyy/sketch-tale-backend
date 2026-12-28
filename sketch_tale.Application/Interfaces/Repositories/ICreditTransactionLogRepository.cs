using sketch_tale.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sketch_tale.Application.Interfaces.Repositories
{
    public interface ICreditTransactionLogRepository : IGenericRepository<CreditTransactionLog>
    {
        Task<List<CreditTransactionLog>> GetByUserIdAsync(Guid userId);
        Task<List<CreditTransactionLog>> GetByParentIdAsync(Guid parentId);
        Task<bool> HasCustomStoryChargeAsync(Guid parentProfileId, Guid storyCustomId);
    }
}

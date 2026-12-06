using Microsoft.EntityFrameworkCore;
using sketch_tale.Domain.Entities;
using sketch_tale.Domain.Interfaces;
using sketch_tale.Infrastructure.Data;

namespace sketch_tale.Infrastructure.Repositories
{
    public class AICharacterGenerateRepository : GenericRepository<AICharacterGenerate>, IAICharacterGenerateRepository
    {
        public AICharacterGenerateRepository(AppDbContext context) : base(context)
        {
        }
    }
}
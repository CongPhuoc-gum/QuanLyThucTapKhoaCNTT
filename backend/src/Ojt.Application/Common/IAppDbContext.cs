using System.Threading;
using System.Threading.Tasks;

namespace Ojt.Application.Common;

public interface IAppDbContext
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

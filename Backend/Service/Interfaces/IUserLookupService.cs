using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Service.DTOs.Notifications;

namespace Service.Interfaces
{
    public interface IUserLookupService
    {
        Task<IReadOnlyDictionary<Guid, string>> GetNamesByIdsAsync(
        IEnumerable<Guid> userIds, CancellationToken cancellationToken = default);

        Task<CustomerNotificationProfile?> GetNotificationProfileAsync(
            Guid userId, CancellationToken cancellationToken = default);
    }
}

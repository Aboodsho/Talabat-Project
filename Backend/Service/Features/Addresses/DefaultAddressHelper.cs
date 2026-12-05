using Service.Interfaces;

namespace Service.Features.Addresses
{
    internal static class DefaultAddressHelper
    {
        /// Removes the "default" flag from the user's current default address and SAVES it.
        ///
        /// WHY it saves immediately: the database has a unique index "one default per user".
        /// If "clear old" and "set new" went out in ONE SaveChanges, EF may run the UPDATEs in any order,
        /// and "set new" running first would break the unique index. Two saves = always safe.
        public static async Task ClearCurrentAsync(IUnitOfWork uow, Guid userId, CancellationToken ct)
        {
            var current = await uow.Addresses.GetDefaultAsync(userId, ct);
            if (current is null) return;

            current.ClearDefault();
            await uow.SaveChangesAsync(ct);
        }
    }
}

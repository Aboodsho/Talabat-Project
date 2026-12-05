# 1) OrderConfiguration.Configure(...)  -> add these lines (next to the Items mapping)

```csharp
builder.Property(o => o.TrackingNumber).HasMaxLength(Order.MaxTrackingNumberLength);
builder.Property(o => o.Carrier).HasMaxLength(Order.MaxCarrierLength);

builder.Metadata.FindNavigation(nameof(Order.StatusHistory))
    ?.SetPropertyAccessMode(PropertyAccessMode.Field);

builder.HasMany(o => o.StatusHistory).WithOne()
       .HasForeignKey(h => h.OrderId)
       .OnDelete(DeleteBehavior.Cascade);
```

# 2) OrderRepository.GetByIdWithDetailsAsync  -> add one Include

```csharp
return await _dbSet
    .Include(o => o.Items)
    .Include(o => o.ShippingAddress)
    .Include(o => o.StatusHistory)        // NEW
    .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
```
(keep whatever other Includes you already have)

# 3) AppDbContext
If you do NOT use `modelBuilder.ApplyConfigurationsFromAssembly(...)`, add:
`modelBuilder.ApplyConfiguration(new OrderStatusHistoryConfiguration());`

using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Noviq.Rtg.Domain.Audit;
using Noviq.Rtg.Domain.Common;
using Noviq.Rtg.Infrastructure.Audit;
namespace Noviq.Rtg.Infrastructure.Persistence.Interceptors;
public sealed class AuditableEntityInterceptor : SaveChangesInterceptor
{
 private static readonly JsonSerializerOptions JsonOptions=new(JsonSerializerDefaults.Web);
 private readonly IRequestAuditContext _context;
 public AuditableEntityInterceptor(IRequestAuditContext context)=>_context=context;
 public override InterceptionResult<int> SavingChanges(DbContextEventData e,InterceptionResult<int> r){Apply(e.Context);return base.SavingChanges(e,r);}
 public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData e,InterceptionResult<int> r,CancellationToken ct=default){Apply(e.Context);return base.SavingChangesAsync(e,r,ct);}
 private void Apply(DbContext? db)
 {
  if(db is null)return;
  var now=DateTimeOffset.UtcNow;
  var entries=db.ChangeTracker.Entries<AuditableEntity>().Where(x=>x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToArray();
  foreach(var entry in entries)
  {
   var original=entry.State;
   if(original==EntityState.Added) entry.Entity.SetCreationAudit(now,_context.ActorUserId);
   else if(original==EntityState.Modified) entry.Entity.MarkUpdated(now,_context.ActorUserId);
   else { entry.State=EntityState.Modified; entry.Entity.SoftDelete(now,_context.ActorUserId); }
   AddEvent(db,entry,original,now);
  }
 }
 private void AddEvent(DbContext db,EntityEntry<AuditableEntity> entry,EntityState state,DateTimeOffset now)
 {
  var changed=entry.Properties.Where(p=>state==EntityState.Added||p.IsModified).Select(p=>p.Metadata.Name).Distinct(StringComparer.Ordinal).OrderBy(x=>x,StringComparer.Ordinal).ToArray();
  var data=JsonSerializer.Serialize(new{state=state.ToString(),changedProperties=changed},JsonOptions);
  db.Set<AuditEvent>().Add(new AuditEvent($"entity.{state.ToString().ToLowerInvariant()}",entry.Metadata.ClrType.Name,entry.Entity.Id,data,now,_context.ActorUserId,_context.ActorName,_context.CorrelationId,_context.SourceIpAddress));
 }
}

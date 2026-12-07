using Annotate.Plans.Domain;

using Microsoft.EntityFrameworkCore;

namespace Annotate.Plans.Infrastructure;

internal sealed class PlansDbContext(DbContextOptions<PlansDbContext> options) : DbContext(options)
{
    public DbSet<Project> Projects => Set<Project>();

    public DbSet<Plan> Plans => Set<Plan>();

    public DbSet<Document> Documents => Set<Document>();

    public DbSet<Folder> Folders => Set<Folder>();

    public DbSet<Revision> Revisions => Set<Revision>();

    public DbSet<StoredBlock> Blocks => Set<StoredBlock>();

    public DbSet<BlockLock> BlockLocks => Set<BlockLock>();

    public DbSet<StoredImage> Images => Set<StoredImage>();

    public DbSet<ImageVersion> ImageVersions => Set<ImageVersion>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) => PlansModel.Configure(modelBuilder);
}
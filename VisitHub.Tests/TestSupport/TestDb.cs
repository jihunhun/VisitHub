using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using VisitHub.Infrastructure.Data;
using VisitHub.Infrastructure.Data.Entities;
using VisitHub.Infrastructure.Data.UnitOfWork;

namespace VisitHub.Tests.TestSupport;

/// <summary>InMemory DB 기반 UnitOfWork 생성 (같은 dbName이면 같은 데이터를 본다)</summary>
public static class TestDb
{
    public static string NewName() => Guid.NewGuid().ToString();

    public static UnitOfWork CreateUnitOfWork(string dbName) => new(new Factory(dbName));

    /// <summary>검증용으로 DbContext를 직접 연다</summary>
    public static AppDbContext CreateContext(string dbName) => new Factory(dbName).CreateDbContext();

    public static void SeedGrades(string dbName)
    {
        using var db = CreateContext(dbName);
        db.Grades.AddRange(
            new Grade { GradeId = 1, GradeCode = "USER", GradeName = "일반 유저", SortOrder = 1 },
            new Grade { GradeId = 2, GradeCode = "ADMIN", GradeName = "관리자", SortOrder = 2 },
            new Grade { GradeId = 3, GradeCode = "SYSTEM_ADMIN", GradeName = "최고 관리자", SortOrder = 3 });
        db.SaveChanges();
    }

    private sealed class Factory(string dbName) : IDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(dbName)
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
                .Options;
            return new AppDbContext(options);
        }
    }
}

using GradebookAPI.Data;
using GradebookAPI.Models;
using GradebookAPI.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GradebookAPI.Tests;

public class CategoryWeightServiceTests
{
    private static (SqliteConnection Connection,
        GradebookDbContext Context) CreateTestDatabase()
    {
        var connection = new SqliteConnection(
            "Data Source=:memory:");

        connection.Open();

        var options = new DbContextOptionsBuilder<GradebookDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new GradebookDbContext(options);
        context.Database.EnsureCreated();

        return (connection, context);
    }

    private static Dictionary<AssessmentCategory, decimal> ValidWeights()
    {
        return new Dictionary<AssessmentCategory, decimal>
        {
            { AssessmentCategory.Assignment, 40 },
            { AssessmentCategory.Test, 60 }
        };
    }

    [Fact]
    public async Task Save_ValidWeights_PersistsWeights()
    {
        var (connection, context) = CreateTestDatabase();

        using (connection)
        using (context)
        {
            var service = new CategoryWeightService(context);

            await service.SaveAsync("1", ValidWeights());

            context.ChangeTracker.Clear();

            var weights = await service.GetByCourseIdAsync("1");

            Assert.Equal(2, weights.Count);

            Assert.Contains(weights, w =>
                w.Category == "Assignment" &&
                w.WeightPercentage == 40m);

            Assert.Contains(weights, w =>
                w.Category == "Test" &&
                w.WeightPercentage == 60m);

            Assert.Equal(100m,
                weights.Sum(w => w.WeightPercentage));
        }
    }

    [Fact]
    public async Task Save_ExistingWeights_UpdatesWithoutDuplicates()
    {
        var (connection, context) = CreateTestDatabase();

        using (connection)
        using (context)
        {
            var service = new CategoryWeightService(context);

            await service.SaveAsync("1", ValidWeights());

            await service.SaveAsync("1",
                new Dictionary<AssessmentCategory, decimal>
                {
                    { AssessmentCategory.Assignment, 70 },
                    { AssessmentCategory.Test, 30 }
                });

            context.ChangeTracker.Clear();

            var weights = await service.GetByCourseIdAsync("1");

            Assert.Equal(2, weights.Count);

            Assert.Contains(weights, w =>
                w.Category == "Assignment" &&
                w.WeightPercentage == 70m);

            Assert.Contains(weights, w =>
                w.Category == "Test" &&
                w.WeightPercentage == 30m);
        }
    }

    [Fact]
    public async Task Save_RemovedCategory_RemovesOldWeight()
    {
        var (connection, context) = CreateTestDatabase();

        using (connection)
        using (context)
        {
            var service = new CategoryWeightService(context);

            await service.SaveAsync("1", ValidWeights());

            await service.SaveAsync("1",
                new Dictionary<AssessmentCategory, decimal>
                {
                    { AssessmentCategory.Exam, 100 }
                });

            context.ChangeTracker.Clear();

            var weights = await service.GetByCourseIdAsync("1");

            var weight = Assert.Single(weights);

            Assert.Equal("Exam", weight.Category);
            Assert.Equal(100m, weight.WeightPercentage);
        }
    }

    [Theory]
    [InlineData(40, 50)]
    [InlineData(60, 60)]
    [InlineData(0, 0)]
    public async Task Save_InvalidTotal_ThrowsException(
        int assignmentWeight, int testWeight)
    {
        var (connection, context) = CreateTestDatabase();

        using (connection)
        using (context)
        {
            var service = new CategoryWeightService(context);

            var weights = new Dictionary<AssessmentCategory, decimal>
            {
                { AssessmentCategory.Assignment, assignmentWeight },
                { AssessmentCategory.Test, testWeight }
            };

            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => service.SaveAsync("1", weights));

            Assert.Empty(
                await context.CategoryWeights.ToListAsync());
        }
    }

    [Fact]
    public async Task Save_NegativeWeight_ThrowsException()
    {
        var (connection, context) = CreateTestDatabase();

        using (connection)
        using (context)
        {
            var service = new CategoryWeightService(context);

            var weights = new Dictionary<AssessmentCategory, decimal>
            {
                { AssessmentCategory.Assignment, -10 },
                { AssessmentCategory.Test, 60 },
                { AssessmentCategory.Exam, 50 }
            };

            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => service.SaveAsync("1", weights));
        }
    }

    [Fact]
    public async Task Save_WeightAbove100_ThrowsException()
    {
        var (connection, context) = CreateTestDatabase();

        using (connection)
        using (context)
        {
            var service = new CategoryWeightService(context);

            var weights = new Dictionary<AssessmentCategory, decimal>
            {
                { AssessmentCategory.Assignment, 110 }
            };

            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => service.SaveAsync("1", weights));
        }
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(999)]
    public async Task Save_InvalidCategory_ThrowsException(
        int category)
    {
        var (connection, context) = CreateTestDatabase();

        using (connection)
        using (context)
        {
            var service = new CategoryWeightService(context);

            var weights = new Dictionary<AssessmentCategory, decimal>
            {
                { (AssessmentCategory)category, 100 }
            };

            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => service.SaveAsync("1", weights));
        }
    }

    [Fact]
    public async Task Save_EmptyCourseId_ThrowsException()
    {
        var (connection, context) = CreateTestDatabase();

        using (connection)
        using (context)
        {
            var service = new CategoryWeightService(context);

            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => service.SaveAsync(" ", ValidWeights()));
        }
    }

    [Fact]
    public async Task GetByCourseId_EmptyCourseId_ThrowsException()
    {
        var (connection, context) = CreateTestDatabase();

        using (connection)
        using (context)
        {
            var service = new CategoryWeightService(context);

            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => service.GetByCourseIdAsync(" "));
        }
    }

    [Fact]
    public async Task GetByCourseId_NoWeights_ReturnsEmptyList()
    {
        var (connection, context) = CreateTestDatabase();

        using (connection)
        using (context)
        {
            var service = new CategoryWeightService(context);

            var weights = await service.GetByCourseIdAsync("1");

            Assert.Empty(weights);
        }
    }

    [Fact]
    public async Task Save_DifferentCourses_MaintainsSeparateWeights()
    {
        var (connection, context) = CreateTestDatabase();

        using (connection)
        using (context)
        {
            var service = new CategoryWeightService(context);

            await service.SaveAsync("1", ValidWeights());

            await service.SaveAsync("2",
                new Dictionary<AssessmentCategory, decimal>
                {
                    { AssessmentCategory.Exam, 100 }
                });

            context.ChangeTracker.Clear();

            var first = await service.GetByCourseIdAsync("1");
            var second = await service.GetByCourseIdAsync("2");

            Assert.Equal(2, first.Count);
            Assert.Single(second);

            Assert.All(first,
                weight => Assert.Equal("1", weight.CourseId));

            Assert.All(second,
                weight => Assert.Equal("2", weight.CourseId));
        }
    }

    [Fact]
    public async Task Save_InvalidUpdate_PreservesExistingWeights()
    {
        var (connection, context) = CreateTestDatabase();

        using (connection)
        using (context)
        {
            var service = new CategoryWeightService(context);

            await service.SaveAsync("1", ValidWeights());

            var invalidWeights =
                new Dictionary<AssessmentCategory, decimal>
                {
                    { AssessmentCategory.Assignment, 20 },
                    { AssessmentCategory.Test, 30 }
                };

            await Assert.ThrowsAnyAsync<ArgumentException>(
                () => service.SaveAsync("1", invalidWeights));

            context.ChangeTracker.Clear();

            var weights = await service.GetByCourseIdAsync("1");

            Assert.Equal(2, weights.Count);

            Assert.Contains(weights, w =>
                w.Category == "Assignment" &&
                w.WeightPercentage == 40m);

            Assert.Contains(weights, w =>
                w.Category == "Test" &&
                w.WeightPercentage == 60m);
        }
    }
}
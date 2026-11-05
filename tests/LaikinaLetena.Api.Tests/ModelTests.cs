using LaikinaLetena.Api.Data;
using LaikinaLetena.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LaikinaLetena.Api.Tests;

public class ModelTests
{
    [Fact]
    public void Model_can_be_created_and_has_no_cascade_deletion_of_domain_data()
    {
        using var db = new ShelterDbContext(new DbContextOptionsBuilder<ShelterDbContext>()
            .UseNpgsql("Host=localhost;Database=model_check").Options);
        var sql = db.Database.GenerateCreateScript();
        Assert.Contains("ux_one_approved_application", sql);
        Assert.Contains("WHERE \"Status\" = 'approved'", sql);
        Assert.Contains("ck_application_dates", sql);
        Assert.DoesNotContain("ON DELETE CASCADE", sql);
    }
}

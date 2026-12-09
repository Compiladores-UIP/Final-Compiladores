using Forja.Api.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Forja.Tests;

public class HealthTests
{
    [Theory]
    [InlineData("{\"status\":\"ready\",\"database\":true}",true)]
    [InlineData("{\"status\":\"ready\",\"database\":false}",false)]
    [InlineData("{\"status\":\"unavailable\",\"database\":true}",false)]
    [InlineData("{\"status\":\"ready\"}",false)]
    [InlineData("{\"status\":\"ready\",\"database\":\"true\"}",false)]
    [InlineData("[]",false)]
    [InlineData("null",false)]
    [InlineData("not-json",false)]
    public void ReadinessRequiresAHealthyDatabase(string json,bool expected)=>Assert.Equal(expected,DatabaseHealth.IsReady(json));

    [Fact]
    public async Task AnUnreachableSqlServerIsNotReportedAsReady()
    {
        await using var db=new DbContext(new DbContextOptionsBuilder().UseSqlServer("Server=127.0.0.1,1;Database=ForjaHealthTest;User ID=unused;Password=unused;Connect Timeout=1;ConnectRetryCount=0;Encrypt=false").Options);
        var result=await DatabaseHealth.Check(db);
        Assert.Equal(StatusCodes.Status503ServiceUnavailable,Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
    }
}
